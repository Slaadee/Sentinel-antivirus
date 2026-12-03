using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using System.Windows;

namespace Sentinel.UI;

public partial class MainWindow : Window
{
    private const string PipeName = "Sentinel.Core.v1";
    private const int MaxResponseBytes = 4096;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly CancellationTokenSource _lifetime = new();

    public MainWindow()
    {
        InitializeComponent();
        Closing += (_, _) => _lifetime.Cancel();
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            while (!_lifetime.IsCancellationRequested)
            {
                await RefreshStatusAsync(_lifetime.Token);
                await Task.Delay(TimeSpan.FromSeconds(2), _lifetime.Token);
            }
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            // Normal window shutdown.
        }
    }

    private async Task RefreshStatusAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(2));

            await using var pipe = new NamedPipeClientStream(
                ".", PipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
            await pipe.ConnectAsync(timeout.Token);

            var request = Encoding.UTF8.GetBytes("{\"version\":1,\"operation\":\"status\"}\n");
            await pipe.WriteAsync(request, timeout.Token);
            await pipe.FlushAsync(timeout.Token);

            var responseBuffer = new byte[MaxResponseBytes];
            var length = 0;
            while (length < responseBuffer.Length)
            {
                var read = await pipe.ReadAsync(responseBuffer.AsMemory(length, 1), timeout.Token);
                if (read == 0 || responseBuffer[length] == (byte)'\n')
                    break;
                length += read;
            }

            if (length == 0 || length >= MaxResponseBytes)
                throw new InvalidDataException("Réponse IPC invalide.");

            var response = JsonSerializer.Deserialize<StatusResponse>(
                responseBuffer.AsSpan(0, length), JsonOptions);

            if (response is not { Version: 1, Success: true, Status: "running" })
            {
                SetUnavailable("Service disponible, réponse refusée");
                return;
            }

            ServiceStatusText.Text = "Connecté • Sentinel Core actif";
            ServiceStatusText.Foreground = System.Windows.Media.Brushes.LightGreen;

            var snapshot = response.Snapshot;
            CpuValueText.Text = snapshot?.CpuLoadPercent is double cpu
                ? $"{cpu:0.0}%"
                : "Collecte…";
            MemoryValueText.Text = snapshot?.MemoryUsedPercent is double memory
                ? $"{memory:0.0}%"
                : "Indisponible";
            LastUpdatedText.Text = snapshot is null
                ? "En attente de mesures…"
                : $"Dernière mesure : {snapshot.CapturedAtUtc.ToLocalTime():HH:mm:ss}";
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            SetUnavailable("Délai de connexion dépassé");
        }
        catch (TimeoutException)
        {
            SetUnavailable("Service Sentinel Core arrêté");
        }
        catch (IOException)
        {
            SetUnavailable("Service Sentinel Core non installé ou arrêté");
        }
        catch (JsonException)
        {
            SetUnavailable("Réponse du service invalide");
        }
        catch (Exception)
        {
            SetUnavailable("État du service indisponible");
        }
    }

    private void SetUnavailable(string message)
    {
        ServiceStatusText.Text = message;
        ServiceStatusText.Foreground = System.Windows.Media.Brushes.Orange;
        CpuValueText.Text = "—";
        MemoryValueText.Text = "—";
        LastUpdatedText.Text = "Aucune mesure reçue";
    }

    private sealed record StatusResponse(
        int Version, bool Success, string Status, DateTimeOffset? StartedAtUtc,
        string? Error, SystemSnapshot? Snapshot);

    private sealed record SystemSnapshot(
        DateTimeOffset CapturedAtUtc,
        double? CpuLoadPercent,
        double? CpuTemperatureCelsius,
        double? GpuLoadPercent,
        double? GpuTemperatureCelsius,
        double? MemoryUsedPercent);
}
