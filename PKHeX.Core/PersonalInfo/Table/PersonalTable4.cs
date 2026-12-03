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

    public PersonalInfo4 this[int index] => GetExpanded(index) ?? Table[(uint)index < Table.Length ? index : 0];
    public PersonalInfo4 this[ushort species, byte form] => GetExpanded(species) ?? Table[GetFormIndex(species, form)];
    public PersonalInfo4 GetFormEntry(ushort species, byte form) => GetExpanded(species) ?? Table[GetFormIndex(species, form)];

    // Expanded ROM hack saves can hold species beyond Gen4; synthesize entries from the Gen9 table.
    private static readonly PersonalInfo4?[] Expanded = new PersonalInfo4?[Legal.MaxSpeciesID_9 + 1];

    private static PersonalInfo4? GetExpanded(int species)
    {
        if (!G4PKM.ExpandedLimits || species <= MaxSpecies || species > Legal.MaxSpeciesID_9)
            return null;
        return Expanded[species] ??= CreateExpanded(species);
    }

    private static byte ConvertType(byte type) => type >= 9 ? (byte)(type + 1) : type; // Gen4 has the ??? type at index 9

    private static PersonalInfo4 CreateExpanded(int species)
    {
        var sv = PersonalTable.SV[species];
        var data = new byte[SIZE];
        var info = new PersonalInfo4(data)
        {
            HP = sv.HP, ATK = sv.ATK, DEF = sv.DEF, SPE = sv.SPE, SPA = sv.SPA, SPD = sv.SPD,
            Type1 = ConvertType(sv.Type1), Type2 = ConvertType(sv.Type2),
            CatchRate = sv.CatchRate,
            BaseEXP = 64,
            EV_HP = sv.EV_HP, EV_ATK = sv.EV_ATK, EV_DEF = sv.EV_DEF, EV_SPE = sv.EV_SPE, EV_SPA = sv.EV_SPA, EV_SPD = sv.EV_SPD,
            Gender = sv.Gender, HatchCycles = sv.HatchCycles, BaseFriendship = sv.BaseFriendship, EXPGrowth = sv.EXPGrowth,
            EggGroup1 = sv.EggGroup1, EggGroup2 = sv.EggGroup2,
            Ability1 = (byte)sv.Ability1, Ability2 = (byte)sv.Ability2,
            Color = sv.Color,
        };
        data[0x29] = 1; // FormCount
        return info;
    }

    public int GetFormIndex(ushort species, byte form)
    {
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
        if (species > MaxSpecies)
            return false; // expanded species: forms are not defined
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
    }
}
