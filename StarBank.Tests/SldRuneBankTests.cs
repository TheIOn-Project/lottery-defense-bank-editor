using StarBank.Bank_Stuffs;
using StarBank.LotteryDefence;

namespace StarBank.Tests;

[TestClass]
public class SldRuneBankTests
{
    [TestMethod]
    public void Encode_RoundTripsForEveryRuneCipherKey()
    {
        foreach(var (key, name, cipher) in SldRuneBank.Runes)
        {
            foreach(int value in new[] { 0, 1, 42, 999, 12345 })
            {
                string encoded = SldRuneBank.Encode(value, cipher);
                Assert.IsTrue(Starcode.Validate(encoded, 4), $"{name} checksum invalid");
                string decoded = Starcode.Decrypt(Starcode.StripHash(encoded, 4), cipher);
                Assert.AreEqual(value.ToString(), decoded, $"{name} did not round-trip");
            }
        }
    }

    [TestMethod]
    public void FromBank_ReadsRunesWrittenInTheMapsFormat()
    {
        Bank bank = new Bank { Version = "1" };
        Bank.Section section = new Bank.Section { Name = "rune" };
        bank.Sections.Add(section);
        foreach(var (key, name, cipher) in SldRuneBank.Runes)
            section.Keys.Add(new Bank.Key { Name = key, Type = "string", Value = SldRuneBank.Encode(7, cipher), Section = section });

        SldRuneBank runes = SldRuneBank.FromBank(bank);

        Assert.IsTrue(runes.HasRunes);
        Assert.AreEqual(SldRuneBank.Runes.Length, runes.Values.Count);
        Assert.AreEqual(7, runes.Values["Attack Damage"]);
    }

    [TestMethod]
    public void FromBank_EmptyBank_ReportsNoRunes()
    {
        Assert.IsFalse(SldRuneBank.FromBank(null).HasRunes);
        Assert.IsFalse(SldRuneBank.FromBank(new Bank()).HasRunes);
    }
}
