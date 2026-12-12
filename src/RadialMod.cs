using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using UnityEngine;
using GearList = Il2CppSystem.Collections.Generic.List<Il2Cpp.GearItem>;

[assembly: MelonInfo(typeof(SmartRadialMenu.RadialMod), "Smart Radial Menu", SmartRadialMenu.RadialMod.Version,
    "gizlikodlar", "https://github.com/gizlikodlar/SmartRadialMenu")]
[assembly: MelonGame("Hinterland", "TheLongDark")]
[assembly: AssemblyDescription("More choices. Less inventory.")]

namespace SmartRadialMenu;

public sealed class RadialMod : MelonMod
{
    internal const string Version = "1.0.2";
    internal static RadialMod Instance { get; private set; }
    private RadialEditor editor;

    public override void OnInitializeMelon()
    {
        Instance = this;
        editor = new RadialEditor(LoggerInstance);
        try
        {
            RadialPatches.Install(HarmonyInstance);
            editor.Ready = true;
            LoggerInstance.Msg($"Smart Radial Menu {Version} ready. More choices. Less inventory.");
        }
        catch (Exception ex)
        {
            HarmonyInstance.UnpatchSelf();
            LoggerInstance.Error($"Radial integration unavailable: {ex}");
        }
    }

    internal static RadialEditor Editor => Instance?.editor;

    public override void OnUpdate() => editor?.CheckClosed();
    public override void OnSceneWasUnloaded(int buildIndex, string sceneName) => editor?.LeaveScene();
    public override void OnDeinitializeMelon() => editor?.LeaveScene();
}

internal static class RadialPatches
{
    internal static void Install(HarmonyLib.Harmony harmony)
    {
        var panel = typeof(Panel_ActionsRadial);
        var arm = typeof(RadialMenuArm);
        var build = new HarmonyMethod(typeof(RadialPatches), nameof(EndBuild));
        var hooks = new (MethodInfo target, HarmonyMethod prefix, HarmonyMethod postfix, HarmonyMethod finalizer)[]
        {
            (Method(panel, nameof(Panel_ActionsRadial.ShowFoodRadial)), Hook(nameof(BeginFood)), null, build),
            (Method(panel, nameof(Panel_ActionsRadial.ShowDrinkRadial)), Hook(nameof(BeginDrink)), null, build),
            (Method(panel, nameof(Panel_ActionsRadial.ShowFirstAidRadial)), Hook(nameof(BeginMedical)), null, build),
            (Method(panel, nameof(Panel_ActionsRadial.ShowGearRadial), typeof(GearList), typeof(Il2CppSystem.Action)),
                null, Hook(nameof(GearBuilt)), null),
            (Method(panel, nameof(Panel_ActionsRadial.Enable), typeof(bool), typeof(bool)), Hook(nameof(Close)), null, null),
            (Method(panel, nameof(Panel_ActionsRadial.OnBack)), Hook(nameof(Close)), null, null),
            (Method(panel, nameof(Panel_ActionsRadial.Update)), Hook(nameof(HandleInput)), null, null),
            (Method(arm, nameof(RadialMenuArm.DoAltClickAction)), Hook(nameof(AllowPlacement)), null, null),
            (Method(typeof(Inventory), nameof(Inventory.AddGear), typeof(GearItem), typeof(bool)),
                null, Hook(nameof(InventoryChanged)), null),
            (Method(typeof(Inventory), nameof(Inventory.RemoveGear), typeof(GameObject), typeof(bool)),
                null, Hook(nameof(InventoryChanged)), null)
        };

        foreach (var hook in hooks)
            harmony.Patch(hook.target, prefix: hook.prefix, postfix: hook.postfix, finalizer: hook.finalizer);
    }

    private static MethodInfo Method(Type type, string name, params Type[] parameters) =>
        AccessTools.DeclaredMethod(type, name, parameters) ?? throw new MissingMethodException(type.FullName, name);

