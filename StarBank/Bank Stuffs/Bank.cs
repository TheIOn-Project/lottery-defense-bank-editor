using System.Collections.Generic;

namespace StarBank.Bank_Stuffs
{
    /// <summary>
    /// In-memory model of an SC2 bank file: an ordered list of sections, each
    /// holding ordered keys, where every key stores one typed value. Order is
    /// preserved exactly as read so writes can be byte-faithful.
    /// </summary>
    public class Bank
    {
        public BankInfo BankInfo;
        public readonly IList<Section> Sections = new List<Section>();

        /// <summary>The signature the file carried (or the one computed on write).</summary>
        public string Signature;
        public string Version;

        public class Section
        {
            public string Name;
            public readonly IList<Key> Keys = new List<Key>();

            public override string ToString() => Name;
        }

        public class Key
        {
            public string Name;

            /// <summary>The SC2 value kind: int, string, text, fixed, flag, point, unit.</summary>
            public string Type;
            public string Value;
            public Section Section;

            public override string ToString() => Name;
        }
    }
}
