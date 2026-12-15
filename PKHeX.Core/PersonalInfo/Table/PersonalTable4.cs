using System;
using static PKHeX.Core.Species;

namespace PKHeX.Core;

/// <summary>
/// Personal Table storing <see cref="PersonalInfo4"/> used in Generation 4 games.
/// </summary>
public sealed class PersonalTable4 : IPersonalTable, IPersonalTable<PersonalInfo4>
{
    private readonly PersonalInfo4[] Table;
    private const int SIZE = PersonalInfo4.SIZE;
    private const ushort MaxSpecies = Legal.MaxSpeciesID_4;
    public ushort MaxSpeciesID => G4PKM.ExpandedLimits ? Legal.MaxSpeciesID_9 : MaxSpecies;
    public int Count => Table.Length;

    public PersonalTable4(Memory<byte> data)
    {
        Table = new PersonalInfo4[data.Length / SIZE];
        var count = data.Length / SIZE;
        for (int i = 0, ofs = 0; i < count; i++, ofs += SIZE)
        {
            var slice = data.Slice(ofs, SIZE);
            Table[i] = new PersonalInfo4(slice);
        }
    }

    public PersonalInfo4 this[int index] => GetOrigin(index) ?? Table[(uint)index < Table.Length ? index : 0];
    public PersonalInfo4 this[ushort species, byte form] => GetFormEntry(species, form);
    public PersonalInfo4 GetFormEntry(ushort species, byte form) => G4PKM.ExpandedLimits && Origin is { } o
        ? o.Table[o.GetFormIndex(species, form)]
        : Table[GetFormIndex(species, form)];

    #region Expanded ROM hack ("Origin HeartGold") data
    /// <summary>
    /// Personal data extracted from the ROM hack (a/0/0/2, 52 bytes per entry; forms after the species block)
    /// and its (species, form) -> entry lookup table (from arm9).
    /// </summary>
    private sealed class OriginData
    {
        public readonly PersonalInfo4[] Table;
        private readonly System.Collections.Generic.Dictionary<int, int> Forms = new();

        public OriginData(Memory<byte> data, ReadOnlySpan<byte> forms)
        {
            const int size = PersonalInfo4.SIZE_ORIGIN;
            Table = new PersonalInfo4[data.Length / size];
            for (int i = 0; i < Table.Length; i++)
                Table[i] = new PersonalInfo4(data.Slice(i * size, size));

            // u16 species, u16 entry index, u16 form
            for (int i = 0; i + 6 <= forms.Length; i += 6)
            {
                var species = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(forms[i..]);
                var index = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(forms[(i + 2)..]);
                var form = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(forms[(i + 4)..]);
                if (species >= Table.Length || index >= Table.Length)
                    continue;
                Forms[(species << 8) | form] = index;
                var entry = Table[species];
                if (form >= entry.OriginFormCount && form < byte.MaxValue)
                    entry.OriginFormCount = (byte)(form + 1);
            }
        }

        public int GetFormIndex(ushort species, byte form)
        {
            if (species >= Table.Length)
                return 0;
            if (form != 0 && Forms.TryGetValue((species << 8) | form, out var index))
                return index;
            return species;
        }

        public bool HasForm(ushort species, byte form) => form == 0 ? species < Table.Length : Forms.ContainsKey((species << 8) | form);

        public void CopyTypeTutors(PersonalInfo4[] vanilla)
        {
            var count = Math.Min(Math.Min(Table.Length, vanilla.Length), MaxSpecies + 1);
            for (int i = 1; i < count; i++)
                Table[i].CopyTypeTutors(vanilla[i]);

            // Form entries have no tutor data either; borrow the base species flags as well.
            foreach (var (key, index) in Forms)
            {
                var species = key >> 8;
                if (species >= count || (uint)index >= Table.Length)
                    continue;
                Table[index].CopyTypeTutors(vanilla[species]);
            }
        }
    }

    private static OriginData? _origin;

    private static OriginData? Origin
    {
        get
        {
            if (_origin is not null)
                return _origin;
            var data = Util.GetBinaryResource("personal_hgss_origin");
            var forms = Util.GetBinaryResource("personal_hgss_origin_forms");
            var origin = new OriginData(data, forms);
            CopyOriginTutors(origin);
            return _origin = origin;
        }
    }

    /// <summary> Vanilla table entries; the ROM hack data does not store type tutor flags, so they are borrowed from here. </summary>
    private static PersonalInfo4[]? _vanilla;

    private static void CopyOriginTutors(OriginData origin)
    {
        if (_vanilla is not { } vanilla)
            return;
        origin.CopyTypeTutors(vanilla);
    }

    private static PersonalInfo4? GetOrigin(int index)
    {
        if (!G4PKM.ExpandedLimits || Origin is not { } o || (uint)index >= o.Table.Length)
            return null;
        return o.Table[index];
    }
    #endregion

    public int GetFormIndex(ushort species, byte form)
    {
        if (G4PKM.ExpandedLimits && Origin is { } o)
            return o.GetFormIndex(species, form);
        if (species <= MaxSpecies)
            return Table[species].FormIndex(species, form);
        return 0;
    }

    public bool IsSpeciesInGame(ushort species) => species <= MaxSpeciesID;
    public bool IsPresentInGame(ushort species, byte form)
    {
        if (!IsSpeciesInGame(species))
            return false;
        if (form == 0)
            return true;
        if (G4PKM.ExpandedLimits && Origin is { } o)
            return o.HasForm(species, form);
        if (Table[species].HasForm(form))
            return true;
        return species switch
        {
            (int)Pichu => form == 1,
            (int)Unown => form < 28,
            (int)Castform => form < 4,
            (int)Burmy => form < 3,
            (int)Mothim => form < 3,
            (int)Cherrim => form == 1,
            (int)Shellos or (int)Gastrodon => form == 1,
            (int)Arceus => form is < 18 and not 9, // Curse type does not exist legally.
            _ => false,
        };
    }

    PersonalInfo IPersonalTable.this[int index] => this[index];
    PersonalInfo IPersonalTable.this[ushort species, byte form] => this[species, form];
    PersonalInfo IPersonalTable.GetFormEntry(ushort species, byte form) => GetFormEntry(species, form);

    public void LoadTables(BinLinkerAccessor tutors)
    {
        var table = Table;
        for (ushort i = Legal.MaxSpeciesID_4; i != 0; i--)
        {
            // Alt forms can be different bits, so don't copy from form 0.
            var form0 = table[i];
            form0.AddTypeTutors(tutors[i]);
            var fc = form0.FormCount;
            for (byte f = 1; f < fc; f++)
            {
                var index = form0.FormIndex(i, f);
                table[index].AddTypeTutors(tutors[index]);
            }
        }

        _vanilla = table;
        if (_origin is { } origin)
            CopyOriginTutors(origin);
    }
}
