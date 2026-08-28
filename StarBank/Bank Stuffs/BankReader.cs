using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace StarBank.Bank_Stuffs
{
    /// <summary>
    /// Parses .SC2Bank files. A bank is XML shaped like:
    ///   &lt;Bank version="1"&gt;
    ///     &lt;Section name="..."&gt;&lt;Key name="..."&gt;&lt;Value int="..."/&gt;&lt;/Key&gt;...&lt;/Section&gt;...
    ///     &lt;Signature value="..."/&gt;
    ///   &lt;/Bank&gt;
    /// The key's type is whichever attribute name the Value element carries.
    /// </summary>
    public class BankReader
    {
        public Bank LoadBankFromPath(BankInfo bankInfo)
        {
            XDocument document;
            try
            {
                document = XDocument.Load(bankInfo.BankPath);
            }
            catch(XmlException e)
            {
                throw new InvalidBankFileException("'" + bankInfo.BankPath + "' is not valid XML: " + e.Message, e);
            }

            Bank bank = CreateBank(document);
            if(bank == null)
                throw new InvalidBankFileException("'" + bankInfo.BankPath + "' has no <Bank> element; it does not appear to be a bank file.");
            bank.BankInfo = bankInfo;
            return bank;
        }

        /// <summary>Parses a bank from loaded XML; null when the root is not a Bank element.</summary>
        public Bank CreateBank(XDocument document)
        {
            XElement root = document.Root;
            if(root == null || root.Name != "Bank")
                return null;

            Bank bank = new Bank
            {
                Version = (string) root.Attribute("version"),
                //Keep whatever signature the file arrived with so callers can
                //compare it against a freshly computed one
                Signature = (string) root.Element("Signature")?.Attribute("value"),
            };

            foreach(XElement sectionElement in root.Elements("Section"))
            {
                Bank.Section section = new Bank.Section { Name = (string) sectionElement.Attribute("name") };
                bank.Sections.Add(section);

                foreach(XElement keyElement in sectionElement.Elements("Key"))
                {
                    Bank.Key key = new Bank.Key
                    {
                        Name = (string) keyElement.Attribute("name"),
                        Section = section,
                    };

                    //The single child Value element holds one attribute whose
                    //NAME is the type and whose value is the data
                    XAttribute valueAttribute = keyElement.Element("Value")?.Attributes().FirstOrDefault();
                    if(valueAttribute != null)
                    {
                        key.Type = valueAttribute.Name.LocalName;
                        key.Value = valueAttribute.Value;
                    }
                    section.Keys.Add(key);
                }
            }
            return bank;
        }
    }
}
