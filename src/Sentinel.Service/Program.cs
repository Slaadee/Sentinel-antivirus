using Serilog;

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
/// Host-only milestone. No sensor polling, scanning, privileged access or remediation
/// is performed by this worker yet.
/// </summary>
internal sealed class SentinelWorker(ILogger<SentinelWorker> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Sentinel Core started at {StartedAtUtc}", DateTimeOffset.UtcNow);
        return Task.Delay(Timeout.Infinite, stoppingToken);
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Sentinel Core is stopping");
        return base.StopAsync(cancellationToken);
    }
}
