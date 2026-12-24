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
    internal const string Version = "1.2.0";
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
            (Method(typeof(Inventory), nameof(Inventory.RemoveUnits), typeof(GearItem), typeof(int)), null, Hook(nameof(InventoryChanged)), null),
            (Method(arm, nameof(RadialMenuArm.UpdateStackLabel)), null, Hook(nameof(UpdateCount)), null),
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
    private static void UpdateCount(RadialMenuArm __instance) => RadialMod.Editor.UpdateCount(__instance);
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
        internal string OriginalPreference;
        internal List<PhysicalItem> Choices;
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
    private readonly string sessionId = Guid.NewGuid().ToString("N");
    private readonly Dictionary<string, GearItem> physicalGear = new(StringComparer.Ordinal);
    private List<PhysicalItem> physicalItems;
    private SlotAssignment[] layout;
    private string[] defaults;
    private Dictionary<int, string> slotPreferences;
    private Dictionary<int, string> rebuildingPreferences;
    private Panel_ActionsRadial.RadialGearDelegate gearCallback;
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
            slotPreferences = rebuildingPreferences ?? SlotSelection.OpenPreferences(preferences.Get(menu));
            defaults = new string[slots.Length - 1];
            gearCallback = null;
            for (int i = 0; i < defaults.Length; i++)
            {
                var item = EditableGear(slots[i]);
                if (!item)
                    continue;
                defaults[i] = PhysicalItem.GroupKey(Key(item), IsHot(item));
                gearCallback ??= slots[i].m_GearCallback;
            }
            if (gearCallback == null)
                return;
            ReadPhysicalItems(vanilla);
            ApplyLayout(restoreGroups: true);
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
            if (edit == null && wheel == 0 && !inventoryChanged && !Input.GetMouseButtonDown(0))
                return;

            if (!PanelActive(instance) || !Application.isFocused || GameManager.m_IsPaused
                || InterfaceManager.ShouldImmediatelyExitOverlay() || Utils.IsGamepadActive())
            {
                Close(instance);
                return;
            }

            if (!inventoryChanged && layout != null && (wheel != 0 || Input.GetMouseButtonDown(0)))
                inventoryChanged = PhysicalItemsChanged();

            if (inventoryChanged)
            {
                if (edit != null)
                    BlockPlacement(instance);
                Rebuild(instance);
                return;
            }

            if (edit != null)
                BlockPlacement(instance);
            if (Input.GetMouseButtonDown(0) || InputManager.GetEscapePressed(instance)
                || !InputManager.GetRadialButtonHeldDown(instance))
            {
                Finish(commit: true);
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
        rebuildingPreferences = slotPreferences;
        if (layout != null)
            SlotSelection.RememberGroups(rebuildingPreferences, layout);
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
            rebuildingPreferences = null;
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
            ResetOpenMenu();
        }
        catch (Exception ex)
        {
            Disable(ex);
        }
    }

    private void ResetOpenMenu()
    {
        panel = null;
        actionForEmpty = null;
        inventoryChanged = false;
        layout = null;
        physicalItems = null;
        physicalGear.Clear();
        gearCallback = null;
        defaults = null;
        slotPreferences = null;
    }

    internal void CheckClosed()
    {
        if (panel && !PanelActive(panel))
            Close(panel);
        else if (!panel && edit != null)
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
        blockedPanel = null;
        ResetOpenMenu();
        preferences.ClearTransient();
    }

    private bool UpdateTarget(int hover, Vector3 pointer)
    {
        if (!TryGetItemArms(panel, out var arms) || hover < 0 || hover >= arms.Length - 1
            || !arms[0] || !WithinRadialRim(arms[0].m_BG, pointer))
            return false;
        if (layout == null || gearCallback == null || !arms[hover] || arms[hover].IsBackButton())
            return false;
        if (edit?.Slot == hover)
            return true;

        Finish(commit: true);
        var choices = SlotSelection.Choices(hover, layout, physicalItems);
        if (choices.Count < 2)
            return false;
        for (int slot = 0; slot < defaults.Length; slot++)
            defaults[slot] = layout[slot]?.Item.Type;
        slotPreferences.TryGetValue(hover, out string originalPreference);
        edit = new Edit { Slot = hover, OriginalPreference = originalPreference, Choices = choices };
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
        int steps = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(wheel)), 1, edit.Choices.Count);
        for (int step = 0; step < steps; step++)
            edit.Index = SlotSelection.Step(edit.Index, direction, edit.Choices.Count);

        if (edit.Index == 0)
            RestoreOriginalPreference(edit);
        else
            slotPreferences[edit.Slot] = edit.Choices[edit.Index]?.Preference ?? string.Empty;
        ApplyLayout();
    }

    private void RestoreOriginalPreference(Edit ended)
    {
        if (ended.OriginalPreference == null)
            slotPreferences.Remove(ended.Slot);
        else
            slotPreferences[ended.Slot] = ended.OriginalPreference;
    }

    private void Finish(bool commit)
    {
        var ended = edit;
        if (ended == null)
            return;
        edit = null;
        if (commit && ended.Index != 0)
            preferences.Set(menu, ended.Slot, slotPreferences[ended.Slot], layout);
        else if (!commit && panel && panel.IsEnabled())
        {
            RestoreOriginalPreference(ended);
            ApplyLayout();
        }
    }

    private void BlockPlacement(Panel_ActionsRadial instance)
    {
        blockedPanel = instance;
        blockedFrame = Time.frameCount;
    }

    private void Disable(Exception ex)
    {
        var failedPanel = panel;
        Ready = false;
        try { Finish(commit: false); }
        catch (Exception restoreError) { log.Warning($"Could not restore the radial slot: {restoreError.Message}"); }
        ResetOpenMenu();
        building = null;
        if (failedPanel && failedPanel.IsEnabled())
        {
            try { failedPanel.Enable(false, true); }
            catch (Exception closeError) { log.Warning($"Could not close the affected radial menu: {closeError.Message}"); }
        }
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

    private bool PhysicalItemsChanged()
    {
        foreach (var item in physicalItems)
        {
            var gear = physicalGear[item.Identity];
            if (!Available(gear) || Units(gear) != item.Units || IsHot(gear) != item.IsHot)
                return true;
        }
        return false;
    }

    private void ReadPhysicalItems(GearList source)
    {
        physicalGear.Clear();
        physicalItems = new List<PhysicalItem>();
        for (int index = 0; index < source.Count; index++)
        {
            var item = source[index];
            if (!Available(item))
                continue;
            string guid = ObjectGuid.MaybeGetGuidFromGameObject(item.gameObject);
            string identity = sessionId + ":" + item.GetInstanceID();
            int units = Units(item);
            if (units > 0 && physicalGear.TryAdd(identity, item))
                physicalItems.Add(new PhysicalItem(Key(item), identity, units,
                    string.IsNullOrEmpty(guid) ? identity : guid, IsHot(item)));
        }
    }

    private void ApplyLayout(bool restoreGroups = false)
    {
        var next = SlotSelection.Restore(defaults, slotPreferences, physicalItems, restoreGroups);
        var arms = panel.m_RadialArms;
        layout = next;
        int hovered = panel.MousePosToIndex();
        // Clear displaced representatives before assigning new ones.
        for (int slot = 0; slot < next.Length; slot++)
        {
            var arm = arms[slot];
            var assignment = next[slot];
            var item = assignment == null ? null : physicalGear[assignment.Item.Identity];
            if (arm.GetGearItem() != item)
                arm.SetEnabled(false);
        }
        for (int slot = 0; slot < next.Length; slot++)
        {
            var arm = arms[slot];
            var assignment = next[slot];
            if (assignment != null)
            {
                var item = physicalGear[assignment.Item.Identity];
                if (arm.GetGearItem() != item || !arm.m_RadialArmEnabled)
                {
                    arm.SetRadialInfoGear(gearCallback, item);
                    arm.SetEnabled(true);
                }
            }
            arm.SetHoverColor(slot == hovered);
            UpdateCount(arm);
        }
    }

    internal void UpdateCount(RadialMenuArm arm)
    {
        if (layout == null || !panel || !arm || arm.m_ActionsRadial != panel)
            return;
        var arms = panel.m_RadialArms;
        for (int slot = 0; slot < layout.Length; slot++)
        {
            if (arms[slot] != arm)
                continue;
            var assignment = layout[slot];
            if (assignment != null && arm.m_StackLabel)
                arm.m_StackLabel.text = assignment.Count > 1 ? assignment.Count.ToString() : "";
            return;
        }
    }

    private static int Units(GearItem item) => item.m_StackableItem ? item.m_StackableItem.m_Units : 1;

    private static bool IsHot(GearItem item)
    {
        var food = item.m_FoodItem;
        return food && food.IsHot();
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
