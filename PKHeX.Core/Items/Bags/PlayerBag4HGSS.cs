using System;
using System.Collections.Generic;
using static PKHeX.Core.InventoryType;

namespace PKHeX.Core;

public sealed class PlayerBag4HGSS : PlayerBag
{
    private const int BaseOffset = 0x644;

    public override IReadOnlyList<InventoryPouch4> Pouches { get; }
    public override IItemStorage Info { get; }

    private static InventoryPouch4[] GetPouches(ItemStorage4HGSS info) =>
    [
        new(0x000, 999, info, Items),
        new(0x294, 001, info, KeyItems),
        new(0x35C, 099, info, TMHMs),
        new(0x4F0, 999, info, MailItems),
        new(0x520, 999, info, Medicine),
        new(0x5C0, 999, info, Berries),
        new(0x6C0, 999, info, Balls),
        new(0x720, 999, info, BattleItems),
    ];

    /// <summary>
    /// Pouch layout of the expanded "Origin HeartGold" ROM hack: no Mail pouch, a larger TM pouch, every item allowed in every pouch.
    /// </summary>
    private static InventoryPouch4[] GetPouchesOrigin(IItemStorage info) =>
    [
        new(0x000, 999, info, Items, 165),
        new(0x294, 001, info, KeyItems, 50),
        new(0x35C, 099, info, TMHMs, 163),
        new(0x5E8, 999, info, Medicine, 40),
        new(0x688, 999, info, Berries, 64),
        new(0x788, 999, info, Balls, 24),
        new(0x7E8, 999, info, BattleItems, 30),
    ];

    public PlayerBag4HGSS(SAV4HGSS sav) : this(sav.General[BaseOffset..], sav.IsOrigin) { }
    public PlayerBag4HGSS(ReadOnlySpan<byte> data) : this(data, false) { }

    public PlayerBag4HGSS(ReadOnlySpan<byte> data, bool origin)
    {
        Info = origin ? ItemStorage4HGSSOrigin.Instance : (IItemStorage)ItemStorage4HGSS.Instance;
        Pouches = origin ? GetPouchesOrigin(Info) : GetPouches(ItemStorage4HGSS.Instance);
        Pouches.LoadAll(data);
    }

    public override void CopyTo(SaveFile sav) => CopyTo((SAV4HGSS)sav);
    public void CopyTo(SAV4HGSS sav) => CopyTo(sav.General[BaseOffset..]);
    public void CopyTo(Span<byte> data) => Pouches.SaveAll(data);

    public override int GetMaxCount(InventoryType type, int itemIndex)
    {
        if (Info is ItemStorage4HGSSOrigin)
            return GetMaxCount(type); // hack items share IDs with HMs; don't restrict
        if (type is TMHMs && ItemConverter.IsItemHM4((ushort)itemIndex))
            return 1;
        return GetMaxCount(type);
    }
}
