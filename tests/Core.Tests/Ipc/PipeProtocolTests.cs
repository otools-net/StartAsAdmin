using System.Buffers.Binary;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Core.Models;

namespace Otools.Net.StartAsAdmin.Core.Tests.Ipc;

public sealed class PipeProtocolTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task WriteThenRead_RoundTripsRequestWithPayload()
    {
        var task = new ManagedTask { Name = "Core Temp", ExecutablePath = "C:\\ct.exe", LaunchMode = LaunchMode.TaskScheduler };
        using var stream = new MemoryStream();

        await PipeProtocol.WriteAsync(stream, PipeRequest.Create(PipeCommand.SaveTask, task), Token);
        stream.Position = 0;
        var received = await PipeProtocol.ReadAsync<PipeRequest>(stream, Token);

        Assert.Equal(PipeCommand.SaveTask, received.Command);
        Assert.Equal(task, received.GetPayload<ManagedTask>());
    }

    [Fact]
    public async Task Read_RejectsOversizedLength()
    {
        var header = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(header, PipeProtocol.MaxMessageBytes + 1);
        using var stream = new MemoryStream(header);

        await Assert.ThrowsAsync<InvalidDataException>(() => PipeProtocol.ReadAsync<PipeRequest>(stream, Token));
    }

    [Fact]
    public async Task Read_TruncatedStream_Throws()
    {
        using var stream = new MemoryStream([10, 0, 0, 0, 1, 2]);

        await Assert.ThrowsAsync<EndOfStreamException>(() => PipeProtocol.ReadAsync<PipeRequest>(stream, Token));
    }

    [Fact]
    public void FailedResponse_GetPayloadThrowsWithServiceMessage()
    {
        var response = PipeResponse.Fail("Access denied");

        var error = Assert.Throws<PipeCommandException>(() => response.GetPayload<int>());
        Assert.Equal("Access denied", error.Message);
    }

    [Fact]
    public void OkResponse_ReturnsPayload() =>
        Assert.Equal(42, PipeResponse.Ok(42).GetPayload<int>());

    [Fact]
    public void Request_WithoutPayload_ThrowsReadableError() =>
        Assert.Throws<InvalidDataException>(() => new PipeRequest(PipeCommand.SaveTask).GetPayload<ManagedTask>());
}
