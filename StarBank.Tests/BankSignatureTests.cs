using System.Linq;
using StarBank.Bank_Stuffs;

namespace StarBank.Tests;

/// <summary>
/// The signature is what SC2 validates on bank load. Getting it wrong makes the
/// map wipe the save as tampered, so these guard the algorithm with synthetic
/// banks (no real save data required). The load-bearing rule is that text-key
/// VALUES are excluded from the signature.
/// </summary>
[TestClass]
public class BankSignatureTests
{
    private static Bank MakeBank()
    {
        Bank bank = new Bank
        {
            Version = "1",
            BankInfo = new BankInfo
            {
                Name = "demo",
                PlayerNumber = "1-S2-1-1234567",
                AuthorNumber = "1-S2-1-7654321",
            },
        };
        Bank.Section section = new Bank.Section { Name = "1" };
        section.Keys.Add(new Bank.Key { Name = "score", Type = "int", Value = "42", Section = section });
        section.Keys.Add(new Bank.Key { Name = "playername", Type = "text", Value = "Somebody", Section = section });
        bank.Sections.Add(section);
        return bank;
    }

    [TestMethod]
    public void Signature_IsAnUppercaseSha1Hex()
    {
        string sig = new BankSignatureGenerator().ComputeSignature(MakeBank());
        Assert.AreEqual(40, sig.Length);
        Assert.IsTrue(sig.All(c => "0123456789ABCDEF".Contains(c)), sig);
    }

    [TestMethod]
    public void Signature_IsDeterministic()
    {
        BankSignatureGenerator gen = new BankSignatureGenerator();
        Assert.AreEqual(gen.ComputeSignature(MakeBank()), gen.ComputeSignature(MakeBank()));
    }

    [TestMethod]
    public void TextKeyValue_IsExcludedFromTheSignature()
    {
        BankSignatureGenerator gen = new BankSignatureGenerator();
        Bank a = MakeBank();
        Bank b = MakeBank();
        b.Sections[0].Keys.First(k => k.Name == "playername").Value = "SomethingElseEntirely";
        Assert.AreEqual(gen.ComputeSignature(a), gen.ComputeSignature(b),
            "text-key values must not change the signature");
    }

    [TestMethod]
    public void NonTextKeyValue_ChangesTheSignature()
    {
        BankSignatureGenerator gen = new BankSignatureGenerator();
        Bank a = MakeBank();
        Bank b = MakeBank();
        b.Sections[0].Keys.First(k => k.Name == "score").Value = "43";
        Assert.AreNotEqual(gen.ComputeSignature(a), gen.ComputeSignature(b));
    }
}
