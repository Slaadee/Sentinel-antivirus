using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Sentinel.Contracts.IPC;

namespace Sentinel.Service.IPC;

/// <summary>
/// Local named-pipe endpoint. The only supported operation is read-only status.
/// No caller-provided command, path, process name, or shell content is ever executed.
/// </summary>
internal sealed class SentinelPipeServer(ILogger<SentinelPipeServer> logger)
{
    internal const string PipeName = "Sentinel.Core.v1";
    private const int MaxMessageBytes = 4096;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task RunAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var pipe = CreateServer();
                await pipe.WaitForConnectionAsync(stoppingToken);
                await HandleClientAsync(pipe, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Sentinel IPC client session failed");
                await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
            }
        }
    }

    private static NamedPipeServerStream CreateServer()
    {
        var security = new PipeSecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new PipeAccessRule(
            new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
            PipeAccessRights.FullControl,
            AccessControlType.Allow));
        security.AddAccessRule(new PipeAccessRule(
            new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null),
            PipeAccessRights.ReadWrite,
            AccessControlType.Allow));

        return NamedPipeServerStreamAcl.Create(
            PipeName,
            PipeDirection.InOut,
            maxNumberOfServerInstances: 1,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous,
            inBufferSize: 4096,
            outBufferSize: 4096,
            pipeSecurity: security);
    }

    private async Task HandleClientAsync(NamedPipeServerStream pipe, CancellationToken cancellationToken)
    {
        var buffer = new byte[MaxMessageBytes];
        var length = 0;

        while (length < buffer.Length)
        {
            var read = await pipe.ReadAsync(buffer.AsMemory(length, 1), cancellationToken);
            if (read == 0 || buffer[length] == (byte)'\n')
                break;
            length += read;
        }

        PipeResponse response;
        if (length == 0 || length >= MaxMessageBytes)
        {
            response = new PipeResponse(1, false, "rejected", Error: "Invalid or oversized request");
        }
        else
        {
            try
            {
                var request = JsonSerializer.Deserialize<PipeRequest>(buffer.AsSpan(0, length), JsonOptions);
                response = request is { Version: 1, Operation: "status" }
                    ? new PipeResponse(1, true, "running")
                    : new PipeResponse(1, false, "rejected", Error: "Unsupported protocol request");
            }
            catch (JsonException)
            {
                response = new PipeResponse(1, false, "rejected", Error: "Malformed request");
            }
        }

        var payload = JsonSerializer.SerializeToUtf8Bytes(response, JsonOptions);
        await pipe.WriteAsync(payload, cancellationToken);
        await pipe.WriteAsync(new byte[] { (byte)'\n' }, cancellationToken);
        await pipe.FlushAsync(cancellationToken);
    }
}