    private static HarmonyMethod Hook(string name) => new(typeof(RadialPatches), name);
    private static void BeginFood(Panel_ActionsRadial __instance) => RadialMod.Editor.BeginBuild(__instance, Menu.Food);
    private static void BeginDrink(Panel_ActionsRadial __instance) => RadialMod.Editor.BeginBuild(__instance, Menu.Drink);
    private static void BeginMedical(Panel_ActionsRadial __instance) => RadialMod.Editor.BeginBuild(__instance, Menu.Medical);
    private static void EndBuild(Panel_ActionsRadial __instance) => RadialMod.Editor.EndBuild(__instance);
    private static void GearBuilt(Panel_ActionsRadial __instance, GearList __0, Il2CppSystem.Action __1) =>
        RadialMod.Editor.GearBuilt(__instance, __0, __1);
    private static void InventoryChanged() => RadialMod.Editor.InventoryChanged();
    private static void HandleInput(Panel_ActionsRadial __instance) => RadialMod.Editor.HandleInput(__instance);
    private static void Close(Panel_ActionsRadial __instance) => RadialMod.Editor.Close(__instance);
    private static bool AllowPlacement(RadialMenuArm __instance) => RadialMod.Editor.AllowPlacement(__instance);
}

internal sealed class RadialEditor
{
    private sealed class Edit
    {
        internal int Slot;
        internal GearItem Original;
        internal List<GearItem> Choices;
        internal int Index;
    }

    internal bool Ready { get; set; }
    private readonly MelonLogger.Instance log;
    private readonly Preferences preferences;
    private Panel_ActionsRadial building;
    private Menu buildingMenu;
    private Panel_ActionsRadial panel;
    private Menu menu;
    private Il2CppSystem.Action actionForEmpty;
    private bool inventoryChanged;
    private Edit edit;
    private Vector3 lastPointer;
    private Panel_ActionsRadial blockedPanel;
    private int blockedFrame = -1;

    internal RadialEditor(MelonLogger.Instance log)
    {
        this.log = log;
        preferences = new Preferences(log.Warning);
    }

    internal void BeginBuild(Panel_ActionsRadial instance, Menu category)
    {
        if (!Ready)
            return;
        Close(instance);
        building = instance;
        buildingMenu = category;
    }

    internal void EndBuild(Panel_ActionsRadial instance)
    {
        if (building == instance)
            building = null;
    }

    internal void GearBuilt(Panel_ActionsRadial instance, GearList vanilla, Il2CppSystem.Action noItems)
    {
        if (!Ready || !building || building != instance || vanilla == null || vanilla.Count == 0)
            return;

        try
        {
            panel = instance;
            menu = buildingMenu;
            actionForEmpty = noItems;
            if (!TryGetItemArms(instance, out var slots))
                return;
            var saved = preferences.Get(menu);
            if (saved.Count == 0)
                return;

            var candidates = GetCandidates(instance, menu, vanilla);
            var keys = new string[slots.Length - 1];
            var originals = new GearItem[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                originals[i] = EditableGear(slots[i]);
                keys[i] = originals[i] ? Key(originals[i]) : null;
            }
            var layout = SlotSelection.Restore(keys, saved, new HashSet<string>(candidates.Keys));
            int changed = 0;
            try
            {
                for (; changed < layout.Length; changed++)
                {
                    if (layout[changed] != keys[changed] && candidates.TryGetValue(layout[changed], out var item))
                        SetItem(slots[changed], item);
                }
            }
            catch
            {
                for (int i = 0; i <= changed && i < keys.Length; i++)
                {
                    if (originals[i] && slots[i].GetGearItem() != originals[i])
                        SetItem(slots[i], originals[i]);
                }
                throw;
            }
        }
        catch (Exception ex)
        {
            Disable(ex);
        }
    }

    internal void HandleInput(Panel_ActionsRadial instance)
    {
        if (!Ready || !panel || panel != instance)
            return;

        try
        {
            float wheel = Input.mouseScrollDelta.y;
            if (edit == null && wheel == 0 && !inventoryChanged)
                return;

            if (!PanelActive(instance) || !Application.isFocused || GameManager.m_IsPaused
                || InterfaceManager.ShouldImmediatelyExitOverlay() || Utils.IsGamepadActive())
            {
                Close(instance);
                return;
            }

            if (inventoryChanged)
            {
                if (edit != null)
                    BlockPlacement(instance);
                Rebuild(instance);
                return;
            }

            if (edit != null)
            {
                BlockPlacement(instance);
                if (Input.GetMouseButtonDown(0) || InputManager.GetEscapePressed(instance)
                    || !InputManager.GetRadialButtonHeldDown(instance))
                {
                    Finish(commit: true);
                    return;
                }
            }
            else if (Input.GetMouseButtonDown(0) || InputManager.GetEscapePressed(instance)
                || !InputManager.GetRadialButtonHeldDown(instance))
            {
                return;
            }

            var pointer = Input.mousePosition;
            if (wheel == 0 && pointer == lastPointer)
                return;
            lastPointer = pointer;

            if (UpdateTarget(instance.MousePosToIndex(), pointer) && wheel != 0)
                Scroll(wheel);
        }
        catch (Exception ex)
        {
            Disable(ex);
        }
    }

