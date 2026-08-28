using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using StarBank.Bank_Stuffs;

namespace StarBank.LotteryDefence
{
    /// <summary>
    /// Typed view over the CURRENT Lottery Defense map's save banks
    /// (the obfuscated "11IlIIlIIlIIIl" main bank plus the "IlIllIllIl"
    /// mirror bank the map uses to cross-check the main stats).
    ///
    /// Everything here was reverse engineered from the map's own trigger
    /// code and verified against a real save:
    ///
    ///   Main stats (section Z0E2T6M3X2O6W2, key D):
    ///     [4-digit salt][stat A, 8][stat B, 8][stat C, 8][4-digit salt]
    ///   Mirror bank (key D), four sections with fixed shuffle layouts,
    ///   which must stay consistent with stats A and B or the map kicks
    ///   the player.
    ///   Per-difficulty records (section B6O1..., keys "1".."14", key D):
    ///     [5-digit salt]x3 [2-digit value][5-digit salt]
    ///   Saved runs (one section per mode 1..5, key C): packed digit
    ///   fields; slot is consumed when the player continues the run.
    ///
    ///   Keys, derived from the player handle ("R-S2-F-NNNNNNN", 1-based):
    ///     key A = chars 7..10, key B = chars 9..12, key C = chars 8..11,
    ///     key D = int(chars 7..10) + 2197 (or - 3416 when above 5000).
    /// </summary>
    public class CurrentMapSave
    {
        public const string MainBankName = "11IlIIlIIlIIIl";
        public const string MirrorBankName = "IlIllIllIl";

        public const string StatsSection = "Z0E2T6M3X2O6W2";
        private const string STATS_SECTION = StatsSection;
        private const string RANKS_SECTION = "B6O1Q3M8S2Y3O1P9X1";
        private const int HASH_LENGTH = 4;
        public const int DifficultyCount = 14;

        //The map treats a stat value of 99999999 as "overflowed" and reads a
        //second slot at a longer offset. We stay strictly below that so the
        //normal 32-character stat blob is always sufficient and unambiguous.
        public const int MaxStat = 99_999_998;

        public static readonly string[] DifficultyNames =
        {
            "Practice", "V. Easy", "Easy", "Normal", "Hard", "V. Hard", "Hell",
            "Inferno", "Lunatic", "Holic", "Epic", "Ultimate", "Imposs'", "The Final",
        };

        //Saved-run section per mode index (1-based); modes 1 and 2 are the
        //solo and co-op slots players actually use
        public static readonly string[] ModeSections =
        {
            "V9E2K1N5J8W3S1", "Q2L5M1W2C6LZ2X3", "O6N3K1M2N2Q2Z2",
            "P4M1I3O4N3Z3N6E3", "X5O3M4G9A1B4E2",
        };

        //Collection system (pets, announcers, sprays, rank runes):
        //four equip-slot sections, payload = keyD echo + 6 random digits +
        //2-digit item id; and the M2J5 section whose payload is keyD echo +
        //(100000 + gems) + 100 digits where digit >= 5 means "item owned".
        public static readonly string[] EquipSections =
        {
            "A42D45N7L4O4NJ3LO1JQ3", "C9O3N1P2MJ5IUJS30E45M",
            "E4O65ND1OE2K6N4I2H6", "G5O6N3M0OK1F4I2N6L4O2",
        };
        private const string COLLECTION_SECTION = "M2J5N23O2K7N6H5K4IO21";
        public const int CollectionSlots = 100;

        //The seven combat-gem equip slots, each a plain-int section in the main
        //bank (the section can differ from the key for slots 4-7). Slots unlock
        //with prestige tier, so later sections are absent until earned.
        public static readonly (string section, string key)[] GemSlots =
        {
            ("N4O2V2H9X3W4Q2", "N4O2V2H9X3W4Q2"),
            ("Y2H9W3C2H0R2C3", "Y2H9W3C2H0R2C3"),
            ("S9G7F4H1X9E4K6", "S9G7F4H1X9E4K6"),
            ("YT6O2HJ4Q3O23M", "A5I4OP2N6E4Q1J"),
            ("C2K4I5A3P2N6K42", "T6O4J1L3C2R5O2"),
            ("E9K3M4D8U4J4O1", "E3M4K5O9W1R4"),
            ("D0K3M4R8J5C9I1", "F9M5L0A1J8F4"),
        };

