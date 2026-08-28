using System.Collections.Generic;
using System.Linq;
using StarBank.Bank_Stuffs;

namespace StarBank.LotteryDefence
{
    /// <summary>
    /// Read-only view over the 2014 map's rune bank ("sldrune", section "rune").
    /// Each rune stat is a plain integer, Starcode-encrypted with its own fixed
    /// cipher key. Editing runes safely also requires updating the "code" guard
    /// in the qp10al29zm38 section, so for now we only read and display them.
    /// </summary>
    public class SldRuneBank
    {
        public const string BankName = "sldrune";
        private const string RUNE_SECTION = "rune";
        private const int HASH_LENGTH = 4;

        //Rune stat key -> (display name, cipher key), in the map's read order
        public static readonly (string key, string name, string cipher)[] Runes =
        {
            ("lv", "Level", "a1a2"),
            ("ad", "Attack Damage", "a2a1"),
            ("as", "Attack Speed", "b1b2"),
            ("ap", "Ability Power", "b2b1"),
            ("bm", "Bonus Minerals", "c1c2"),
            ("bg", "Bonus Gas", "c2c1"),
            ("ba", "Bonus Attack", "d1d2"),
            ("bl", "Bonus Life", "d2d1"),
            ("cr", "Crit", "e1e2"),
        };

        /// <summary>Decoded rune values by display name; empty when no runes are saved.</summary>
        public IReadOnlyDictionary<string, int> Values { get; private set; }

        public bool HasRunes => Values.Count > 0;

        public static SldRuneBank FromBank(Bank runeBank)
        {
            Dictionary<string, int> values = new Dictionary<string, int>();
            Bank.Section section = runeBank?.Sections.FirstOrDefault(s => s.Name == RUNE_SECTION);
            if(section != null)
            {
                foreach(var (key, name, cipher) in Runes)
                {
                    Bank.Key bankKey = section.Keys.FirstOrDefault(k => k.Name == key);
                    if(bankKey == null || !Starcode.Validate(bankKey.Value, HASH_LENGTH))
                        continue;
                    string decoded;
                    try
                    {
                        decoded = Starcode.Decrypt(Starcode.StripHash(bankKey.Value, HASH_LENGTH), cipher);
                    }
                    catch(System.ArgumentException)
                    {
                        continue;
                    }
                    if(int.TryParse(decoded, out int value))
                        values[name] = value;
                }
            }
            return new SldRuneBank { Values = values };
        }

        /// <summary>Encodes a rune value exactly as the map would (for future write support).</summary>
        public static string Encode(int value, string cipher)
        {
            return Starcode.AddHash(Starcode.Encrypt(value.ToString(), cipher), HASH_LENGTH);
        }
    }
}
