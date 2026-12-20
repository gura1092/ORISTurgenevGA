using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Text.Json;
using YesDarkLordGame.Shared.Enums;
using YesDarkLordGame.Shared.Networking;
using YesDarkLordGame.Shared.Networking.Protocol;

namespace YesDarkLordGame.Tests.Networking;

[TestClass]
public class ProtocolTests
{
    private static byte[] Bytes(string s) => System.Text.Encoding.UTF8.GetBytes(s);

    private static ProtocolFrame? Read(byte[] data) =>
        FrameCodec.ReadFrameAsync(new MemoryStream(data)).GetAwaiter().GetResult();

    [TestMethod]
    public void Encode_ThenRead_RoundTrips()
    {
        var frame = FrameCodec.Encode(FrameType.Command, Bytes("{\"a\":1}"), 7);
        var result = Read(frame)!;

        Assert.AreEqual(FrameType.Command, result.Type);
        Assert.AreEqual(7u, result.Sequence);
        Assert.AreEqual("{\"a\":1}", System.Text.Encoding.UTF8.GetString(result.Payload));
    }

    [TestMethod]
    public void Header_HasExpectedLayout()
    {
        var frame = FrameCodec.Encode(FrameType.Ping, Array.Empty<byte>(), 0x01020304);

        Assert.AreEqual(GameProtocol.HeaderSize, frame.Length);
        Assert.AreEqual("YDLP", System.Text.Encoding.ASCII.GetString(frame, 0, 4));
        Assert.AreEqual(GameProtocol.Version, frame[4]);
        Assert.AreEqual((byte)FrameType.Ping, frame[5]);
        Assert.AreEqual((byte)1, frame[8 + 0] == 1 ? (byte)1 : (byte)0);
        Assert.AreEqual((byte)4, frame[11]);
    }

    [TestMethod]
    public void LargePayload_IsCompressed_AndRestored()
    {
        var text = new string('x', 5000) + "Тёмный Властелин";
        var frame = FrameCodec.Encode(FrameType.ServerMessage, Bytes(text), 1);

        Assert.IsTrue(frame.Length < 1000);
        Assert.IsTrue((frame[6] & (byte)FrameFlags.Compressed) != 0);
        Assert.AreEqual(text, System.Text.Encoding.UTF8.GetString(Read(frame)!.Payload));
    }

    [TestMethod]
    public void EmptyStream_ReturnsNull()
    {
        Assert.IsNull(Read(Array.Empty<byte>()));
    }

    [TestMethod]
    public void BadMagic_Version_Crc_AndTruncation_AreRejected()
    {
        var good = FrameCodec.Encode(FrameType.Command, Bytes("{}"), 0);

        var badMagic = (byte[])good.Clone(); badMagic[0] = (byte)'X';
        Assert.ThrowsExactly<ProtocolException>(() => Read(badMagic));

        var badVersion = (byte[])good.Clone(); badVersion[4] = 99;
        Assert.ThrowsExactly<ProtocolException>(() => Read(badVersion));

        var badType = (byte[])good.Clone(); badType[5] = 200;
        Assert.ThrowsExactly<ProtocolException>(() => Read(badType));

        var badCrc = (byte[])good.Clone(); badCrc[^1] ^= 0xFF;
        Assert.ThrowsExactly<ProtocolException>(() => Read(badCrc));

        Assert.ThrowsExactly<ProtocolException>(() => Read(good.Take(good.Length - 1).ToArray()));
        Assert.ThrowsExactly<ProtocolException>(() => Read(good.Take(10).ToArray()));
    }

    [TestMethod]
    public void OversizedLength_IsRejectedBeforeAllocation()
    {
        var frame = FrameCodec.Encode(FrameType.Command, Array.Empty<byte>(), 0);
        frame[12] = 0x7F;

        Assert.ThrowsExactly<ProtocolException>(() => Read(frame));
    }

    [TestMethod]
    public void Channel_RepliesToPing_AndDeliversMessages()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var wire = new MemoryStream();
        var sender = new ProtocolChannel(wire, options);

        sender.SendSignalAsync(FrameType.Ping).GetAwaiter().GetResult();
        sender.SendJsonAsync(FrameType.Command,
            new GameCommand { Type = GameCommandType.Connect, PlayerName = "Анна" }).GetAwaiter().GetResult();

        var reply = new MemoryStream();
        var receiverStream = new DuplexStream(new MemoryStream(wire.ToArray()), reply);
        var receiver = new ProtocolChannel(receiverStream, options);

        var command = receiver.ReceiveAsync<GameCommand>(FrameType.Command).GetAwaiter().GetResult()!;

        Assert.AreEqual("Анна", command.PlayerName);
        Assert.AreEqual((byte)FrameType.Pong, reply.ToArray()[5]);
    }

    [TestMethod]
    public void Channel_RejectsOutOfOrderAndWrongType()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var skipped = FrameCodec.Encode(FrameType.Command, Bytes("{}"), 5);
        var ch = new ProtocolChannel(new MemoryStream(skipped), options);
        Assert.ThrowsExactly<ProtocolException>(() =>
            ch.ReceiveAsync<GameCommand>(FrameType.Command).GetAwaiter().GetResult());

        var wrong = FrameCodec.Encode(FrameType.ServerMessage, Bytes("{}"), 0);
        var ch2 = new ProtocolChannel(new MemoryStream(wrong), options);
        Assert.ThrowsExactly<ProtocolException>(() =>
            ch2.ReceiveAsync<GameCommand>(FrameType.Command).GetAwaiter().GetResult());
    }

    private sealed class DuplexStream : Stream
    {
        private readonly Stream _in, _out;
        public DuplexStream(Stream i, Stream o) { _in = i; _out = o; }
        public override bool CanRead => true; public override bool CanSeek => false; public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] b, int o, int c) => _in.Read(b, o, c);
        public override long Seek(long o, SeekOrigin s) => throw new NotSupportedException();
        public override void SetLength(long v) => throw new NotSupportedException();
        public override void Write(byte[] b, int o, int c) => _out.Write(b, o, c);
    }
}