        private static readonly Random RANDOM = new Random();

        public Bank MainBank { get; private set; }
        public Bank MirrorBank { get; private set; }

        public string KeyA { get; private set; }
        public string KeyB { get; private set; }
        public string KeyC { get; private set; }
        public string KeyD { get; private set; }

        //The three counters in the main stats blob.  A is mirrored twice per
        //mirror section and is the account's primary progression stat.
        public int StatA { get; set; }
        public int StatB { get; set; }
        public int StatC { get; set; }

        /// <summary>Per-difficulty 2-digit record values (index 0 = Practice).  -1 = key absent.</summary>
        public int[] DifficultyRecords { get; } = new int[DifficultyCount];

        /// <summary>Decoded saved-run payload per mode (index 0 = mode 1); null when the slot is empty.</summary>
        public string[] SavedRuns { get; } = new string[ModeSections.Length];

        /// <summary>Equipped collection item id per slot (0 = empty, -1 = section unreadable).</summary>
        public int[] EquippedItems { get; } = new int[EquipSections.Length];

        /// <summary>Collection ownership per item id 1..100 (index 0 = item 1).</summary>
        public bool[] OwnedItems { get; } = new bool[CollectionSlots];

        /// <summary>The red-gem currency stored alongside the collection (offset +100000 on disk).</summary>
        public int Gems { get; set; }

        public bool CollectionFound { get; private set; }

        /// <summary>Equipped combat-gem id per slot (0 = empty).</summary>
        public int[] GemEquips { get; } = new int[GemSlots.Length];

        /// <summary>Whether each gem slot exists in the save (unlocked); locked slots are not written.</summary>
        public bool[] GemSlotUnlocked { get; } = new bool[GemSlots.Length];

        public IList<string> Warnings { get; } = new List<string>();

        public static void DeriveKeys(string playerHandle, out string keyA, out string keyB, out string keyC, out string keyD)
        {
            if(playerHandle == null || playerHandle.Length < 12)
                throw new ArgumentException("Player handle '" + playerHandle + "' is too short to derive the Lottery Defense keys");
            keyA = playerHandle.Substring(6, 4);
            keyB = playerHandle.Substring(8, 4);
            keyC = playerHandle.Substring(7, 4);
            int d = int.Parse(keyA);
            keyD = (d <= 5000 ? d + 2197 : d - 3416).ToString();
        }

        public static string FindMainBankPath()
        {
            DirectoryInfo banksFolder = new DirectoryInfo(BankInfoLoader.BanksFolder);
            if(!banksFolder.Exists)
                return null;
            return banksFolder.EnumerateFiles(MainBankName + ".SC2Bank", SearchOption.AllDirectories)
                .Where(f => BankPathParser.IsValidBankPath(f.FullName))
                .OrderByDescending(f => f.LastWriteTime)
                .Select(f => f.FullName)
                .FirstOrDefault();
        }

