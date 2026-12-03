using EQControl.Protocol;
using Xunit;

namespace HidaEQ.ProtocolTests;

/// <summary>
/// Test del codec puro. Vettori noti da <c>docs/usb/COMMANDS.md</c>, output di <c>tools\usb-simulator.ps1</c>
/// e verifica su <c>EQControl.EQForm</c> (factory_id=0x21, trailer 0x16, len=payload, LE). Nessun hardware.
/// </summary>
public class FrameCodecTests
{
    [Fact]
    public void Build_Produces_Header_Len_Payload_Trailer()
    {
        byte[] f = FrameCodec.Build(0x2F, new byte[] { 0x00, 0x11, 0x2D, 0x00 });
        Assert.Equal(new byte[] { 0xA5, 0x5A, 0x21, 0x2F, 0x04, 0x00, 0x11, 0x2D, 0x00, 0x16 }, f);
    }

    // Vettori noti (docs/usb/COMMANDS.md + usb-simulator)
    [Theory]
    [InlineData(new byte[] { 0xA5, 0x5A, 0x21, 0x1F, 0x01, 0x00, 0x16 })] // Device_Online cmd 31
    [InlineData(new byte[] { 0xA5, 0x5A, 0x21, 0x2F, 0x04, 0x00, 0x11, 0x2D, 0x00, 0x16 })] // SetEQ ch0 band17 -3dB cmd 47
    [InlineData(new byte[] { 0xA5, 0x5A, 0x21, 0x31, 0x03, 0x02, 0x50, 0x00, 0x16 })] // SetOutVol ch2 0dB cmd 49 (0x50=80)
    [InlineData(new byte[] { 0xA5, 0x5A, 0x21, 0x21, 0x02, 0x00, 0x04, 0x16 })] // GetVer cmd31->cmd33 len2
    public void TryValidate_Accepts_Known_Good_Frames(byte[] frame)
    {
        Assert.True(FrameCodec.IsValid(frame));
    }

    [Fact]
    public void Build_Device_Online_Matches_Doc()
    {
        // docs/usb/COMMANDS.md: A5 5A 21 1F 01 00 16
        Assert.Equal(
            new byte[] { 0xA5, 0x5A, 0x21, 0x1F, 0x01, 0x00, 0x16 },
            FrameCodec.Build(0x1F, new byte[] { 0x00 }));
    }

    [Fact]
    public void Build_SetEQ_Matches_Doc_And_EQForm()
    {
        // docs/usb/COMMANDS.md + EQForm(SetEQ): A5 5A 21 2F 04 00 11 2D 00 16 ; len=4 ; payload ch band gainLE
        Assert.Equal(
            new byte[] { 0xA5, 0x5A, 0x21, 0x2F, 0x04, 0x00, 0x11, 0x2D, 0x00, 0x16 },
            FrameCodec.Build(0x2F, new byte[] { 0x00, 0x11, 0x2D, 0x00 }));
    }

    [Fact]
    public void Build_SetOutVol_Matches_Doc()
    {
        // docs/usb/COMMANDS.md: A5 5A 21 31 03 02 50 00 16 ; vol 0x50=80 ch2
        Assert.Equal(
            new byte[] { 0xA5, 0x5A, 0x21, 0x31, 0x03, 0x02, 0x50, 0x00, 0x16 },
            FrameCodec.Build(0x31, new byte[] { 0x02, 0x50, 0x00 }));
    }

    [Fact]
    public void Build_GetVer_Response_Matches_Simulator()
    {
        // tools\usb-simulator.ps1 GetVer->cmd33: A55A212102000416
        Assert.Equal(
            new byte[] { 0xA5, 0x5A, 0x21, 0x21, 0x02, 0x00, 0x04, 0x16 },
            FrameCodec.Build(0x21, new byte[] { 0x00, 0x04 }));
    }

    [Fact]
    public void Build_Empty_Payload_Is_Len_Zero()
    {
        byte[] f = FrameCodec.Build(0x37, new byte[0]); // len0 (es. notifica cmd 55; qui solo framing)
        Assert.Equal(new byte[] { 0xA5, 0x5A, 0x21, 0x37, 0x00, 0x16 }, f);
    }

    [Fact]
    public void Build_Rejects_Null_And_Oversize()
    {
        Assert.Throws<System.ArgumentNullException>(() => FrameCodec.Build(0x1F, null));
        Assert.Throws<System.ArgumentException>(() => FrameCodec.Build(0x1F, new byte[256]));
    }

    [Theory]
    [InlineData(new byte[] { })] // vuoto
    [InlineData(new byte[] { 0xA5, 0x5A })] // troppo corto
    [InlineData(new byte[] { 0xA4, 0x5A, 0x21, 0x1F, 0x01, 0x00, 0x16 })] // sync0 errato
    [InlineData(new byte[] { 0xA5, 0x5B, 0x21, 0x1F, 0x01, 0x00, 0x16 })] // sync1 errato
    [InlineData(new byte[] { 0xA5, 0x5A, 0x22, 0x1F, 0x01, 0x00, 0x16 })] // factory_id errato
    [InlineData(new byte[] { 0xA5, 0x5A, 0x21, 0x1F, 0x02, 0x00, 0x16 })] // len non coerente (len2, 1 payload)
    [InlineData(new byte[] { 0xA5, 0x5A, 0x21, 0x1F, 0x01, 0x00, 0x15 })] // trailer errato
    [InlineData(new byte[] { 0xA5, 0x5A, 0x21, 0x1F, 0x01, 0x00, 0x16, 0x00 })] // byte extra
    public void TryValidate_Rejects_Malformed(byte[] frame)
    {
        Assert.False(FrameCodec.IsValid(frame));
    }

    [Fact]
    public void TryValidate_Rejects_Null()
    {
        Assert.False(FrameCodec.IsValid(null));
    }

    [Fact]
    public void TryValidate_Extracts_Cmd_And_Payload()
    {
        byte[] f = { 0xA5, 0x5A, 0x21, 0x2F, 0x04, 0x00, 0x11, 0x2D, 0x00, 0x16 };
        Assert.True(FrameCodec.TryValidate(f, out byte cmd, out int off, out int len));
        Assert.Equal(0x2F, cmd);
        Assert.Equal(5, off);
        Assert.Equal(4, len);
        Assert.Equal(new byte[] { 0x00, 0x11, 0x2D, 0x00 }, FrameCodec.TryGetPayload(f));
    }

    [Fact]
    public void TryGetPayload_Null_On_Malformed()
    {
        Assert.Null(FrameCodec.TryGetPayload(new byte[] { 0xA5, 0x5A, 0x21, 0x1F, 0x01, 0x00, 0x15 }));
    }
}
