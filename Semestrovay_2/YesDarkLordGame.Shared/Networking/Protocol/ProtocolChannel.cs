using System.Text.Json;

namespace YesDarkLordGame.Shared.Networking.Protocol;

public sealed class ProtocolChannel : IDisposable
{
    private readonly Stream _stream;
    private readonly JsonSerializerOptions _json;
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private uint _sendSequence;
    private uint _expectedSequence;

    public ProtocolChannel(Stream stream, JsonSerializerOptions json)
    {
        _stream = stream ?? throw new ArgumentNullException(nameof(stream));
        _json = json ?? throw new ArgumentNullException(nameof(json));
    }

    public Task SendJsonAsync<T>(
        FrameType type, T message, CancellationToken cancellationToken = default) =>
        SendRawAsync(type, JsonSerializer.SerializeToUtf8Bytes(message, _json), cancellationToken);

    public Task SendSignalAsync(FrameType type, CancellationToken cancellationToken = default) =>
        SendRawAsync(type, Array.Empty<byte>(), cancellationToken);

    private async Task SendRawAsync(
        FrameType type, byte[] payload, CancellationToken cancellationToken)
    {
        await _writeLock.WaitAsync(cancellationToken);

        try
        {
            await FrameCodec.WriteFrameAsync(
                _stream, type, payload, _sendSequence++, cancellationToken);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public async Task<T?> ReceiveAsync<T>(
        FrameType expected, CancellationToken cancellationToken = default) where T : class
    {
        while (true)
        {
            var frame = await ReceiveFrameWithTimeoutAsync(cancellationToken);

            if (frame == null)
                return null;

            if (frame.Sequence != _expectedSequence)
                throw new ProtocolException(
                    $"Нарушен порядок кадров: ожидался {_expectedSequence}, получен {frame.Sequence}.");

            _expectedSequence++;

            switch (frame.Type)
            {
                case FrameType.Ping:
                    await SendSignalAsync(FrameType.Pong, cancellationToken);
                    continue;

                case FrameType.Pong:
                    continue;

                case FrameType.Close:
                    return null;
            }

            if (frame.Type != expected)
                throw new ProtocolException($"Неожиданный тип кадра: {frame.Type}.");

            try
            {
                return JsonSerializer.Deserialize<T>(frame.Payload, _json)
                       ?? throw new ProtocolException("Пустое сообщение.");
            }
            catch (JsonException)
            {
                throw new ProtocolException("Тело кадра не является корректным JSON.");
            }
        }
    }

    private async Task<ProtocolFrame?> ReceiveFrameWithTimeoutAsync(
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(GameProtocol.IdleTimeout);

        try
        {
            return await FrameCodec.ReadFrameAsync(_stream, timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException("Собеседник молчит слишком долго.");
        }
    }

    public void Dispose()
    {
        _writeLock.Dispose();
    }
}