        public static CurrentMapSave Load(Bank mainBank, Bank mirrorBank)
        {
            CurrentMapSave save = new CurrentMapSave { MainBank = mainBank, MirrorBank = mirrorBank };
            DeriveKeys(mainBank.BankInfo.PlayerNumber, out string a, out string b, out string c, out string d);
            save.KeyA = a;
            save.KeyB = b;
            save.KeyC = c;
            save.KeyD = d;

            //Main stats
            string stats = save.DecodeValue(mainBank, STATS_SECTION, STATS_SECTION, save.KeyD);
            if(stats != null && stats.Length >= 32)
            {
                save.StatA = ParseInt(stats.Substring(4, 8));
                save.StatB = ParseInt(stats.Substring(12, 8));
                save.StatC = ParseInt(stats.Substring(20, 8));
            }
            else
            {
                save.Warnings.Add("Main stats block is missing or unreadable; stats read as 0.");
            }

            //Mirror consistency check (sections that hold stat A)
            if(mirrorBank != null)
            {
                string mirror = save.DecodeValue(mirrorBank, "U5A1M4J7O2O9C1Q2", "B9W2O6C1P0N5S2O7", save.KeyD);
                if(mirror != null && mirror.Length >= 24)
                {
                    int mirrored = ParseInt(mirror.Substring(4, 8));
                    if(mirrored != save.StatA)
                        save.Warnings.Add($"Mirror bank disagrees with the main stat ({mirrored} vs {save.StatA}); the map may reject this save until both are fixed together.");
                }
            }
            else
            {
                save.Warnings.Add("Mirror bank (" + MirrorBankName + ") not found; saving will create it.");
            }

            //Per-difficulty records
            Bank.Section ranks = mainBank.Sections.FirstOrDefault(s => s.Name == RANKS_SECTION);
            for(int i = 0; i < DifficultyCount; i++)
            {
                save.DifficultyRecords[i] = -1;
                Bank.Key key = ranks?.Keys.FirstOrDefault(k => k.Name == (i + 1).ToString());
                if(key == null)
                    continue;
                string decoded = save.DecodeRaw(key.Value, save.KeyD);
                if(decoded != null && decoded.Length >= 17)
                    save.DifficultyRecords[i] = ParseInt(decoded.Substring(15, 2));
            }

            //Saved runs
            for(int mode = 0; mode < ModeSections.Length; mode++)
            {
                Bank.Section section = mainBank.Sections.FirstOrDefault(s => s.Name == ModeSections[mode]);
                Bank.Key key = section?.Keys.FirstOrDefault(k => k.Name == ModeSections[mode]);
                if(key != null)
                    save.SavedRuns[mode] = save.DecodeRaw(key.Value, save.KeyC);
            }

            //Collection: equipped item per slot (id at decoded chars 11-12)
            for(int slot = 0; slot < EquipSections.Length; slot++)
            {
                string decoded = save.DecodeValue(mainBank, EquipSections[slot], EquipSections[slot], save.KeyD);
                save.EquippedItems[slot] =
                    (decoded != null && decoded.Length >= 12 && int.TryParse(decoded.Substring(10, 2), out int id))
                        ? id : -1;
            }

            //Collection: gems + ownership parity digits (>= 5 means owned)
            string collection = save.DecodeValue(mainBank, COLLECTION_SECTION, COLLECTION_SECTION, save.KeyD);
            if(collection != null && collection.Length >= 10 + CollectionSlots
               && int.TryParse(collection.Substring(4, 6), out int gemsRaw))
            {
                save.CollectionFound = true;
                save.Gems = gemsRaw - 100000;
                for(int i = 0; i < CollectionSlots; i++)
                    save.OwnedItems[i] = collection[10 + i] >= '5';
            }

            //Combat-gem equips: plain ints, one section per slot
            for(int slot = 0; slot < GemSlots.Length; slot++)
            {
                Bank.Section section = mainBank.Sections.FirstOrDefault(s => s.Name == GemSlots[slot].section);
                Bank.Key key = section?.Keys.FirstOrDefault(k => k.Name == GemSlots[slot].key);
                save.GemSlotUnlocked[slot] = key != null;
                save.GemEquips[slot] = (key != null && int.TryParse(key.Value, out int id)) ? id : 0;
            }

            return save;
        }

        /// <summary>Writes the equipped gem id into an already-unlocked slot as a plain int.</summary>
        public void ApplyGemEquips()
        {
            for(int slot = 0; slot < GemSlots.Length; slot++)
            {
                if(!GemSlotUnlocked[slot])
                    continue;   //never fabricate a locked slot
                Bank.Section section = MainBank.Sections.First(s => s.Name == GemSlots[slot].section);
                Bank.Key key = section.Keys.First(k => k.Name == GemSlots[slot].key);
                key.Type = "int";
                key.Value = Math.Max(0, GemEquips[slot]).ToString();
            }
        }

