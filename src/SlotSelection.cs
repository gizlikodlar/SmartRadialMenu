using System;
using System.Collections.Generic;

namespace SmartRadialMenu;

// An inventory stack has one identity and a finite number of interchangeable units.
internal sealed class PhysicalItem
{
    internal readonly string Type;
    internal readonly string Identity;
    internal readonly int Units;
    internal readonly bool IsHot;
    internal readonly string Preference;

    internal PhysicalItem(string type, string identity, int units, string persistentIdentity = null, bool isHot = false)
    {
        Type = GroupKey(type, isHot);
        IsHot = isHot;
        Identity = identity;
        Units = units;
        // A manual selection follows the same physical item as it cools.
        Preference = type + "|" + (persistentIdentity ?? identity);
    }

    internal static string GroupKey(string type, bool isHot) => isHot ? type + ":hot" : type;
}

internal sealed class SlotAssignment
{
    internal PhysicalItem Item;
    internal int Count;
    internal bool Manual;
    internal readonly Dictionary<string, int> Members = new(StringComparer.Ordinal);
}

internal static class SlotSelection
{
    internal static int Step(int index, int direction, int count) =>
        (index + direction + count) % count;

    internal static Dictionary<int, string> OpenPreferences(IReadOnlyDictionary<int, string> saved)
    {
        var result = new Dictionary<int, string>();
        foreach (var preference in saved)
            SetSavedPreference(result, preference.Key, preference.Value);
        return result;
    }

    internal static void SetSavedPreference(Dictionary<int, string> preferences, int slot, string choice)
    {
        if (string.IsNullOrEmpty(choice))
            preferences.Remove(slot);
        else
            preferences[slot] = choice;
    }

    // Negative keys store automatic group positions separately from manual item selections.
    // Earlier versions ignore these keys, so existing preference files remain compatible.
    internal static void RememberGroups(Dictionary<int, string> preferences, SlotAssignment[] layout)
    {
        for (int slot = 0; slot < layout.Length; slot++)
        {
            var assignment = layout[slot];
            string type = assignment != null && (!assignment.Manual || assignment.Count > 1)
                ? assignment.Item.Type : null;
            SetSavedPreference(preferences, ~slot, type);
        }
    }

    internal static SlotAssignment[] Restore(string[] defaults, IReadOnlyDictionary<int, string> preferences,
        IReadOnlyList<PhysicalItem> items, bool restoreGroups = false)
    {
        var result = new SlotAssignment[defaults.Length];
        var emptySlots = new HashSet<int>();
        foreach (var preference in preferences)
            if (preference.Value == string.Empty)
                emptySlots.Add(preference.Key);
        var remaining = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var item in items)
            remaining.Add(item.Identity, item.Units);

