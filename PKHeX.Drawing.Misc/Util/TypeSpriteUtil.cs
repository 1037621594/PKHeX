using System.Drawing;
using PKHeX.Core;
using PKHeX.Drawing;
using PKHeX.Drawing.Misc.Properties;

namespace PKHeX.Drawing.Misc;

/// <summary>
/// Provides utility methods for retrieving type sprite images for Pokémon types.
/// </summary>
public static class TypeSpriteUtil
{
    private static Bitmap? Get(string name) => Resources.ResourceManager.GetObject(name) as Bitmap;

    /// <summary>
    /// Gets the wide type sprite image for the specified type and generation.
    /// </summary>
    /// <param name="type">The type index.</param>
    /// <param name="generation">The game generation (default: latest).</param>
    /// <returns>A <see cref="Bitmap"/> representing the wide type sprite, or null if not available.</returns>
    public static Bitmap? GetTypeSpriteWide(byte type, byte generation = Latest.Generation)
    {
        if (generation <= 2)
            type = (byte)((MoveType)type).GetMoveTypeGeneration(generation);
        return Get($"type_wide_{type:00}");
    }

    /// <summary>
    /// Gets the icon type sprite image for the specified type and generation.
    /// </summary>
    /// <param name="type">The type index.</param>
    /// <param name="generation">The game generation (default: latest).</param>
    /// <returns>A <see cref="Bitmap"/> representing the icon type sprite, or null if not available.</returns>
    public static Bitmap? GetTypeSpriteIcon(byte type, byte generation = Latest.Generation)
    {
        if (generation <= 2)
            type = (byte)((MoveType)type).GetMoveTypeGeneration(generation);
        return Get($"type_icon_{type:00}");
    }

    /// <summary>
    /// Gets the small icon type sprite image for the specified type and generation.
    /// </summary>
    /// <param name="type">The type index.</param>
    /// <param name="generation">The game generation (default: latest).</param>
    /// <returns>A <see cref="Bitmap"/> representing the small icon type sprite, or null if not available.</returns>
    public static Bitmap? GetTypeSpriteIconSmall(byte type, byte generation = Latest.Generation)
    {
        if (generation <= 2)
            type = (byte)((MoveType)type).GetMoveTypeGeneration(generation);
        return Get($"type_icon_s_{type:00}");
    }

    /// <summary>
    /// Gets the gem type sprite image for the specified type.
    /// </summary>
    /// <param name="type">The type index.</param>
    /// <returns>A <see cref="Bitmap"/> representing the gem type sprite, or null if not available.</returns>
    public static Bitmap? GetTypeSpriteGem(byte type)
    {
        return Get($"gem_{type:00}");
    }

    /// <summary>
    /// Overlays the Pokémon's elemental type icon(s) onto the provided sprite image.
    /// </summary>
    /// <param name="sprite">Base sprite image.</param>
    /// <param name="pk">Pokémon to read the types from.</param>
    /// <param name="size">Icon width and height in pixels.</param>
    /// <param name="x">Left coordinate of the first icon.</param>
    /// <param name="y">Top coordinate of the first icon.</param>
    /// <param name="horizontal">True to place the second icon to the right of the first; otherwise below it.</param>
    public static Bitmap LayerTypeIcons(Bitmap sprite, PKM pk, int size, int x, int y, bool horizontal = false)
    {
        var pi = pk.PersonalInfo;
        var type1 = pi.Type1;
        var type2 = pi.Type2;
        var count = type2 == type1 ? 1 : 2;
        var generation = pk.Format;
        for (int i = 0; i < count; i++)
        {
            var icon = GetTypeSpriteIconSmall(i == 0 ? type1 : type2, generation);
            if (icon is null)
                continue;

            using var scaled = new Bitmap(icon, size, size);
            var px = horizontal ? x + (i * size) : x;
            var py = horizontal ? y : y + (i * size);
            sprite = ImageUtil.LayerImage(sprite, scaled, px, py);
        }
        return sprite;
    }
}
