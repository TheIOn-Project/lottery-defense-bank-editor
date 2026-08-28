using System;

namespace StarBank.Bank_Stuffs
{
    /// <summary>
    /// Metadata about a bank file on disk: where it lives and which player and
    /// map author it belongs to. The handles feed the signature, so they must
    /// match the file's folder structure.
    /// </summary>
    public class BankInfo
    {
        public string BankPath;

        /// <summary>Bank name as SC2 knows it: the file name without extension.</summary>
        public string Name;
        public DateTime DateModified;
        public string PlayerNumber;
        public string AuthorNumber;

        public override string ToString() => Name;
    }
}
