using System;
using System.Collections.Generic;

namespace PKHeX.Core;

/// <summary>
/// Effect descriptions for abilities, sourced from the 52poke ability list.
/// </summary>
/// <remarks>
/// Only Simplified Chinese text is available.
/// </remarks>
public static class AbilityDescriptions
{
    private static readonly string[] Entries = Load();

    /// <summary>
    /// Gets the effect description for the requested <paramref name="ability"/>, or an empty string if unavailable.
    /// </summary>
    public static string Get(int ability) => (uint)ability < (uint)Entries.Length ? Entries[ability] : string.Empty;

    private static string[] Load()
    {
        var lines = Util.GetStringList("abilitydetail", "zh-Hans");
        if (lines.Length == 0)
            return [];

        var entries = new List<(int Id, string Text)>(lines.Length);
        var max = 0;
        foreach (var line in lines)
        {
            // id \t description
            var split = line.IndexOf('\t');
            if (split <= 0)
                continue;
            if (!int.TryParse(line.AsSpan(0, split), out var id) || id < 0)
                continue;

            var description = line[(split + 1)..];
            if (description.Length == 0)
                continue;

            entries.Add((id, description));
            if (id > max)
                max = id;
        }

        var result = new string[max + 1];
        Array.Fill(result, string.Empty);
        foreach (var (id, text) in entries)
            result[id] = text;
        return result;
    }
}
