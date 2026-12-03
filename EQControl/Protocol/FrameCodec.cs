using System;

namespace EQControl.Protocol;

/// <summary>
/// Codec puro per il framing proprietario HidaEQ su USB HID.
/// Frame: <c>A5 5A 21 &lt;cmd&gt; &lt;len&gt; &lt;payload[len]&gt; 16</c>, little-endian, **nessun checksum, nessun ACK**.
/// Indirizzi verificati su <c>EQControl.EQForm</c> (factory_id=33=0x21, trailer 22=0x16) e <c>docs/usb/COMMANDS.md</c>.
///
/// <para>Questo tipo è **additivo e non ancora rewired** in <c>EQForm</c>: non altera il protocollo funzionante,
/// non invia nulla all'hardware, non introduce opcode. Espone solo costruzione/validazione testabile.</para>
/// </summary>
public static class FrameCodec
{
    /// <summary>Sync byte 0 (0xA5, 165).</summary>
    public const byte Sync0 = 0xA5;
    /// <summary>Sync byte 1 (0x5A, 90).</summary>
    public const byte Sync1 = 0x5A;
    /// <summary>factory_id / protocol id (0x21, 33). Corrisponde a <c>EQForm.factory_id</c>.</summary>
    public const byte FactoryId = 0x21;
    /// <summary>Trailer (0x16, 22).</summary>
    public const byte Trailer = 0x16;
    /// <summary>Numero di byte di intestazione prima del payload: sync0, sync1, factory_id, cmd, len.</summary>
    public const int HeaderLength = 5;
    /// <summary>Dimensione report HID reale (il frame sta dentro il report a 64 byte; qui si costruisce solo il frame).</summary>
    public const int HidReportSize = 64;

    /// <summary>
    /// Costruisce un frame completo: <c>A5 5A 21 cmd len payload… 16</c>.
    /// <paramref name="cmd"/> è il comando già tabellato in <c>docs/usb/COMMANDS.md</c>; nessun opcode inventato.
    /// <paramref name="payload"/> viene copiato tale e quale; <c>len</c> = numero di byte di payload.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="payload"/> è null.</exception>
    /// <exception cref="ArgumentException">payload più lungo di <see cref="byte.MaxValue"/>.</exception>
    public static byte[] Build(byte cmd, byte[] payload)
    {
        if (payload is null)
        {
            throw new ArgumentNullException(nameof(payload));
        }

        if (payload.Length > byte.MaxValue)
        {
            throw new ArgumentException("payload supera 255 byte (len e' un byte).", nameof(payload));
        }

        int payloadLength = payload.Length;
        var frame = new byte[HeaderLength + payloadLength + 1];
        frame[0] = Sync0;
        frame[1] = Sync1;
        frame[2] = FactoryId;
        frame[3] = cmd;
        frame[4] = (byte)payloadLength;
        if (payloadLength > 0)
        {
            Array.Copy(payload, 0, frame, HeaderLength, payloadLength);
        }
        frame[HeaderLength + payloadLength] = Trailer;
        return frame;
    }

    /// <summary>
    /// Valida un frame ricevuto **prima del parsing**: magic (0xA5 0x5A 0x21), <c>len</c> coerente con la lunghezza,
    /// trailer 0x16, bounds. Estrae <paramref name="cmd"/>, <paramref name="payloadOffset"/> e <paramref name="payloadLength"/>.
    /// Non verifica il comando (i cmd validi sono 29–55; vedi <c>docs/usb/COMMANDS.md</c>).
    /// </summary>
    public static bool TryValidate(byte[] frame, out byte cmd, out int payloadOffset, out int payloadLength)
    {
        cmd = 0;
        payloadOffset = HeaderLength;
        payloadLength = 0;

        if (frame is null)
        {
            return false;
        }

        // servono almeno header(5) + trailer(1)
        if (frame.Length < HeaderLength + 1)
        {
            return false;
        }

        if (frame[0] != Sync0 || frame[1] != Sync1 || frame[2] != FactoryId)
        {
            return false;
        }

        int len = frame[4];
        // bounds: len byte + trailer devono stare dentro; nessun overflow
        long total = (long)HeaderLength + len + 1;
        if (total != frame.Length)
        {
            return false;
        }

        if (frame[HeaderLength + len] != Trailer)
        {
            return false;
        }

        cmd = frame[3];
        payloadLength = len;
        payloadOffset = HeaderLength;
        return true;
    }

    /// <summary>True se <paramref name="frame"/> è un frame valido (vedi <see cref="TryValidate"/>).</summary>
    public static bool IsValid(byte[] frame) => TryValidate(frame, out _, out _, out _);

    /// <summary>Estrae una copia del payload se il frame è valido; altrimenti null.</summary>
    public static byte[] TryGetPayload(byte[] frame)
    {
        if (!TryValidate(frame, out _, out int offset, out int length))
        {
            return null;
        }

        var payload = new byte[length];
        if (length > 0)
        {
            Array.Copy(frame, offset, payload, 0, length);
        }
        return payload;
    }
}
