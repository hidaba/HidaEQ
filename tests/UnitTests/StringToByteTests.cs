using EQControl;
using Xunit;

namespace HidaEQ.UnitTests;

/// <summary>
/// P11: `StringToByte` esistente vs `TryStringToByte` robusta. Nessun hardware, nessun protocollo, nessun preset reale.
/// </summary>
public class StringToByteTests
{
    [Fact]
    public void TryStringToByte_Valid_RoundTrip()
    {
        Assert.True(EQForm.TryStringToByte("0A1bFF", out byte[] b));
        Assert.Equal(new byte[] { 0x0A, 0x1B, 0xFF }, b);
    }

    [Fact]
    public void TryStringToByte_UpperLowerCase()
    {
        Assert.True(EQForm.TryStringToByte("aBcD", out byte[] b));
        Assert.Equal(new byte[] { 0xAB, 0xCD }, b);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0")] // dispari
    [InlineData("0A1")] // dispari
    [InlineData("GG")] // non hex
    [InlineData("0A ZZ")] // spazio + non hex
    [InlineData("0A1B2")] // dispari + non...
    [InlineData("XYZ")] // non hex
    public void TryStringToByte_Rejects_Malformed_Without_Throwing(string input)
    {
        Assert.False(EQForm.TryStringToByte(input, out byte[] b));
        Assert.NotNull(b);
        Assert.Empty(b);
    }

    [Fact]
    public void TryStringToByte_Full_165_Byte_Preset_Hex()
    {
        // preset "Para Save" = 165 byte hex; 330 caratteri
        string hex = string.Concat(System.Linq.Enumerable.Repeat("3C", 165));
        Assert.True(EQForm.TryStringToByte(hex, out byte[] b));
        Assert.Equal(165, b.Length);
        Assert.Equal(0x3C, b[0]);
        Assert.Equal(0x3C, b[164]);
    }

    [Fact]
    public void Existing_StringToByte_Still_Throws_On_Corrupted()
    {
        // baseline: il metodo esistente lancia su hex corrotto; l'app lo cattura (try/catch+finally). Non modificato.
        // NB: `StringToByte` esistente NON lancia su lunghezza dispari (restituisce array corto; poi `array.Length != 165` lo scarta).
        Assert.ThrowsAny<System.Exception>(() => EQForm.StringToByte("GG"));
        Assert.ThrowsAny<System.Exception>(() => EQForm.StringToByte("0A G"));
    }

    [Fact]
    public void Existing_StringToByte_Valid_Unchanged()
    {
        Assert.Equal(new byte[] { 0x0A, 0x1B, 0xFF }, EQForm.StringToByte("0A1bFF"));
    }
}
