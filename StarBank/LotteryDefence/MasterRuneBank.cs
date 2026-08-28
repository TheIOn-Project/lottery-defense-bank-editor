using System;
using System.Collections.Generic;
using System.Linq;
using StarBank.Bank_Stuffs;

namespace StarBank.LotteryDefence
{
    /// <summary>
    /// The Master / Ultimate RUNE loadout: five rune SLOTS, each stored in its own
    /// section of the current map's main bank, Starcode-encrypted with keyC (player
    /// handle chars 8-11) and a standard 4-char checksum, so writing is safe. A slot
    /// is UNLOCKED only when its section already exists with a valid rune; locked
    /// slots have no section and this editor never creates one, so a player cannot be
    /// given a rune in a slot they have not unlocked in-game.
    ///
    /// Each rune is a 24-char record (Ultimate extends to 36); we keep the raw
    /// decoded string and splice edits into it so unknown bytes are preserved.
    /// Record (1-based): [1-2] exists  [3-5] serial  [6] modifier(1-5)
    ///   [7-8] Attack Damage  [9-10] Attack Speed  [11-12] Skill Damage
    ///   [13-14] Bonus Minerals  [15-16] Bonus Gas  [17-18] Lives
    ///   [19-20] Critical  [21-22] SP Bonus  [23-24] enhance(+N)  [25-36] Ultimate extras
    ///
    /// Verified against a real save: slot 1 (V9E2...) Protoss Mech +6 with
    /// AD 11 AS 15 Skill 36 Min 4 Gas 17 Lives 14; slot 2 (Q2L5...) Protoss Mech +0.
    /// </summary>
    public class MasterRuneBank
    {
        //The five rune-slot sections, in slot order (from the map's load blocks).
        public static readonly string[] SlotSections =
        {
            "V9E2K1N5J8W3S1", "Q2L5M1W2C6LZ2X3", "O6N3K1M2N2Q2Z2",
            "P4M1I3O4N3Z3N6E3", "X5O3M4G9A1B4E2",
        };
        public const int SlotCount = 5;

        public static readonly string[] StatNames =
        {
            "Attack Damage", "Attack Speed", "Skill Damage", "Bonus Minerals",
            "Bonus Gas", "Lives", "Critical", "SP Bonus",
        };
        public static readonly int[] StatMax = { 15, 15, 45, 4, 18, 15, 99, 99 };
        private static readonly int[] StatPos = { 6, 8, 10, 12, 14, 16, 18, 20 };
        private const int ModifierPos = 5;
        private const int EnhancePos = 22;
        public const int MaxEnhance = 30;
        public const int RecordLength = 24;

        public static readonly (int Id, string Desc)[] Modifiers =
        {
            (0, "None"),
            (1, "Terran Bio Max Upgrade +1"),
            (2, "Terran Mech Max Upgrade +1"),
            (3, "Zerg Max Upgrade +1"),
            (4, "Protoss Bio Max Upgrade +1"),
            (5, "Protoss Mech Max Upgrade +1"),
        };

        public sealed class Rune
        {
            public int Slot;             //0-based slot index
            public bool Unlocked;        //true when the slot's section exists with a valid rune
            public string Raw;           //full decoded record (unknown bytes preserved)
            public int Modifier;         //[6] 1-5, 0 = none
            public int[] Stats = new int[8];
            public int Enhance;          //[23-24]

            public string ModifierName =>
                Modifiers.FirstOrDefault(m => m.Id == Modifier).Desc ?? "None";
        }

        public Bank Bank { get; private set; }
        public bool Found { get; private set; }
        public Rune[] Slots { get; } = new Rune[SlotCount];

        public MasterRuneBank()
        {
            for(int i = 0; i < SlotCount; i++)
                Slots[i] = new Rune { Slot = i, Unlocked = false };
        }

        private static int Two(string s, int pos) =>
            (pos + 2 <= s.Length && int.TryParse(s.Substring(pos, 2), out int v)) ? v : 0;
        private static int One(string s, int pos) =>
            (pos < s.Length && s[pos] >= '0' && s[pos] <= '9') ? s[pos] - '0' : 0;

        public static MasterRuneBank FromBank(Bank mainBank)
        {
            MasterRuneBank result = new MasterRuneBank { Bank = mainBank };
            if(mainBank == null)
                return result;
            CurrentMapSave.DeriveKeys(mainBank.BankInfo.PlayerNumber, out _, out _, out string keyC, out _);

            for(int slot = 0; slot < SlotCount; slot++)
            {
                Bank.Section section = mainBank.Sections.FirstOrDefault(s => s.Name == SlotSections[slot]);
                Bank.Key key = section?.Keys.FirstOrDefault(k => k.Name == SlotSections[slot]);
                if(key == null || key.Value == null || !Starcode.Validate(key.Value, 4))
                    continue;
                string dec;
                try { dec = Starcode.Decrypt(Starcode.StripHash(key.Value, 4), keyC); }
                catch(ArgumentException) { continue; }
                if(dec.Length < RecordLength || !dec.All(c => c >= '0' && c <= '9'))
                    continue;   //random-filled / not a real rune: slot stays locked

                Rune r = result.Slots[slot];
                r.Unlocked = true;
                r.Raw = dec;
                r.Modifier = One(dec, ModifierPos);
                r.Enhance = Two(dec, EnhancePos);
                for(int i = 0; i < 8; i++) r.Stats[i] = Two(dec, StatPos[i]);
                result.Found = true;
            }
            return result;
        }

        /// <summary>
        /// Writes edited runes back, only for UNLOCKED slots, splicing fields into
        /// each raw record (unknown bytes preserved). Locked slots are never created.
        /// </summary>
        public void ApplyToBank()
        {
            if(Bank == null)
                return;
            CurrentMapSave.DeriveKeys(Bank.BankInfo.PlayerNumber, out _, out _, out string keyC, out _);

            for(int slot = 0; slot < SlotCount; slot++)
            {
                Rune r = Slots[slot];
                if(!r.Unlocked || r.Raw == null)
                    continue;   //locked slot: never write / create
                Bank.Section section = Bank.Sections.FirstOrDefault(s => s.Name == SlotSections[slot]);
                Bank.Key key = section?.Keys.FirstOrDefault(k => k.Name == SlotSections[slot]);
                if(key == null)
                    continue;

                char[] rec = r.Raw.ToCharArray();
                rec[ModifierPos] = (char) ('0' + Math.Max(0, Math.Min(5, r.Modifier)));
                for(int i = 0; i < 8; i++)
                    WriteTwo(rec, StatPos[i], Math.Max(0, Math.Min(StatMax[i], r.Stats[i])));
                WriteTwo(rec, EnhancePos, Math.Max(0, Math.Min(MaxEnhance, r.Enhance)));
                string spliced = new string(rec);

                key.Type = "string";
                key.Value = Starcode.AddHash(Starcode.Encrypt(spliced, keyC), 4);
            }
        }

        private static void WriteTwo(char[] rec, int pos, int value)
        {
            if(pos + 2 > rec.Length)
                return;
            string two = value.ToString("00");
            rec[pos] = two[0];
            rec[pos + 1] = two[1];
        }
    }
}
