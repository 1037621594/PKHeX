using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace PKHeX.Core;

/// <summary>
/// Extra battle information about a move that is not stored within the game data.
/// </summary>
/// <remarks>
/// Values are sourced from the 52poke move list, and reflect the latest game the move is usable in.
/// Only Simplified Chinese text is available.
/// </remarks>
public sealed class MoveDetail
{
    /// <summary> Move ID </summary>
    public ushort Move { get; }

    /// <summary> Damage category text; 物理 (physical), 特殊 (special), 变化 (status), or 极巨 (max). </summary>
    public string Category { get; }

    /// <summary> Base power text; not a fixed number when the power is variable (—/变化). </summary>
    public string Power { get; }

    /// <summary> Accuracy text; not a fixed number when the accuracy is variable (—/变化). </summary>
    public string Accuracy { get; }

    /// <summary> Base PP text. </summary>
    public string PP { get; }

    /// <summary> Effect description of the move. </summary>
    public string Description { get; }

    /// <summary> English name of the move; useful to assist searching. </summary>
    public string EnglishName { get; }

    /// <summary> Numeric base power; 0 when <see cref="Power"/> is not a fixed value. </summary>
    public int PowerValue { get; }

    /// <summary> Numeric accuracy; 0 when <see cref="Accuracy"/> is not a fixed value. </summary>
    public int AccuracyValue { get; }

    /// <summary> Numeric base PP; 0 when <see cref="PP"/> is not a fixed value. </summary>
    public int PPValue { get; }

    /// <summary> Sort order of <see cref="Category"/>; damaging categories sort before status/max. </summary>
    public int CategoryOrder { get; }

    internal MoveDetail(ushort move, string category, string power, string accuracy, string pp, string description, string english)
    {
        Move = move;
        Category = category;
        Power = power;
        Accuracy = accuracy;
        PP = pp;
        Description = description;
        EnglishName = english;
        PowerValue = ParseValue(power);
        AccuracyValue = ParseValue(accuracy);
        PPValue = ParseValue(pp);
        CategoryOrder = GetCategoryOrder(category);
    }

    private static int ParseValue(string text) => int.TryParse(text, out var value) ? value : 0;

    private static int GetCategoryOrder(string category) => category switch
    {
        "物理" => 0,
        "特殊" => 1,
        "变化" => 2,
        "极巨" => 3,
        _ => 9,
    };
}

/// <summary>
/// Repository of <see cref="MoveDetail"/> entries, indexed by move ID.
/// </summary>
public static class MoveDetails
{
    private static readonly MoveDetail?[] Entries = Load();

    /// <summary> Highest move ID that has detail data available. </summary>
    public static int MaxMoveID => Entries.Length - 1;

    /// <summary>
    /// Gets the detail for the requested <paramref name="move"/>, if available.
    /// </summary>
    public static MoveDetail? Get(ushort move) => (uint)move < (uint)Entries.Length ? Entries[move] : null;

    /// <inheritdoc cref="Get(ushort)"/>
    public static bool TryGet(ushort move, [NotNullWhen(true)] out MoveDetail? detail)
    {
        detail = Get(move);
        return detail is not null;
    }

    /// <summary>
    /// Enumerates all available details.
    /// </summary>
    public static IEnumerable<MoveDetail> GetAll()
    {
        foreach (var entry in Entries)
        {
            if (entry is not null)
                yield return entry;
        }
    }

    /// <summary>
    /// Gets the type of the <paramref name="move"/> for the requested <paramref name="context"/>.
    /// </summary>
    /// <remarks>
    /// Falls back to the latest generation table when the context does not know the move;
    /// expanded ROM hack saves can contain moves beyond the context's table.
    /// </remarks>
    public static byte GetMoveType(ushort move, EntityContext context)
    {
        if (context.IsValid)
        {
            var table = MoveInfo.GetTypeTable(context);
            if (move < table.Length)
                return table[move];
        }

        var latest = MoveInfo.GetTypeTable(EntityContext.Gen9a);
        if (move < latest.Length)
            return latest[move];

        var previous = MoveInfo.GetTypeTable(EntityContext.Gen9);
        return move < previous.Length ? previous[move] : (byte)0;
    }

    private static MoveDetail?[] Load()
    {
        var lines = Util.GetStringList("movedetail", "zh-Hans");
        if (lines.Length == 0)
            return [];

        var list = new List<MoveDetail>(lines.Length);
        ushort max = 0;
        foreach (var line in lines)
        {
            if (line.Length == 0)
                continue;

            // id \t category \t power \t accuracy \t pp \t description \t english name
            var fields = line.Split('\t');
            if (fields.Length < 7)
                continue;
            if (!ushort.TryParse(fields[0], out var id))
                continue;

            list.Add(new MoveDetail(id, fields[1], fields[2], fields[3], fields[4], fields[5], fields[6]));
            if (id > max)
                max = id;
        }

        var result = new MoveDetail?[max + 1];
        foreach (var detail in list)
            result[detail.Move] = detail;
        return result;
    }
}