    internal void InventoryChanged()
    {
        if (Ready && panel != null)
            inventoryChanged = true;
    }

    private void Rebuild(Panel_ActionsRadial instance)
    {
        var noItems = actionForEmpty;
        var category = menu;
        BeginBuild(instance, category);
        try
        {
            GearList items = category switch
            {
                Menu.Food => instance.GetFoodItemsInInventory(),
                Menu.Drink => instance.GetDrinkItemsInInventory(),
                _ => instance.GetFirstAidItemsInInventory()
            };
            instance.ShowGearRadial(items, noItems);
        }
        finally
        {
            EndBuild(instance);
        }
    }

    internal bool AllowPlacement(RadialMenuArm arm)
    {
        bool blockedThisFrame = blockedFrame == Time.frameCount;
        if ((edit == null && !blockedThisFrame) || !arm)
            return true;
        var owner = arm.m_ActionsRadial;
        return !(edit != null && owner == panel) && !(blockedThisFrame && owner == blockedPanel);
    }

    internal void Close(Panel_ActionsRadial instance)
    {
        if (!panel || panel != instance)
            return;
        try
        {
            Finish(commit: true);
            panel = null;
            actionForEmpty = null;
            inventoryChanged = false;
        }
        catch (Exception ex)
        {
            Disable(ex);
        }
    }

    internal void CheckClosed()
    {
        if (edit == null)
            return;
        if (panel && !PanelActive(panel))
            Close(panel);
        else if (!panel)
        {
            try { Finish(commit: true); }
            catch (Exception ex) { Disable(ex); }
        }
    }

    internal void LeaveScene()
    {
        CheckClosed();
        if (panel)
            Close(panel);
        building = null;
        panel = null;
        blockedPanel = null;
        preferences.ClearTransient();
    }

    private bool UpdateTarget(int hover, Vector3 pointer)
    {
        if (!TryGetItemArms(panel, out var arms) || hover < 0 || hover >= arms.Length - 1
            || !arms[0] || !WithinRadialRim(arms[0].m_BG, pointer))
            return false;
        var original = EditableGear(arms[hover]);
        if (!original)
            return false;
        if (edit?.Slot == hover)
            return true;

        Finish(commit: true);
        var candidates = GetCandidates(panel, menu);
        var originalKey = Key(original);
        if (!candidates.ContainsKey(originalKey))
            return false;
        var cycle = SlotSelection.GetCycle(originalKey, candidates.Keys);
        if (cycle.Count < 2)
            return false;

        var choices = new List<GearItem>(cycle.Count) { original };
        for (int i = 1; i < cycle.Count; i++)
            choices.Add(candidates[cycle[i]]);
        edit = new Edit { Slot = hover, Original = original, Choices = choices };
        BlockPlacement(panel);
        return true;
    }

    private static bool WithinRadialRim(UISprite topSegment, Vector3 pointer)
    {
        if (!topSegment)
            return false;
        var uiCamera = UICamera.FindCameraForLayer(topSegment.gameObject.layer);
        if (!uiCamera || !uiCamera.cachedCamera)
            return false;

        // The game alone selects the sector. Its angular sectors extend beyond the visible ring.
        // The top widget includes transparent padding. Measure the shared ring from its scaled bounds.
        var camera = uiCamera.cachedCamera;
        var bounds = topSegment.drawingDimensions;
        var transform = topSegment.transform;
        float top = Mathf.Max(
            camera.WorldToScreenPoint(transform.TransformPoint(new Vector3(bounds.x, bounds.w))).y,
            camera.WorldToScreenPoint(transform.TransformPoint(new Vector3(bounds.z, bounds.w))).y,
            camera.WorldToScreenPoint(transform.TransformPoint(new Vector3(bounds.x, bounds.y))).y,
            camera.WorldToScreenPoint(transform.TransformPoint(new Vector3(bounds.z, bounds.y))).y);
        var center = new Vector2(Screen.width / 2, Screen.height / 2);
        const float innerRingFraction = 0.20f;
        const float outerRingFraction = 0.50f;
        float extent = top - center.y;
        float inner = extent * innerRingFraction;
        float outer = extent * outerRingFraction;
        float distanceSquared = ((Vector2)pointer - center).sqrMagnitude;
        return extent > 0 && distanceSquared >= inner * inner && distanceSquared <= outer * outer;
    }

