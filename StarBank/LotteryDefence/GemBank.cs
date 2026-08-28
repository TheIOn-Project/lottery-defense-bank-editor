using System.Collections.Generic;
using System.Linq;
using System.Text;
using StarBank.Bank_Stuffs;

namespace StarBank.LotteryDefence
{
    /// <summary>
    /// Combat-gem OWNERSHIP, stored in the "11lIIIllIIllI" bank as a 128-position
    /// code (position = gem id). In the game's encrypted form an owned gem is a
    /// random digit 1-9 and an unowned one a random A-F or '0', letter-obfuscated
    /// then Starcode-encrypted with the fixed key "1378".
    ///
    /// READ decodes that encrypted form directly (its stored hash uses a scheme we
    /// could not reproduce, so we do not gate on Starcode.Validate; the decode is
    /// verified against a real save: owns 7, 8, 15, 37).
    ///
    /// WRITE deliberately does NOT try to reproduce the encrypted checksum. The map
    /// script (gf_572E45A5) accepts a *plain* 128-char 0/1 string through its own
    /// legacy-import fallback: when Starcode validation fails it tests
    /// `x == gf_F0A5FB9B(gf_9103AE33(x))`, which is true for any pure 0/1 string
    /// (the benign "8D591FD8" path, no tamper flag). The SC2 signature remains the
    /// master gate and we re-sign correctly, so the game reads the ownership as-is
    /// and re-encrypts it to the obfuscated form on its own next save.
    /// </summary>
    public class GemBank
    {
        public const string BankName = "11lIIIllIIllI";
        private const string SECTION = "lIllI11IIlIl";
        private const string KEY = "lIIlIllI11lI";
        private const string OwnershipCipherKey = "1378";
        public const int GemIdMax = 128;
        //The map's ownership string length (gv_169C1AE8); the game iterates 1..this.
        private const int OwnershipLength = 128;

        public Bank Bank { get; private set; }
        public bool Found { get; private set; }

        //Mutable owned set (1-based ids). Edits go here, then ApplyToBank().
        private readonly HashSet<int> _owned = new HashSet<int>();

        /// <summary>Owned gem ids (1-based), sorted.</summary>
        public IReadOnlyList<int> OwnedIds => _owned.OrderBy(i => i).ToArray();

        public bool IsOwned(int gemId) => _owned.Contains(gemId);
        public void SetOwned(int gemId, bool owned)
        {
            if(gemId < 1 || gemId > GemIdMax)
                return;
            if(owned) _owned.Add(gemId);
            else _owned.Remove(gemId);
        }

        public static GemBank FromBank(Bank bank)
        {
            GemBank result = new GemBank { Bank = bank };
            Bank.Key key = bank?.Sections.FirstOrDefault(s => s.Name == SECTION)
                               ?.Keys.FirstOrDefault(k => k.Name == KEY);
            if(key == null || key.Value == null)
                return result;

            string decoded;
            //Legacy-import / freshly-written form: a pure 0/1 string (what our writer
            //and the game's own fallback use). Read its positions directly.
            if(key.Value.Length >= 1 && key.Value.All(c => c == '0' || c == '1'))
            {
                decoded = key.Value;
            }
            else
            {
                if(key.Value.Length <= 4)
                    return result;
                try
                {
                    decoded = Starcode.Decrypt(key.Value.Substring(4), OwnershipCipherKey);
                }
                catch(System.ArgumentException)
                {
                    return result;
                }

                foreach(char c in decoded)
                {
                    bool inCharset = (c >= '0' && c <= '9') || (c >= 'A' && c <= 'F');
                    if(!inCharset)
                        return result;   //not a clean decode; leave ownership unavailable
                }
            }

            for(int i = 0; i < decoded.Length && i < GemIdMax; i++)
            {
                //Owned positions were emitted as a random digit 1-9
                if(decoded[i] >= '1' && decoded[i] <= '9')
                    result._owned.Add(i + 1);
            }
            result.Found = true;
            return result;
        }

        /// <summary>
        /// Writes the current owned set back as a plain 128-char 0/1 string using the
        /// game's legacy-import format (see class remarks). The bank must still be
        /// re-signed by the writer; on the game's next save it re-encrypts on its own.
        /// </summary>
        public void ApplyToBank()
        {
            if(Bank == null)
                return;

            Bank.Section section = Bank.Sections.FirstOrDefault(s => s.Name == SECTION);
            if(section == null)
            {
                section = new Bank.Section { Name = SECTION };
                Bank.Sections.Add(section);
            }
            Bank.Key key = section.Keys.FirstOrDefault(k => k.Name == KEY);
            if(key == null)
            {
                key = new Bank.Key { Name = KEY, Section = section };
                section.Keys.Add(key);
            }

            StringBuilder sb = new StringBuilder(OwnershipLength);
            for(int pos = 1; pos <= OwnershipLength; pos++)
                sb.Append(_owned.Contains(pos) ? '1' : '0');

            key.Type = "string";
            key.Value = sb.ToString();
        }
    }
}
