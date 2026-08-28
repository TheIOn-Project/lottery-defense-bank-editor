using System;
using System.Text;

namespace StarBank.Bank_Stuffs
{
    /// <summary>
    /// C# port of STARCODE v1.4 by s3rius (SC2Mapster), the community library
    /// SC2 maps use to obfuscate bank values.  Values are encrypted with a
    /// Vigenere shift over a 90-character alphabet and prefixed with a short
    /// checksum ("hash") so the map can detect hand-edited values.
    ///
    /// Ported line-for-line from the galaxy script extracted from the
    /// Lottery Defense map, and verified against values the map itself wrote.
    /// </summary>
    public static class Starcode
    {
        //Exactly the alphabet string from STARCODE v1.4 (note: excludes " < \ and &)
        public const string Alphabet = "0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ!$%/()=?,.-;:_^#+* @{[]}|~`";

        private static int Ord(char c)
        {
            int index = Alphabet.IndexOf(c);
            if(index < 0)
                throw new ArgumentException("Character '" + c + "' is not in the Starcode alphabet");
            return index;
        }

        private static char Chr(int i)
        {
            return Alphabet[i];
        }

        /// <summary>Vigenere-style forward shift of each character by the key character's alphabet index.</summary>
        public static string Encrypt(string s, string key)
        {
            StringBuilder result = new StringBuilder(s.Length);
            for(int i = 0; i < s.Length; i++)
            {
                int shifted = (Ord(s[i]) + Ord(key[i % key.Length])) % Alphabet.Length;
                result.Append(Chr(shifted));
            }
            return result.ToString();
        }

        public static string Decrypt(string s, string key)
        {
            StringBuilder result = new StringBuilder(s.Length);
            for(int i = 0; i < s.Length; i++)
            {
                int shifted = Ord(s[i]) - Ord(key[i % key.Length]);
                if(shifted < 0)
                    shifted += Alphabet.Length;
                result.Append(Chr(shifted % Alphabet.Length));
            }
            return result.ToString();
        }

        /// <summary>
        /// The Starcode checksum: sum of (alphabet index * 1-based position) over
        /// the string, mod Alphabet.Length^length, written in base-Alphabet.Length
        /// and left-padded with '0' to the requested length.
        /// </summary>
        public static string Hash(string toHash, int length)
        {
            long sum = 0;
            for(int i = 0; i < toHash.Length; i++)
            {
                sum += (long) Ord(toHash[i]) * (i + 1);
            }

            long modulus = 1;
            for(int i = 0; i < length; i++)
                modulus *= Alphabet.Length;
            sum %= modulus;

            //Base10 -> baseN, then pad with '0' (the alphabet's zero character)
            StringBuilder hash = new StringBuilder();
            while(sum != 0)
            {
                hash.Insert(0, Chr((int) (sum % Alphabet.Length)));
                sum /= Alphabet.Length;
            }
            while(hash.Length < length)
                hash.Insert(0, '0');
            return hash.ToString();
        }

        /// <summary>Prepends the checksum, exactly like StarcodeHashString(s, level).</summary>
        public static string AddHash(string s, int length)
        {
            return Hash(s, length) + s;
        }

        public static string StripHash(string s, int length)
        {
            return (s.Length <= length ? "" : s.Substring(length));
        }

        /// <summary>True when the first characters are the correct checksum of the rest.</summary>
        public static bool Validate(string s, int length)
        {
            if(s.Length < length)
                return false;
            foreach(char c in s)
            {
                if(Alphabet.IndexOf(c) < 0)
                    return false;
            }
            return Hash(StripHash(s, length), length) == s.Substring(0, length);
        }
    }
}
