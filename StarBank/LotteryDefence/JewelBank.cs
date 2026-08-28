using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using StarBank.Bank_Stuffs;

namespace StarBank.LotteryDefence
{
    /// <summary>
    /// The JEWEL inventory (the map's gacha jewels), stored in the current map's
    /// main bank under section T6O1V2W3E5Y7Z2O9 across six keys (pages) of five
    /// slots = 30. Each slot is a 20-character keyD-encrypted record:
    ///   salt2 + grade(1) + stats1-4(4) + salt2 + stats5-9(5) + salt2
    ///   + type(2) + effectRoll(1) + salt1
    ///
    /// grade (field 0): 0 Regular, 1 Triangular, 2 Square jewel; 3-9 = a NAMED or
    /// MYTH jewel whose visible enhancement is (grade - 3), i.e. +0..+6.
    /// type (field 10): for a Regular/Triangular/Square jewel it is the COLOUR
    /// (1 Purple, 2 Green, 3 Red, 4 Yellow); for a named jewel it is the jewel id
    /// (1-24), and 51-56 are the Myth jewels. Named/Myth jewels carry a signature
    /// effect (SignatureEffects), effectRoll (field 11) scales that effect.
    /// Nine base stat rolls (0-5) display as roll x multiplier.
    /// Standard Starcode checksum, so writing is safe.
    /// (Verified against a real save: three Square Green/Red Jewels.)
    /// </summary>
    public class JewelBank
    {
        private const string SECTION = "T6O1V2W3E5Y7Z2O9";
        public static readonly string[] PageKeys =
        {
            "Q1X2T5Y9A3I8M4D6W2Q1", "R8W9X6G2U2I4F6A6Q8W2", "C2Q9H6R7N2Y8Q6C5Y7W9",
            "S6G5T8R7Z2X3Q4H5U6S8", "Q9S6I8C2A3Y6Q7G8V1F6", "K9O8Y7Q5C2S9Q3T4X8G4",
        };
        public const int SlotsPerPage = 5;
        public const int SlotCount = 30;   //6 pages x 5

        //Nine base stats and their on-screen multiplier (roll x mult); verified
        //against the map's gv_DA5B0570[0] / gv_10E37485[0] tables.
        public static readonly string[] StatNames =
        {
            "Attack Damage", "Attack Speed", "Skill Damage", "Final Damage", "Acceleration",
            "Cooldown Reduction", "Movement Speed", "Kill Mineral Chance", "Kill Gas Chance",
        };
        public static readonly int[] StatMultipliers = { 10, 5, 10, 1, 2, 10, 10, 1, 2 };

        //Caps the game itself uses, so the editor cannot create impossible jewels.
        public const int MaxStatRoll = 5;
        public const int MaxEffectRoll = 9;    //field 11 (effect scaling)
        public const int MaxEnhance = 6;        //named jewels: grade 3..9 = +0..+6

        //Jewel shapes for the low grades, and the four colours (type 1-4).
        public static readonly string[] ShapeNames = { "Regular", "Triangular", "Square" };
        public static readonly string[] ColorNames = { "Purple", "Green", "Red", "Yellow" };

        //Named jewels (grade 3+, type 1-24) and Myth jewels (type 51-56), from the
        //map's gv_D9F4E35A[3] name table.
        public static readonly (int Id, string Name)[] NamedJewels =
        {
            (1,"Passionate Garnet"), (2,"Sincere Amethyst"), (3,"Courage Aquamarine"),
            (4,"Eternity Diamond"), (5,"Lucky Emerald"), (6,"Healthy Pearl"),
            (7,"Majestic Ruby"), (8,"Wisdom Peridot"), (9,"Truth Sapphire"),
            (10,"Hopeful Opal"), (11,"Friendship Topaz"), (12,"Successful Turquoise"),
            (13,"Creative Spinel"), (14,"Bloody Bloodstone"), (15,"Fluorite of Focus"),
            (16,"Competent Lapis"), (17,"Sunlight Heliodor"), (18,"Mourning Jet"),
            (19,"Bold Agate"), (20,"Rustic Olivine"), (21,"Clairvoyant Hyacinth"),
            (22,"Natural Chrysoberyl"), (23,"Agony Padparadscha"), (24,"Tanzanite of Judge"),
            (51,"Myth Garnet"), (52,"Myth Amethyst"), (53,"Myth Aquamarine"),
            (54,"Myth Diamond"), (55,"Myth Emerald"), (56,"Myth Pearl"),
        };