        // Exact reservations take precedence over legacy or missing physical identities.
        ReservePreferences(result, preferences, items, remaining, exact: true);
        ReservePreferences(result, preferences, items, remaining, exact: false);
        // Keep native group positions where possible. Each remaining type gets one automatic group.
        var grouped = new HashSet<string>(StringComparer.Ordinal);
        if (restoreGroups)
        {
            for (int slot = 0; slot < result.Length; slot++)
            {
                if (emptySlots.Contains(slot) || !preferences.TryGetValue(~slot, out string type)
                    || grouped.Contains(type) || result[slot] != null && result[slot].Item.Type != type)
                    continue;
                Group(result, slot, type, items, remaining, grouped);
            }
        }
        for (int slot = 0; slot < result.Length; slot++)
        {
            if (result[slot] == null && !emptySlots.Contains(slot) && defaults[slot] != null && !grouped.Contains(defaults[slot]))
                Group(result, slot, defaults[slot], items, remaining, grouped);
        }
        foreach (var item in items)
        {
            if (remaining[item.Identity] <= 0 || grouped.Contains(item.Type))
                continue;
            // A manually placed item also receives new units of its type when no automatic group remains.
            int slot = Array.FindIndex(result, assignment => assignment != null && assignment.Item.Type == item.Type);
            if (slot < 0)
            {
                for (int index = 0; index < result.Length; index++)
                {
                    if (result[index] != null || emptySlots.Contains(index))
                        continue;
                    slot = index;
                    break;
                }
            }
            if (slot < 0)
                continue;
            Group(result, slot, item.Type, items, remaining, grouped);
        }
        return result;
    }

    private static void ReservePreferences(SlotAssignment[] result, IReadOnlyDictionary<int, string> preferences,
        IReadOnlyList<PhysicalItem> items, Dictionary<string, int> remaining, bool exact)
    {
        for (int slot = 0; slot < result.Length; slot++)
        {
            if (result[slot] != null || !preferences.TryGetValue(slot, out string choice) || string.IsNullOrEmpty(choice))
                continue;
            string key = exact ? choice : choice.Split('|')[0];
            foreach (var item in items)
            {
                if ((exact ? item.Preference : item.Type) != key || remaining[item.Identity] <= 0)
                    continue;
                remaining[item.Identity]--;
                var assignment = new SlotAssignment { Item = item, Count = 1, Manual = true };
                assignment.Members.Add(item.Identity, 1);
                result[slot] = assignment;
                break;
            }
        }
    }

    private static void Group(SlotAssignment[] result, int slot, string type, IReadOnlyList<PhysicalItem> items,
        Dictionary<string, int> remaining, HashSet<string> grouped)
    {
        var assignment = result[slot] ?? new SlotAssignment();
        foreach (var item in items)
        {
            if (item.Type != type || remaining[item.Identity] <= 0)
                continue;
            assignment.Item ??= item;
            assignment.Count += remaining[item.Identity];
            assignment.Members.TryGetValue(item.Identity, out int assigned);
            assignment.Members[item.Identity] = assigned + remaining[item.Identity];
            remaining[item.Identity] = 0;
        }
        if (assignment.Item == null)
            return;
        grouped.Add(type);
        result[slot] = assignment;
    }

    // Automatic groups can donate units. Other manual slots keep their reservations.
    internal static List<PhysicalItem> Choices(int slot, SlotAssignment[] layout, IReadOnlyList<PhysicalItem> items)
    {
        var reserved = new Dictionary<string, int>(StringComparer.Ordinal);
        var displayedTypes = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 0; index < layout.Length; index++)
        {
            var assignment = layout[index];
            if (assignment == null)
                continue;
            displayedTypes.Add(assignment.Item.Type);
            if (index == slot || !assignment.Manual)
                continue;
            string identity = assignment.Item.Identity;
            reserved.TryGetValue(identity, out int count);
            reserved[identity] = count + 1;
        }
        var result = new List<PhysicalItem> { layout[slot]?.Item };
        foreach (var item in items)
        {
            reserved.TryGetValue(item.Identity, out int count);
            if (item.Units > count && item.Identity != layout[slot]?.Item.Identity)
                result.Add(item);
        }
        result.Sort(1, result.Count - 1, Comparer<PhysicalItem>.Create((left, right) =>
        {
            int order = StringComparer.Ordinal.Compare(left.Type, right.Type);
            return order != 0 ? order : StringComparer.Ordinal.Compare(left.Identity, right.Identity);
        }));
        // The usual backward scroll starts with one available representative of each hidden type.
        // Keep additional physical copies in the same cycle after those representatives.
        var hiddenRepresentatives = new List<PhysicalItem>();
        for (int index = result.Count - 1; index >= 1; index--)
        {
            if (!displayedTypes.Add(result[index].Type))
                continue;
            hiddenRepresentatives.Add(result[index]);
            result.RemoveAt(index);
        }
        hiddenRepresentatives.Reverse();
        result.AddRange(hiddenRepresentatives);
        if (layout[slot] != null)
            result.Insert(1, null);
        return result;
    }
}
