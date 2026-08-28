using StarBank.Bank_Stuffs;
using StarBank.LotteryDefence;

namespace StarBank.Tests;

/// <summary>
/// STARCODE is the cipher SC2 maps use to obfuscate bank values. Every vector
/// here is self-contained (round-trips through the code), so nothing depends on
/// a real save file.
/// </summary>
[TestClass]
public class StarcodeTests
{
    [TestMethod]
    public void EncryptAndDecrypt_RoundTripAcrossTheAlphabet()
    {
        foreach(string value in new[] { "0", "1", "251", "999999", "12345678" })
        {
            foreach(string key in new[] { "1234", "a1a2", "0000", "9zZ`" })
            {
                string encrypted = Starcode.Encrypt(value, key);
                Assert.AreEqual(value, Starcode.Decrypt(encrypted, key), $"value={value} key={key}");
            }
        }
    }

    [TestMethod]
    public void Alphabet_IsTheExact89CharacterStarcodeAlphabet()
    {
        Assert.AreEqual(89, Starcode.Alphabet.Length);
        Assert.IsTrue(Starcode.Alphabet.StartsWith("0123456789"));
    }

    [TestMethod]
    public void Hash_IsDeterministicAndPaddedToLength()
    {
        Assert.AreEqual(Starcode.Hash("251", 4), Starcode.Hash("251", 4));
        Assert.AreEqual(4, Starcode.Hash("251", 4).Length);
        Assert.AreEqual(6, Starcode.Hash("hello", 6).Length);
    }

    [TestMethod]
    public void Validate_AcceptsAWellFormedValue_AndRejectsTampering()
    {
        string good = Starcode.AddHash(Starcode.Encrypt("251", "1234"), 4);
        Assert.IsTrue(Starcode.Validate(good, 4));

        //Flip the last character without fixing the checksum: must be caught
        char[] tampered = good.ToCharArray();
        tampered[tampered.Length - 1] = tampered[tampered.Length - 1] == '0' ? '1' : '0';
        Assert.IsFalse(Starcode.Validate(new string(tampered), 4));

        Assert.IsFalse(Starcode.Validate("", 4));
        Assert.IsFalse(Starcode.Validate("ab", 4));   //shorter than the checksum
    }
}

/// <summary>
/// Key derivation for the two Lottery Defense save formats. The keys are taken
/// from fixed character windows of the player handle; these assert the windows
/// against a synthetic handle (1-S2-1-1234567).
/// </summary>
[TestClass]
public class KeyDerivationTests
{
    private const string Handle = "1-S2-1-1234567";

    [TestMethod]
    public void SldXpKey_IsTheFirstFourAccountDigits()
    {
        Assert.AreEqual("1234", SldBank.DeriveXpKey(Handle));
    }

    [TestMethod]
    public void EncodeXp_RoundTripsThroughDecode()
    {
        string key = SldBank.DeriveXpKey(Handle);
        foreach(int xp in new[] { 0, 1, 251, 5000, 999999 })
        {
            string encoded = SldBank.EncodeXp(xp, key);
            Assert.IsTrue(SldBank.TryDecodeXp(encoded, key, out int decoded), "xp=" + xp);
            Assert.AreEqual(xp, decoded);
        }
    }

    [TestMethod]
    public void TryDecodeXp_RejectsTamperedValues()
    {
        Assert.IsFalse(SldBank.TryDecodeXp("garbage!!", "1234", out _));
    }

    [TestMethod]
    public void CurrentMapKeys_MatchTheMapsWindows()
    {
        CurrentMapSave.DeriveKeys(Handle, out string a, out string b, out string c, out string d);
        Assert.AreEqual("-123", a);   //chars 7..10 (1-based)
        Assert.AreEqual("2345", b);   //chars 9..12
        Assert.AreEqual("1234", c);   //chars 8..11
        Assert.AreEqual("2074", d);   //int(a) + 2197
    }
}
