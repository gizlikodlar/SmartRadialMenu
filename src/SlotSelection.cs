using System;
using System.Collections.Generic;

namespace SmartRadialMenu;

internal static class SlotSelection
{
    internal static List<string> GetCycle(string original, IEnumerable<string> eligible)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal) { original };
        var cycle = new List<string> { original };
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
        string[] defaults, IReadOnlyDictionary<int, string> preferences, ISet<string> eligible)
    {
        var result = (string[])defaults.Clone();
        for (int slot = 0; slot < result.Length; slot++)
        {
            if (defaults[slot] != null && preferences.TryGetValue(slot, out string chosen) && eligible.Contains(chosen))
                result[slot] = chosen;
        }
        return result;
    }
}
