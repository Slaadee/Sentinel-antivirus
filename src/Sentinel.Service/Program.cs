using Serilog;
using Sentinel.Core.Persistence;
using Sentinel.Core.Quarantine;
using Sentinel.Core.Scanning;
using Sentinel.Service.IPC;
using Sentinel.Service.Monitoring;
using Sentinel.Service.Scanning;

var dataDirectory = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
    "Sentinel", "Data");
Directory.CreateDirectory(dataDirectory);
var database = new SentinelDatabase(Path.Combine(dataDirectory, "incidents.db"));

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
    builder.Services.AddSingleton(database);
    builder.Services.AddSingleton(new QuarantineRepository(Path.Combine(dataDirectory, "incidents.db")));
    builder.Services.AddSingleton(new FileFingerprintService(Path.Combine(dataDirectory, "incidents.db")));
    builder.Services.AddSingleton<SentinelPipeServer>();
    builder.Services.AddSingleton<WindowsMetricsMonitor>();
    builder.Services.AddSingleton(sp => new ClamAvScanner(
        builder.Configuration["Sentinel:Scanner:ClamScanPath"],
        sp.GetRequiredService<ILogger<ClamAvScanner>>()));
    builder.Services.AddSingleton<IFileScanEngine>(sp => sp.GetRequiredService<ClamAvScanner>());
    builder.Services.AddSingleton<FileTypeIdentifier>();
    builder.Services.AddSingleton<IQuarantineKeyProtector, DpapiKeyProtector>();
    builder.Services.AddSingleton<QuarantineVault>(sp => new QuarantineVault(
        sp.GetRequiredService<IQuarantineKeyProtector>()));
    builder.Services.AddSingleton<FileScanPipeline>();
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
/// Initializes local persistence before exposing the restricted status-only IPC endpoint.
/// </summary>
internal sealed class SentinelWorker(
    ILogger<SentinelWorker> logger,
    SentinelPipeServer pipeServer,
    SentinelDatabase database,
    FileFingerprintService fingerprints) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await database.InitializeAsync(stoppingToken);
        await fingerprints.InitializeAsync(stoppingToken);
        logger.LogInformation("Sentinel local database initialized");
        logger.LogInformation("Sentinel Core started at {StartedAtUtc}", DateTimeOffset.UtcNow);
        await pipeServer.RunAsync(stoppingToken);
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Sentinel Core is stopping");
        return base.StopAsync(cancellationToken);
    }
}
