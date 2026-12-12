using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Il2Cpp;
using MelonLoader.Utils;

namespace SmartRadialMenu;

internal enum Menu
{
    Food,
    Drink,
    Medical
}

internal sealed class Preferences
{
    private readonly Dictionary<string, Dictionary<Menu, Dictionary<int, string>>> saves = new();
    private readonly Action<string> warn;
    private Dictionary<Menu, Dictionary<int, string>> transient = new();

    internal Preferences(Action<string> warn) => this.warn = warn;

    internal Dictionary<int, string> Get(Menu menu)
    {
        var data = GetSave(GetSaveKey());
        if (!data.TryGetValue(menu, out var slots) || slots == null)
            data[menu] = slots = new Dictionary<int, string>();
        return slots;
    }

    internal void Set(Menu menu, int slot, string choice)
    {
        var slots = Get(menu);
        // Moving a type to a new slot supersedes its earlier saved position.
        int previous = -1;
        foreach (var pair in slots)
        {
            if (pair.Key != slot && pair.Value == choice)
                previous = pair.Key;
        }
        if (previous >= 0)
            slots.Remove(previous);
        slots[slot] = choice;

        string key = GetSaveKey();
        if (key == null)
            return;
        string path = SavePath(key);
        string pending = path + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(pending, JsonSerializer.Serialize(saves[key]));
            File.Move(pending, path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            warn($"Could not write radial preferences for {key}: {ex.Message}");
        }
    }

    internal void ClearTransient() => transient = new();

    private Dictionary<Menu, Dictionary<int, string>> GetSave(string key)
    {
        if (key == null)
            return transient;
        if (saves.TryGetValue(key, out var data))
            return data;

        string path = SavePath(key);
        try
        {
            if (File.Exists(path))
                data = JsonSerializer.Deserialize<Dictionary<Menu, Dictionary<int, string>>>(File.ReadAllText(path));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            warn($"Could not read radial preferences for {key}: {ex.Message}");
        }
        return saves[key] = data ?? new();
    }

    private static string SavePath(string key) =>
        Path.Combine(MelonEnvironment.UserDataDirectory, "SmartRadialMenu", key + ".json");

    private static string GetSaveKey()
    {
        uint gameId = SaveGameSystem.m_CurrentGameId;
        return gameId != 0 && SaveGameSystem.m_CurrentGameMode == SaveSlotType.SANDBOX
            ? $"Survival-{gameId:X8}" : null;
    }
}
