using System;

namespace PKHeX.Core;

/// <summary>
/// Item storage for the expanded "Origin HeartGold" ROM hack: every item ID exists and can be placed in any pouch.
/// </summary>
public sealed class ItemStorage4HGSSOrigin : IItemStorage
{
    public static readonly ItemStorage4HGSSOrigin Instance = new();

    public const int MaxItemID = Legal.MaxItemID_9a;

    private static readonly ushort[] All = GetAll();

    private static ushort[] GetAll()
    {
        var result = new ushort[MaxItemID];
        for (int i = 0; i < result.Length; i++)
            result[i] = (ushort)(i + 1);
        return result;
    }

    /// <summary> All item IDs (excluding 0). </summary>
    public static ReadOnlySpan<ushort> AllItems => All;

    public bool IsLegal(InventoryType type, int itemIndex, int itemCount) => true;

    public ReadOnlySpan<ushort> GetItems(InventoryType type) => All;
}