        //Signature effect for each named/Myth jewel id (gv_DA5B0570[1]).
        public static readonly (int Id, string Desc)[] SignatureEffects =
        {
            (1,"Attack Damage +200% & Attack Speed -30%"),
            (2,"Acceleration +25% & Movement Speed +100%"),
            (3,"Change this unit to RXD rank"),
            (4,"Breakthrough does not destroy this unit but makes it 0"),
            (5,"Increase 30% Final Damage when used on 5 breakthrough units"),
            (6,"Unit's Upgrade Value +100%"),
            (7,"Attack Damage +150% & Movement Speed -75%"),
            (8,"Detect cloaked units around this unit"),
            (9,"Accelerates twice as fast for 20 mins"),
            (10,"The number of uses of the Jewel is charged by 3"),
            (11,"Attack Speed +15% & this Jewel applies to 2 units"),
            (12,"If this unit kills a Golden Raptor, EXP Jackpot chance +3x"),
            (13,"After 20 minutes, Unit Acceleration +20%"),
            (14,"Total damage +20%, but a 9% chance the unit is destroyed"),
            (15,"+20% after -80% total damage for 30 minutes"),
            (16,"Attack damage +10% every 10 rounds (up to 20)"),
            (17,"Attack damage +200% & -10% every 20 rounds"),
            (18,"Select 2 units, applies to a random 1: Total Damage +20%"),
            (19,"Unit acceleration +9%, up to 3 units (destroy risk scales)"),
            (20,"Final enhancement success rate 10x and effect 3x"),
            (21,"Attack power +150%, range +3, cannot move"),
            (22,"All basic options maxed out"),
            (23,"No normal attacks for 108 minutes, then total damage +33%"),
            (24,"Select 2 units: swap upgrade/limit-break, both disabled"),
            (51,"Attack Damage +250% & Attack Speed +30%"),
            (52,"Acceleration +40% & Movement Speed +150%"),
            (53,"Change equipped unit to RXD rank (2 -> SXD rank)"),
            (54,"Not destroyed by limit breaking, becomes 0, +40 gas"),
            (55,"Total damage +45% (only 3++ Limit Break units)"),
            (56,"Unit's Upgrade Value +225%"),
        };

        public static bool IsColor(int type) => type >= 1 && type <= 4;
        public static bool IsNamedId(int type) => (type >= 1 && type <= 24) || (type >= 51 && type <= 56);

        public sealed class Jewel
        {
            public int Grade;         //0 Regular,1 Triangular,2 Square; 3-9 named/Myth (+0..+6)
            public int[] Stats = new int[9];
            public int Type;          //colour (1-4) for grade 0-2, jewel id for grade 3+
            public int EffectRoll;    //field 11 (scales the signature effect)

            public bool IsEmpty => Grade == 0 && Type == 0 && EffectRoll == 0 && Stats.All(s => s == 0);
            public bool IsNamed => Grade >= 3;
            public bool IsMyth => Grade >= 3 && Type >= 51;
            /// <summary>Visible enhancement for a named/Myth jewel (+0..+6); 0 for plain jewels.</summary>
            public int Enhance => Grade >= 3 ? Math.Min(MaxEnhance, Grade - 3) : 0;

            /// <summary>Full display name, e.g. "Square Green Jewel" or "Myth Garnet +6".</summary>
            public string DisplayName
            {
                get
                {
                    if(Grade <= 2)
                    {
                        string shape = ShapeNames[Math.Max(0, Math.Min(2, Grade))];
                        string color = (Type >= 1 && Type <= 4) ? ColorNames[Type - 1] + " " : "";
                        return $"{shape} {color}Jewel";
                    }
                    string named = NamedJewels.FirstOrDefault(n => n.Id == Type).Name ?? $"Jewel {Type}";
                    return Enhance > 0 ? $"{named} +{Enhance}" : named;
                }
            }

            public string SignatureEffect =>
                Grade >= 3 ? (SignatureEffects.FirstOrDefault(e => e.Id == Type).Desc ?? "") : "";
        }

        public Bank Bank { get; private set; }
        public bool Found { get; private set; }
        public Jewel[] Slots { get; } = new Jewel[SlotCount];

        public JewelBank()
        {
            for(int i = 0; i < SlotCount; i++)
                Slots[i] = new Jewel();
        }