        /// <summary>
        /// Rewrites the collection state (equips, ownership, gems) into the
        /// main bank, exactly as the map's own save routine composes it:
        /// fresh salts, keyD echo prefix, parity-encoded ownership digits.
        /// </summary>
        public void ApplyCollection()
        {
            for(int slot = 0; slot < EquipSections.Length; slot++)
            {
                int id = Math.Max(0, EquippedItems[slot]);
                string payload = KeyD + Salt6() + id.ToString("00");
                SetValue(MainBank, EquipSections[slot], EquipSections[slot], Encode(payload, KeyD));
            }

            int gems = Math.Min(Math.Max(Gems, 0), 500_000);   //the map clamps at 500k
            StringBuilder collection = new StringBuilder(KeyD).Append((100000 + gems).ToString());
            for(int i = 0; i < CollectionSlots; i++)
                collection.Append((char) ('0' + (OwnedItems[i] ? RANDOM.Next(5, 10) : RANDOM.Next(0, 5))));
            SetValue(MainBank, COLLECTION_SECTION, COLLECTION_SECTION, Encode(collection.ToString(), KeyD));
        }

        /// <summary>
        /// Writes stats A/B/C back into the main bank AND rewrites all four
        /// mirror sections consistently (with fresh salts, like the map does).
        /// Only the stats and mirrors are touched; every other value is left
        /// exactly as it was.
        /// </summary>
        public void ApplyToBanks()
        {
            if(StatA < 0 || StatA > MaxStat)
                throw new ArgumentOutOfRangeException(nameof(StatA), "Account stat must be between 0 and " + MaxStat);
            if(StatB < 0 || StatB > MaxStat || StatC < 0 || StatC > MaxStat)
                throw new ArgumentOutOfRangeException(nameof(StatB), "Stats must be between 0 and " + MaxStat);

            string blob = Salt4() + Pad8(StatA) + Pad8(StatB) + Pad8(StatC) + Salt4();
            SetValue(MainBank, STATS_SECTION, STATS_SECTION, Encode(blob, KeyD));

            if(MirrorBank != null)
            {
                string a8 = Pad8(StatA);
                string b8 = Pad8(StatB);
                const string zero8 = "00000000";
                string r1, r2;

                r1 = Salt4(); r2 = Salt4();
                SetValue(MirrorBank, "O4V9W3O7N6A1S0", "O4V9W3O7N6A1S0", Encode(r1 + a8 + zero8 + b8 + r2, KeyD));
                r1 = Salt4(); r2 = Salt4();
                SetValue(MirrorBank, "B9W2O6C1P0N5S2O7", "B9W2O6C1P0N5S2O7", Encode(r1 + zero8 + a8 + b8 + r2, KeyD));
                r1 = Salt4(); r2 = Salt4();
                SetValue(MirrorBank, "U5A1M4J7O2O9C1Q2", "B9W2O6C1P0N5S2O7", Encode(r1 + a8 + r1 + a8 + r2, KeyD));
                r1 = Salt4(); r2 = Salt4();
                SetValue(MirrorBank, "I4N82O9N6B3L2O5X2H5O3", "I4N82O9N6B3L2O5X2H5O3", Encode(a8 + r1 + r2 + zero8 + r2, KeyD));
            }
        }

        /// <summary>Sets one difficulty's 2-digit record (0-99) in the main bank.</summary>
        public void SetDifficultyRecord(int difficultyIndex, int value)
        {
            if(value < 0 || value > 99)
                throw new ArgumentOutOfRangeException(nameof(value), "Difficulty records are two digits (0-99)");
            DifficultyRecords[difficultyIndex] = value;
            string blob = Salt5() + Salt5() + Salt5() + value.ToString("00") + Salt5();
            SetValue(MainBank, RANKS_SECTION, (difficultyIndex + 1).ToString(), Encode(blob, KeyD));
        }

