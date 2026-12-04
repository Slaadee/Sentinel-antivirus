using System.ComponentModel;
using System.Diagnostics;
using System.Security.Principal;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using System.Text;
using System.Text.Json;
using Sentinel.Contracts.IPC;
using Sentinel.Service.Monitoring;

namespace Sentinel.Service.IPC;

/// <summary>Local named-pipe endpoint. Protocol v1 exposes read-only status only.</summary>
internal sealed class SentinelPipeServer(ILogger<SentinelPipeServer> logger, WindowsMetricsMonitor metrics)
{
    internal const string PipeName = "Sentinel.Core.v1";
    private const int MaxMessageBytes = 4096;
    private static readonly TimeSpan ClientRequestTimeout = TimeSpan.FromSeconds(5);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task RunAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var pipe = CreateServer();
                await pipe.WaitForConnectionAsync(stoppingToken);
                using var clientTimeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                clientTimeout.CancelAfter(ClientRequestTimeout);
                await HandleClientAsync(pipe, clientTimeout.Token);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (OperationCanceledException)
            {
                logger.LogDebug("Sentinel IPC client exceeded the request time limit");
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
        // SYSTEM owns the service endpoint; authenticated local users may query status.
        // No privileged or mutating operation is exposed by this protocol version.
        const string sddl = "D:P(A;;GA;;;SY)(A;;GRGW;;;AU)";
        if (!NativeMethods.ConvertStringSecurityDescriptorToSecurityDescriptor(
                sddl, 1, out var descriptor, out _))
            throw new Win32Exception(Marshal.GetLastWin32Error());

        try
        {
            var attributes = new NativeMethods.SecurityAttributes
            {
                Length = Marshal.SizeOf<NativeMethods.SecurityAttributes>(),
                SecurityDescriptor = descriptor,
                InheritHandle = false
            };

            var handle = NativeMethods.CreateNamedPipe(
                $@"\\.\pipe\{PipeName}",
                NativeMethods.PipeAccessDuplex | NativeMethods.FileFlagOverlapped,
                NativeMethods.PipeTypeByte | NativeMethods.PipeReadModeByte | NativeMethods.PipeWait |
                NativeMethods.PipeRejectRemoteClients,
                1, MaxMessageBytes, MaxMessageBytes, 0, ref attributes);

            if (handle.IsInvalid)
            {
                var error = Marshal.GetLastWin32Error();
                handle.Dispose();
                throw new Win32Exception(error);
            }

            return new NamedPipeServerStream(PipeDirection.InOut, isAsync: true,
                isConnected: false, safePipeHandle: handle);
        }
        finally
        {
            _ = NativeMethods.LocalFree(descriptor);
        }
    }

    private async Task HandleClientAsync(NamedPipeServerStream pipe, CancellationToken token)
    {
        var buffer = new byte[MaxMessageBytes];
        var length = 0;
        while (length < buffer.Length)
        {
            var read = await pipe.ReadAsync(buffer.AsMemory(length, 1), token);
            if (read == 0 || buffer[length] == (byte)'\n') break;
            length += read;
        }

        PipeResponse response;
        if (!IsInteractiveAuthenticatedClient(pipe))
        {
            logger.LogWarning("Rejected Sentinel IPC client outside an authenticated interactive session");
            response = new PipeResponse(1, false, "rejected", Error: "Interactive local user session required");
        }
        else if (length == 0 || length >= MaxMessageBytes)
            response = new PipeResponse(1, false, "rejected", Error: "Invalid or oversized request");
        else
        {
            try
            {
                var request = JsonSerializer.Deserialize<PipeRequest>(buffer.AsSpan(0, length), JsonOptions);
                response = request is { Version: 1, Operation: "status" }
                    ? new PipeResponse(1, true, "running", Snapshot: metrics.Latest)
                    : new PipeResponse(1, false, "rejected", Error: "Unsupported protocol request");
            }
            catch (JsonException)
            {
                response = new PipeResponse(1, false, "rejected", Error: "Malformed request");
            }
        }

        await pipe.WriteAsync(JsonSerializer.SerializeToUtf8Bytes(response, JsonOptions), token);
        await pipe.WriteAsync(new byte[] { (byte)'\n' }, token);
        await pipe.FlushAsync(token);
    }

    private static bool IsInteractiveAuthenticatedClient(NamedPipeServerStream pipe)
    {
        try
        {
            uint clientProcessId;
            if (!NativeMethods.GetNamedPipeClientProcessId(pipe.SafePipeHandle, out clientProcessId) ||
                clientProcessId == 0)
                return false;

            using var clientProcess = Process.GetProcessById((int)clientProcessId);
            if (clientProcess.SessionId == 0)
                return false;

            var authenticatedUser = false;
            pipe.RunAsClient(() =>
            {
                using var identity = WindowsIdentity.GetCurrent();
                authenticatedUser = identity.IsAuthenticated &&
                    identity.User is not null &&
                    !identity.User.IsWellKnown(WellKnownSidType.LocalSystemSid);
            });

            return authenticatedUser;
        }
        catch (Exception exception) when (
            exception is ArgumentException or InvalidOperationException or
            System.ComponentModel.Win32Exception or ObjectDisposedException)
        {
            return false;
        }
    }

    private static class NativeMethods
    {
        internal const uint PipeAccessDuplex = 0x00000003;
        internal const uint FileFlagOverlapped = 0x40000000;
        internal const uint PipeTypeByte = 0x00000000;
        internal const uint PipeReadModeByte = 0x00000000;
        internal const uint PipeWait = 0x00000000;
        internal const uint PipeRejectRemoteClients = 0x00000008;

        [StructLayout(LayoutKind.Sequential)]
        internal struct SecurityAttributes
        {
            public int Length;
            public IntPtr SecurityDescriptor;
            [MarshalAs(UnmanagedType.Bool)] public bool InheritHandle;
        }

        [DllImport("advapi32.dll", EntryPoint = "ConvertStringSecurityDescriptorToSecurityDescriptorW",
            CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool ConvertStringSecurityDescriptorToSecurityDescriptor(
            string stringSecurityDescriptor, uint revision, out IntPtr securityDescriptor, out uint size);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        internal static extern SafePipeHandle CreateNamedPipe(
            string name, uint openMode, uint pipeMode, uint maxInstances,
            uint outBufferSize, uint inBufferSize, uint defaultTimeout,
            ref SecurityAttributes securityAttributes);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GetNamedPipeClientProcessId(
            SafePipeHandle pipe, out uint clientProcessId);

        [DllImport("kernel32.dll")]
        internal static extern IntPtr LocalFree(IntPtr memory);
    }
}
