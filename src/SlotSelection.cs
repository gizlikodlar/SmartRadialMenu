using System;
using System.Collections.Generic;

namespace SmartRadialMenu;

internal static class SlotSelection
{
    internal static List<string> GetCycle(string[] visible, int slot, IEnumerable<string> eligible)
    {
        var seen = new HashSet<string>(visible, StringComparer.Ordinal);
        var cycle = new List<string> { visible[slot] };
        foreach (string id in eligible)
        {
            if (seen.Add(id))
                cycle.Add(id);
        }

        cycle.Sort(1, cycle.Count - 1, StringComparer.Ordinal);
        return cycle;
    }

    internal static int Step(int index, int direction, int count) =>
        (index + direction + count) % count;

    internal static string[] Restore(
        string[] defaults, IReadOnlyDictionary<int, string> preferences, ISet<string> eligible,
        IReadOnlyList<string> fallback)
    {
        var result = new string[defaults.Length];
        var reserved = new HashSet<string>(StringComparer.Ordinal);
        for (int slot = 0; slot < result.Length; slot++)
        {
            if (preferences.TryGetValue(slot, out string chosen) && eligible.Contains(chosen) && reserved.Add(chosen))
                result[slot] = chosen;
        }

        var assigned = new HashSet<string>(reserved, StringComparer.Ordinal);
        for (int slot = 0; slot < result.Length; slot++)
        {
            if (result[slot] == null && !reserved.Contains(defaults[slot]))
            {
                result[slot] = defaults[slot];
                assigned.Add(defaults[slot]);
            }
        }

        int next = 0;
        for (int slot = 0; slot < result.Length; slot++)
        {
            if (result[slot] != null)
                continue;
            while (next < fallback.Count && !assigned.Add(fallback[next]))
                next++;
            if (next == fallback.Count)
                return defaults;
            result[slot] = fallback[next++];
        }
        return result;
    }
}