        /// <summary>
        /// A short human description of a saved run so the user can tell which
        /// is which. The payload is a fixed-field digit record; we surface the
        /// fields we have identified and note the rest as raw.
        /// </summary>
        public string DescribeSavedRun(int modeIndex)
        {
            string payload = SavedRuns[modeIndex];
            if(string.IsNullOrEmpty(payload))
                return "empty";
            //Field at 1-based 23-24 is the difficulty index the map shows for
            //the run; 1-2 mirrors the mode. Everything else is run state.
            string difficulty = "?";
            if(payload.Length >= 24 && int.TryParse(payload.Substring(22, 2), out int diff))
            {
                difficulty = (diff >= 1 && diff <= DifficultyCount)
                    ? DifficultyNames[diff - 1] : ("code " + diff);
            }
            return $"in-progress run, difficulty {difficulty}";
        }

        /// <summary>Deletes a saved-run slot (like the map does after the run is continued).</summary>
        public void ClearSavedRun(int modeIndex)
        {
            Bank.Section section = MainBank.Sections.FirstOrDefault(s => s.Name == ModeSections[modeIndex]);
            if(section != null)
                MainBank.Sections.Remove(section);
            SavedRuns[modeIndex] = null;
        }

        /// <summary>Restores a saved-run slot from a previously decoded payload string.</summary>
        public void RestoreSavedRun(int modeIndex, string decodedPayload)
        {
            if(string.IsNullOrEmpty(decodedPayload) || !decodedPayload.All(char.IsDigit))
                throw new ArgumentException("A saved run payload is a plain digit string");
            SetValue(MainBank, ModeSections[modeIndex], ModeSections[modeIndex], Encode(decodedPayload, KeyC));
            SavedRuns[modeIndex] = decodedPayload;
        }

        #region encoding helpers
        private string DecodeValue(Bank bank, string sectionName, string keyName, string key)
        {
            Bank.Section section = bank.Sections.FirstOrDefault(s => s.Name == sectionName);
            Bank.Key bankKey = section?.Keys.FirstOrDefault(k => k.Name == keyName);
            return bankKey == null ? null : DecodeRaw(bankKey.Value, key);
        }

        private string DecodeRaw(string encoded, string key)
        {
            if(string.IsNullOrEmpty(encoded) || !Starcode.Validate(encoded, HASH_LENGTH))
                return null;
            try
            {
                return Starcode.Decrypt(Starcode.StripHash(encoded, HASH_LENGTH), key);
            }
            catch(ArgumentException)
            {
                return null;
            }
        }

        private static string Encode(string plain, string key)
        {
            return Starcode.AddHash(Starcode.Encrypt(plain, key), HASH_LENGTH);
        }

        private static void SetValue(Bank bank, string sectionName, string keyName, string value)
        {
            Bank.Section section = bank.Sections.FirstOrDefault(s => s.Name == sectionName);
            if(section == null)
            {
                section = new Bank.Section { Name = sectionName };
                bank.Sections.Add(section);
            }
            Bank.Key key = section.Keys.FirstOrDefault(k => k.Name == keyName);
            if(key == null)
            {
                key = new Bank.Key { Name = keyName, Section = section };
                section.Keys.Add(key);
            }
            key.Type = "string";
            key.Value = value;
        }

        private static string Pad8(int value)
        {
            if(value < 0 || value > 99_999_999)
                throw new ArgumentOutOfRangeException(nameof(value), "Stats are stored as 8 digits (0-99999999)");
            return value.ToString("00000000");
        }

        private static int ParseInt(string s)
        {
            return int.TryParse(s, out int value) ? value : 0;
        }

        private static string Salt4() => RANDOM.Next(1000, 10000).ToString();
        private static string Salt5() => RANDOM.Next(10000, 100000).ToString();
        private static string Salt6() => RANDOM.Next(100000, 1000000).ToString();
        #endregion
    }
}
