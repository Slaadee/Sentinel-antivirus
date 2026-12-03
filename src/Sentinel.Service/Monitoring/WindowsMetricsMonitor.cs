using System.Runtime.InteropServices;
using Sentinel.Contracts.Monitoring;

namespace Sentinel.Service.Monitoring;

/// <summary>
/// Low-overhead Windows CPU and physical-memory sampler. Unsupported sensors remain null;
/// values are never guessed or synthesized.
/// </summary>
internal sealed class WindowsMetricsMonitor(ILogger<WindowsMetricsMonitor> logger) : BackgroundService
{
    private SystemSnapshot _latest = new(DateTimeOffset.UtcNow, null, null, null, null, null);
    private ulong? _previousIdle;
    private ulong? _previousKernel;
    private ulong? _previousUser;

    public SystemSnapshot Latest => Volatile.Read(ref _latest);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Windows metrics sampler started");
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        do
        {
            try
            {
                Sample();
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Windows metrics sample failed");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private void Sample()
    {
        double? cpuLoad = null;
        if (NativeMethods.GetSystemTimes(out var idle, out var kernel, out var user))
        {
            var idleValue = idle.ToUInt64();
            var kernelValue = kernel.ToUInt64();
            var userValue = user.ToUInt64();

            if (_previousIdle.HasValue && _previousKernel.HasValue && _previousUser.HasValue)
            {
                var idleDelta = idleValue - _previousIdle.Value;
                var totalDelta = (kernelValue - _previousKernel.Value) +
                                 (userValue - _previousUser.Value);
                if (totalDelta > 0 && idleDelta <= totalDelta)
                    cpuLoad = Math.Clamp(100d * (totalDelta - idleDelta) / totalDelta, 0d, 100d);
            }

            _previousIdle = idleValue;
            _previousKernel = kernelValue;
            _previousUser = userValue;
        }

        double? memoryUsed = null;
        var memory = new NativeMethods.MemoryStatusEx
        {
            Length = (uint)Marshal.SizeOf<NativeMethods.MemoryStatusEx>()
        };
        if (NativeMethods.GlobalMemoryStatusEx(ref memory) && memory.TotalPhysical > 0)
        {
            memoryUsed = Math.Clamp(
                100d * (memory.TotalPhysical - memory.AvailablePhysical) / memory.TotalPhysical,
                0d, 100d);
        }

        Volatile.Write(ref _latest, new SystemSnapshot(
            DateTimeOffset.UtcNow, cpuLoad, null, null, null, memoryUsed));
    }

    private static class NativeMethods
    {
        [StructLayout(LayoutKind.Sequential)]
        internal struct FileTime
        {
            public uint Low;
            public uint High;
            public readonly ulong ToUInt64() => ((ulong)High << 32) | Low;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        internal struct MemoryStatusEx
        {
            public uint Length;
            public uint MemoryLoad;
            public ulong TotalPhysical;
            public ulong AvailablePhysical;
            public ulong TotalPageFile;
            public ulong AvailablePageFile;
            public ulong TotalVirtual;
            public ulong AvailableVirtual;
            public ulong AvailableExtendedVirtual;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GetSystemTimes(
            out FileTime idleTime, out FileTime kernelTime, out FileTime userTime);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);
    }
}
