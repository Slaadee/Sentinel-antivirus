using Serilog;
using Sentinel.Service.IPC;
using Sentinel.Service.Monitoring;
using Sentinel.Service.Scanning;

var logDirectory = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
    "Sentinel", "Logs");
Directory.CreateDirectory(logDirectory);

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File(Path.Combine(logDirectory, "service-.log"),
        rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14, shared: true)
    .CreateLogger();

try
{
    var builder = Host.CreateApplicationBuilder(args);
    builder.Services.AddWindowsService(options => options.ServiceName = "Sentinel Core");
    builder.Services.AddSerilog();
    builder.Services.AddSingleton<SentinelPipeServer>();
    builder.Services.AddSingleton<WindowsMetricsMonitor>();
    builder.Services.AddSingleton<ClamAvScanner>();
    builder.Services.AddHostedService(sp => sp.GetRequiredService<WindowsMetricsMonitor>());
    builder.Services.AddHostedService<SentinelWorker>();
    await builder.Build().RunAsync();
}
catch (Exception exception)
{
    Log.Fatal(exception, "Sentinel Core stopped unexpectedly");
}
finally
{
    await Log.CloseAndFlushAsync();
}

/// <summary>
/// Hosts the restricted local IPC endpoint. This milestone exposes read-only status only;
/// hardware monitoring, scanning and remediation are not implemented yet.
/// </summary>
internal sealed class SentinelWorker(
    ILogger<SentinelWorker> logger,
    SentinelPipeServer pipeServer) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Sentinel Core started at {StartedAtUtc}", DateTimeOffset.UtcNow);
        return pipeServer.RunAsync(stoppingToken);
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Sentinel Core is stopping");
        return base.StopAsync(cancellationToken);
    }
}
