using System;
using System.Linq;
using StarBank.Bank_Stuffs;

namespace StarBank.LotteryDefence
{
    /// <summary>
    /// The current map's per-difficulty best scores, stored in the
    /// "11lIIIIIllIl" bank (section "llIllIlIIl"), one key per difficulty
    /// ("1".."14", plus "15".."17" extra slots). Each value is Starcode
    /// encrypted with the KEY NAME ITSELF as the cipher key and a 4-char
    /// checksum. Verified against a real save: every decoded value matched
    /// the scores the game displayed.
    /// </summary>
    public class ScoreBank
    {
        public const string BankName = "11lIIIIIllIl";
        private const string SECTION = "llIllIlIIl";
        private const int HASH_LENGTH = 4;
        public const int SlotCount = 17;   //14 difficulties + 3 extra slots

        public Bank Bank { get; private set; }

        /// <summary>Best score per slot (index 0 = key "1" = Practice). -1 = key absent.</summary>
        public int[] Scores { get; } = new int[SlotCount];

        public static ScoreBank FromBank(Bank bank)
        {
            ScoreBank result = new ScoreBank { Bank = bank };
            Bank.Section section = bank?.Sections.FirstOrDefault(s => s.Name == SECTION);
            for(int i = 0; i < SlotCount; i++)
            {
                result.Scores[i] = -1;
                string keyName = (i + 1).ToString();
                Bank.Key key = section?.Keys.FirstOrDefault(k => k.Name == keyName);
                if(key == null || !Starcode.Validate(key.Value, HASH_LENGTH))
                    continue;
                try
                {
                    string decoded = Starcode.Decrypt(Starcode.StripHash(key.Value, HASH_LENGTH), keyName);
                    if(int.TryParse(decoded, out int score) && score >= 0)
                        result.Scores[i] = score;
                }
                catch(ArgumentException)
                {
                }
            }
            return result;
        }

        /// <summary>Sets one slot's score in the underlying bank (0-based slot index).</summary>
        public void SetScore(int slotIndex, int score)
        {
            if(score < 0 || score > 9_999_999)
                throw new ArgumentOutOfRangeException(nameof(score), "Scores are 0 to 9,999,999");
            string keyName = (slotIndex + 1).ToString();
            Bank.Section section = Bank.Sections.FirstOrDefault(s => s.Name == SECTION);
            if(section == null)
            {
                section = new Bank.Section { Name = SECTION };
                Bank.Sections.Add(section);
            }
            Bank.Key key = section.Keys.FirstOrDefault(k => k.Name == keyName);
            if(key == null)
            {
                key = new Bank.Key { Name = keyName, Section = section };
                section.Keys.Add(key);
            }
            key.Type = "string";
            key.Value = Encode(score, keyName);
            Scores[slotIndex] = score;
        }

        public static string Encode(int score, string keyName)
        {
            return Starcode.AddHash(Starcode.Encrypt(score.ToString(), keyName), HASH_LENGTH);
        }

        /// <summary>
        /// What the profile shows as Total Score. The map sums slots 1-15
        /// (the 14 difficulties plus the first extra slot).
        /// </summary>
        public int TotalScore()
        {
            return Scores.Take(15).Where(s => s > 0).Sum();
        }
    }
}
