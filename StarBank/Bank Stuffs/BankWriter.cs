using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace StarBank.Bank_Stuffs
{
    /// <summary>
    /// Serializes a Bank back to disk in the exact shape SC2 itself writes:
    /// UTF-8 without a byte-order mark, CRLF line endings, four-space
    /// indentation, self-closing tags without a space, and a trailing newline.
    /// The signature element is recomputed on every write so the game accepts
    /// the file.
    /// </summary>
    public class BankWriter
    {
        private static readonly XmlWriterSettings SETTINGS = new XmlWriterSettings
        {
            Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            Indent = true,
            IndentChars = "    ",
            NewLineChars = "\r\n",
        };

        private readonly BankSignatureGenerator _signer = new BankSignatureGenerator();

        public void WriteBank(Bank bank, string path)
        {
            File.WriteAllBytes(path, WriteBankToBytes(bank));
        }

        public byte[] WriteBankToBytes(Bank bank)
        {
            _signer.UpdateSignature(bank);

            XDocument document = new XDocument(
                new XDeclaration("1.0", "utf-8", null),
                new XElement("Bank",
                    new XAttribute("version", bank.Version),
                    bank.Sections.Select(section =>
                        new XElement("Section",
                            new XAttribute("name", section.Name),
                            section.Keys.Select(key =>
                                new XElement("Key",
                                    new XAttribute("name", key.Name),
                                    new XElement("Value", new XAttribute(key.Type, key.Value)))))),
                    new XElement("Signature", new XAttribute("value", bank.Signature))));

            string xml;
            using(MemoryStream buffer = new MemoryStream())
            {
                using(XmlWriter writer = XmlWriter.Create(buffer, SETTINGS))
                {
                    document.Save(writer);
                }
                xml = Encoding.UTF8.GetString(buffer.ToArray());
            }

            //XmlWriter emits "<x />"; the game writes "<x/>". Attribute values
            //cannot contain literal newlines (they get escaped), so trimming
            //the space at line ends cannot corrupt data.
            xml = xml.Replace(" />\r\n", "/>\r\n");
            if(xml.EndsWith(" />"))
                xml = xml.Substring(0, xml.Length - 3) + "/>";

            //The game ends its files with a newline
            return Encoding.UTF8.GetBytes(xml + "\r\n");
        }
    }
}
