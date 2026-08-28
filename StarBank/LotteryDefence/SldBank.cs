using System;
using System.IO;
using System.Linq;
using StarBank.Bank_Stuffs;

namespace StarBank.LotteryDefence
{
    /// <summary>
    /// Typed view over the "sld" bank used by Lottery Defense (the 2014 map;
    /// the current map imports it as legacy data).  Field meanings were taken
    /// from the map's own trigger code:
    ///   xp = account experience (Starcode-encrypted, checksum length 4,
    ///        key = characters 8-11 of the player handle)
    ///   tp = times played, cl = games cleared (achievements at 30/100),
    ///   tr = rounds survived (achievements at 500/1000/3000/5000),
    ///   ts = saved player score
    /// </summary>
    public class SldBank
    {
        public const string BankName = "sld";
        private const string STATS_SECTION = "1";
        private const int HASH_LENGTH = 4;

        public Bank Bank { get; private set; }
        public string XpKey { get; private set; }

        public int AccountXp { get; set; }
        public int TimesPlayed { get; set; }
        public int GamesCleared { get; set; }
        public int RoundsSurvived { get; set; }
        public int SavedScore { get; set; }

        /// <summary>True when the file's xp value failed checksum/decryption and was treated as 0.</summary>
        public bool XpWasUnreadable { get; private set; }

        /// <summary>
        /// Finds the most recently written sld.SC2Bank under the SC2 accounts folder.
        /// </summary>
        public static string FindMostRecentSavePath()
        {
            DirectoryInfo banksFolder = new DirectoryInfo(BankInfoLoader.BanksFolder);
            if(!banksFolder.Exists)
                return null;
            return banksFolder.EnumerateFiles(BankName + ".SC2Bank", SearchOption.AllDirectories)
                .Where(f => BankPathParser.IsValidBankPath(f.FullName))
                .OrderByDescending(f => f.LastWriteTime)
                .Select(f => f.FullName)
                .FirstOrDefault();
        }

        public static bool IsLotteryDefenceBank(Bank bank)
        {
            return bank != null && bank.BankInfo != null
                && string.Equals(bank.BankInfo.Name, BankName, StringComparison.OrdinalIgnoreCase);
        }

        public static SldBank FromBank(Bank bank)
        {
            SldBank result = new SldBank
            {
                Bank = bank,
                XpKey = DeriveXpKey(bank.BankInfo.PlayerNumber),
            };

            result.TimesPlayed = GetInt(bank, "tp", 1);
            result.GamesCleared = GetInt(bank, "cl", 0);
            result.RoundsSurvived = GetInt(bank, "tr", 0);
            result.SavedScore = GetInt(bank, "ts", 0);

            Bank.Key xpKey = FindKey(bank, "xp");
            if(xpKey != null && TryDecodeXp(xpKey.Value, result.XpKey, out int xp))
            {
                result.AccountXp = xp;
            }
            else
            {
                result.AccountXp = 0;
                result.XpWasUnreadable = (xpKey != null && xpKey.Value != "0");
            }
            return result;
        }

        /// <summary>
        /// Writes the stats back into the underlying Bank object (in-memory;
        /// use BankWriter to save and re-sign the file).
        /// </summary>
        public void ApplyToBank()
        {
            SetKey("tp", "int", TimesPlayed.ToString());
            SetKey("cl", "int", GamesCleared.ToString());
            SetKey("tr", "int", RoundsSurvived.ToString());
            SetKey("ts", "int", SavedScore.ToString());
            SetKey("xp", "string", EncodeXp(AccountXp, XpKey));
        }

        /// <summary>
        /// The map derives the xp encryption key as StringSub(PlayerHandle, 8, 11),
        /// i.e. the first four digits of the numeric account id in a handle like
        /// "1-S2-1-1234567".
        /// </summary>
        public static string DeriveXpKey(string playerHandle)
        {
            if(playerHandle == null || playerHandle.Length < 11)
                throw new ArgumentException("Player handle '" + playerHandle + "' is too short to derive the Lottery Defense key");
            return playerHandle.Substring(7, 4);
        }

        public static bool TryDecodeXp(string encoded, string key, out int xp)
        {
            xp = 0;
            if(string.IsNullOrEmpty(encoded) || !Starcode.Validate(encoded, HASH_LENGTH))
                return false;
            string decrypted;
            try
            {
                decrypted = Starcode.Decrypt(Starcode.StripHash(encoded, HASH_LENGTH), key);
            }
            catch(ArgumentException)
            {
                return false;
            }
            return int.TryParse(decrypted, out xp) && xp >= 0;
        }

        public static string EncodeXp(int xp, string key)
        {
            return Starcode.AddHash(Starcode.Encrypt(xp.ToString(), key), HASH_LENGTH);
        }

        private static Bank.Key FindKey(Bank bank, string keyName)
        {
            Bank.Section section = bank.Sections.FirstOrDefault(s => s.Name == STATS_SECTION);
            return section?.Keys.FirstOrDefault(k => k.Name == keyName);
        }

        private static int GetInt(Bank bank, string keyName, int fallback)
        {
            Bank.Key key = FindKey(bank, keyName);
            return (key != null && int.TryParse(key.Value, out int value)) ? value : fallback;
        }

        private void SetKey(string keyName, string type, string value)
        {
            Bank.Section section = Bank.Sections.FirstOrDefault(s => s.Name == STATS_SECTION);
            if(section == null)
            {
                section = new Bank.Section { Name = STATS_SECTION };
                Bank.Sections.Add(section);
            }
            Bank.Key key = section.Keys.FirstOrDefault(k => k.Name == keyName);
            if(key == null)
            {
                key = new Bank.Key { Name = keyName, Section = section };
                section.Keys.Add(key);
            }
            key.Type = type;
            key.Value = value;
        }
    }
}
