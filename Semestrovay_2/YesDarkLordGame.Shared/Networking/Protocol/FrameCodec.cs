using System.Buffers.Binary;
using System.IO.Compression;

namespace YesDarkLordGame.Shared.Networking.Protocol;

public static class FrameCodec
{
    private static readonly uint[] CrcTable = BuildCrcTable();

    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];

        for (uint i = 0; i < 256; i++)
        {
            var c = i;
            for (var k = 0; k < 8; k++)
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            table[i] = c;
        }

        return table;
    }

    public static uint Crc32(ReadOnlySpan<byte> data)
    {
        var crc = 0xFFFFFFFFu;

        foreach (var b in data)
            crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);

        return crc ^ 0xFFFFFFFFu;
    }

    public static byte[] Encode(FrameType type, ReadOnlySpan<byte> payload, uint sequence)
    {
        if (payload.Length > GameProtocol.MaxPayloadLength)
            throw new ProtocolException("Сообщение слишком велико.");

        var flags = FrameFlags.None;
        byte[] body = payload.ToArray();

        if (body.Length >= GameProtocol.CompressionThreshold)
        {
            var compressed = Compress(body);

            if (compressed.Length < body.Length)
            {
                body = compressed;
                flags |= FrameFlags.Compressed;
            }
        }

        var frame = new byte[GameProtocol.HeaderSize + body.Length];
        GameProtocol.Magic.CopyTo(frame, 0);
        frame[4] = GameProtocol.Version;
        frame[5] = (byte)type;
        frame[6] = (byte)flags;
        frame[7] = 0;
        BinaryPrimitives.WriteUInt32BigEndian(frame.AsSpan(8, 4), sequence);
        BinaryPrimitives.WriteUInt32BigEndian(frame.AsSpan(12, 4), (uint)body.Length);
        BinaryPrimitives.WriteUInt32BigEndian(frame.AsSpan(16, 4), Crc32(body));
        body.CopyTo(frame, GameProtocol.HeaderSize);

        return frame;
    }

    public static async Task WriteFrameAsync(
        Stream stream,
        FrameType type,
        ReadOnlyMemory<byte> payload,
        uint sequence,
        CancellationToken cancellationToken = default)
    {
        var frame = Encode(type, payload.Span, sequence);
        await stream.WriteAsync(frame, cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }

    public static async Task<ProtocolFrame?> ReadFrameAsync(
        Stream stream,
        CancellationToken cancellationToken = default)
    {
        var header = new byte[GameProtocol.HeaderSize];

        var first = await ReadExactAsync(stream, header, cancellationToken);

        if (first == 0)
            return null;

        if (first < header.Length)
            throw new ProtocolException("Соединение оборвано посреди заголовка.");

        if (!header.AsSpan(0, 4).SequenceEqual(GameProtocol.Magic))
            throw new ProtocolException("Неверный идентификатор протокола.");

        if (header[4] != GameProtocol.Version)
            throw new ProtocolException($"Неподдерживаемая версия протокола: {header[4]}.");

        if (!Enum.IsDefined(typeof(FrameType), header[5]))
            throw new ProtocolException($"Неизвестный тип кадра: {header[5]}.");

        var flags = (FrameFlags)header[6];

        if ((header[6] & ~(byte)FrameFlags.Compressed) != 0)
            throw new ProtocolException("Неизвестные флаги кадра.");

        var sequence = BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(8, 4));
        var length = BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(12, 4));
        var crc = BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(16, 4));

        if (length > GameProtocol.MaxPayloadLength)
            throw new ProtocolException("Слишком большая длина тела кадра.");

        var body = new byte[length];

        if (length > 0 && await ReadExactAsync(stream, body, cancellationToken) < body.Length)
            throw new ProtocolException("Соединение оборвано посреди тела кадра.");

        if (Crc32(body) != crc)
            throw new ProtocolException("Контрольная сумма кадра не совпала.");

        if ((flags & FrameFlags.Compressed) != 0)
            body = Decompress(body);

        return new ProtocolFrame
        {
            Type = (FrameType)header[5],
            Flags = flags,
            Sequence = sequence,
            Payload = body
        };
    }

    private static async Task<int> ReadExactAsync(
        Stream stream, byte[] buffer, CancellationToken cancellationToken)
    {
        var total = 0;

        while (total < buffer.Length)
        {
            var read = await stream.ReadAsync(
                buffer.AsMemory(total), cancellationToken);

            if (read == 0)
                break;

            total += read;
        }

        return total;
    }

    private static byte[] Compress(byte[] data)
    {
        using var output = new MemoryStream();

        using (var gzip = new GZipStream(output, CompressionLevel.Fastest, true))
            gzip.Write(data, 0, data.Length);

        return output.ToArray();
    }

    private static byte[] Decompress(byte[] data)
    {
        try
        {
            using var input = new MemoryStream(data);
            using var gzip = new GZipStream(input, CompressionMode.Decompress);
            using var output = new MemoryStream();
            var buffer = new byte[8192];
            int read;

            while ((read = gzip.Read(buffer, 0, buffer.Length)) > 0)
            {
                output.Write(buffer, 0, read);

                if (output.Length > GameProtocol.MaxPayloadLength)
                    throw new ProtocolException("Слишком большое распакованное тело кадра.");
            }

            return output.ToArray();
        }
        catch (InvalidDataException)
        {
            throw new ProtocolException("Не удалось распаковать тело кадра.");
        }
    }
}
