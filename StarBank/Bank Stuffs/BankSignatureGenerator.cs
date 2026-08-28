using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace StarBank.Bank_Stuffs
{
    /// <summary>
    /// Computes the signature SC2 validates on bank load: the SHA-1 (as
    /// uppercase hex) of the UTF-8 bytes of
    ///   authorHandle + playerHandle + bankName
    ///   + for each section in ordinal order of name:
    ///       sectionName + for each key in ordinal order of name:
    ///         keyName + "Value" + valueType + value
    /// with ONE exception: for keys of type "text" the VALUE is omitted
    /// (keyName + "Value" + "text" only). Verified against game-written
    /// signatures across six real banks, with and without text keys;
    /// getting the text rule wrong makes maps wipe the bank as tampered.
    /// </summary>
    public class BankSignatureGenerator
    {
        public void UpdateSignature(Bank bank)
        {
            bank.Signature = ComputeSignature(bank);
        }

        public string ComputeSignature(Bank bank)
        {
            StringBuilder material = new StringBuilder()
                .Append(bank.BankInfo.AuthorNumber)
                .Append(bank.BankInfo.PlayerNumber)
                .Append(bank.BankInfo.Name);

            foreach(Bank.Section section in bank.Sections.OrderBy(s => s.Name, StringComparer.Ordinal))
            {
                material.Append(section.Name);
                foreach(Bank.Key key in section.Keys.OrderBy(k => k.Name, StringComparer.Ordinal))
                {
                    material.Append(key.Name).Append("Value").Append(key.Type);
                    if(key.Type != "text")
                        material.Append(key.Value);
                }
            }

            using(SHA1 sha1 = SHA1.Create())
            {
                byte[] digest = sha1.ComputeHash(Encoding.UTF8.GetBytes(material.ToString()));
                return Convert.ToHexString(digest);
            }
        }
    }
}