    private void Scroll(float wheel)
    {
        int direction = wheel > 0 ? 1 : -1;
        int target = edit.Index;
        int steps = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(wheel)), 1, edit.Choices.Count);
        for (int step = 0; step < steps; step++)
        {
            for (int i = 0; i < edit.Choices.Count; i++)
            {
                target = SlotSelection.Step(target, direction, edit.Choices.Count);
                if (Available(edit.Choices[target]))
                    break;
            }
        }
        var choice = edit.Choices[target];
        if (!Available(choice))
        {
            Finish(commit: false);
            return;
        }
        SetItem(panel.m_RadialArms[edit.Slot], choice);
        edit.Index = target;
    }

    private void Finish(bool commit)
    {
        var ended = edit;
        if (ended == null)
            return;
        edit = null;
        var arm = panel && panel.IsEnabled() ? panel.m_RadialArms[ended.Slot] : null;
        var selected = ended.Choices[ended.Index];
        if (commit && ended.Index != 0 && Available(selected))
        {
            string key = Key(selected);
            preferences.Set(menu, ended.Slot, key);
            return;
        }

        if (arm && arm.m_GearCallback != null && arm.GetGearItem() != ended.Original && Available(ended.Original))
            SetItem(arm, ended.Original);
    }

    private void BlockPlacement(Panel_ActionsRadial instance)
    {
        blockedPanel = instance;
        blockedFrame = Time.frameCount;
    }

    private void Disable(Exception ex)
    {
        Ready = false;
        try { Finish(commit: false); }
        catch (Exception restoreError) { log.Warning($"Could not restore the radial slot: {restoreError.Message}"); }
        panel = null;
        building = null;
        actionForEmpty = null;
        inventoryChanged = false;
        log.Error($"Smart Radial Menu disabled for this session: {ex}");
    }

    private static bool PanelActive(Panel_ActionsRadial instance) =>
        instance.IsEnabled() && instance.gameObject.activeInHierarchy && !instance.m_IsExiting && !instance.m_RadialDisabled;

    private static bool TryGetItemArms(Panel_ActionsRadial instance, out Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<RadialMenuArm> arms)
    {
        arms = instance.m_RadialArms;
        var queue = instance.m_Queue;
        if (arms == null || arms.Length < 2 || queue == null || queue.Count < 2)
            return false;

        var back = arms[arms.Length - 1];
        return back && (back.m_IsCenterButton || back.IsBackButton());
    }

    private static GearItem EditableGear(RadialMenuArm arm)
    {
        if (!arm || arm.m_IsCenterButton || arm.IsBackButton() || !arm.m_RadialArmEnabled || arm.m_GearCallback == null)
            return null;
        var item = arm.GetGearItem();
        return Available(item) ? item : null;
    }

    private static Dictionary<string, GearItem> GetCandidates(Panel_ActionsRadial instance, Menu menu, GearList vanilla = null)
    {
        GearList source = vanilla ?? (menu switch
        {
            Menu.Food => instance.GetFoodItemsInInventory(),
            Menu.Drink => instance.GetDrinkItemsInInventory(),
            _ => instance.GetFirstAidItemsInInventory()
        });
        var items = new Dictionary<string, GearItem>(StringComparer.Ordinal);
        AddCandidates(items, source);
        return items;
    }

    private static void AddCandidates(Dictionary<string, GearItem> candidates, GearList items)
    {
        if (items == null)
            return;
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (Available(item))
                candidates.TryAdd(Key(item), item);
        }
    }

    private static void SetItem(RadialMenuArm arm, GearItem item)
    {
        bool hover = arm.IsHoveredOver();
        arm.SetRadialInfoGear(arm.m_GearCallback, item);
        arm.SetHoverColor(hover);
    }

    private static string Key(GearItem item) => Utils.SanitizePrefabName(item.name);

    private static bool Available(GearItem item)
    {
        if (!item)
            return false;
        if (item.m_InPlayerInventory)
            return true;
        if (!item.m_WaterSupply)
            return false;
        var inventory = GameManager.GetInventoryComponent();
        return inventory && inventory.GetPotableWaterSupply() == item;
    }
}