        public static JewelBank FromBank(Bank mainBank)
        {
            JewelBank result = new JewelBank { Bank = mainBank };
            Bank.Section section = mainBank?.Sections.FirstOrDefault(s => s.Name == SECTION);
            if(section == null)
                return result;

            CurrentMapSave.DeriveKeys(mainBank.BankInfo.PlayerNumber, out _, out _, out _, out string keyD);

            for(int page = 0; page < PageKeys.Length; page++)
            {
                Bank.Key key = section.Keys.FirstOrDefault(k => k.Name == PageKeys[page]);
                if(key == null || !Starcode.Validate(key.Value, 4))
                    continue;
                string decoded;
                try { decoded = Starcode.Decrypt(Starcode.StripHash(key.Value, 4), keyD); }
                catch(ArgumentException) { continue; }

                for(int s = 0; s < SlotsPerPage && (s * 20 + 20) <= decoded.Length; s++)
                {
                    result.Slots[page * SlotsPerPage + s] = ParseSlot(decoded, s * 20);
                    result.Found = true;
                }
            }
            return result;
        }

        private static Jewel ParseSlot(string d, int p)
        {
            //[salt 0-1][grade 2][stats1-4 = 3-6][salt 7-8][stats5-9 = 9-13]
            //[salt 14-15][type 16-17][effectRoll 18][salt 19]
            Jewel j = new Jewel { Grade = Digit(d, p + 2) };
            j.Stats[0] = Digit(d, p + 3);
            j.Stats[1] = Digit(d, p + 4);
            j.Stats[2] = Digit(d, p + 5);
            j.Stats[3] = Digit(d, p + 6);
            j.Stats[4] = Digit(d, p + 9);
            j.Stats[5] = Digit(d, p + 10);
            j.Stats[6] = Digit(d, p + 11);
            j.Stats[7] = Digit(d, p + 12);
            j.Stats[8] = Digit(d, p + 13);
            j.Type = int.TryParse(d.Substring(p + 16, 2), out int t) ? t : 0;
            j.EffectRoll = Digit(d, p + 18);
            return j;
        }

        private static int Digit(string s, int i)
        {
            return (i < s.Length && s[i] >= '0' && s[i] <= '9') ? s[i] - '0' : 0;
        }

        private static readonly Random RANDOM = new Random();
        private static string Salt2() => RANDOM.Next(10, 100).ToString();
        private static string Salt1() => RANDOM.Next(1, 10).ToString();

        /// <summary>Composes the 30 slots back into the six T6 page values (keyD encrypted).</summary>
        public void ApplyToBank()
        {
            CurrentMapSave.DeriveKeys(Bank.BankInfo.PlayerNumber, out _, out _, out _, out string keyD);
            Bank.Section section = Bank.Sections.FirstOrDefault(s => s.Name == SECTION);
            if(section == null)
            {
                section = new Bank.Section { Name = SECTION };
                Bank.Sections.Add(section);
            }

            for(int page = 0; page < PageKeys.Length; page++)
            {
                StringBuilder payload = new StringBuilder();
                for(int s = 0; s < SlotsPerPage; s++)
                {
                    Jewel jewel = Slots[page * SlotsPerPage + s];
                    int grade = Math.Max(0, Math.Min(9, jewel.Grade));
                    int type = Math.Max(0, Math.Min(99, jewel.Type));
                    int effect = Math.Max(0, Math.Min(MaxEffectRoll, jewel.EffectRoll));
                    payload.Append(Salt2());
                    payload.Append(Digit(grade));
                    for(int i = 0; i < 4; i++) payload.Append(StatDigit(jewel.Stats[i]));
                    payload.Append(Salt2());
                    for(int i = 4; i < 9; i++) payload.Append(StatDigit(jewel.Stats[i]));
                    payload.Append(Salt2());
                    payload.Append(type.ToString("00"));
                    payload.Append(Digit(effect));
                    payload.Append(Salt1());
                }
                string encoded = Starcode.AddHash(Starcode.Encrypt(payload.ToString(), keyD), 4);
                Bank.Key key = section.Keys.FirstOrDefault(k => k.Name == PageKeys[page]);
                if(key == null)
                {
                    key = new Bank.Key { Name = PageKeys[page], Section = section };
                    section.Keys.Add(key);
                }
                key.Type = "string";
                key.Value = encoded;
            }
        }

        private static char Digit(int v) => (char) ('0' + Math.Max(0, Math.Min(9, v)));
        private static char StatDigit(int v) => (char) ('0' + Math.Max(0, Math.Min(MaxStatRoll, v)));
    }
}
