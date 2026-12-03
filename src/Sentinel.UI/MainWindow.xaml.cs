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

    public MainWindow() => InitializeComponent();

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        ServiceStatusText.Text = "Connexion au service…";
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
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

            ServiceStatusText.Text = response is { Version: 1, Success: true, Status: "running" }
                ? "Connecté • Sentinel Core actif"
                : "Service disponible, réponse refusée";
            ServiceStatusText.Foreground = response is { Version: 1, Success: true, Status: "running" }
                ? System.Windows.Media.Brushes.LightGreen
                : System.Windows.Media.Brushes.Orange;
        }
        catch (OperationCanceledException)
        {
            SetUnavailable("Service non joignable (délai dépassé)");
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
    }

    private sealed record StatusResponse(int Version, bool Success, string Status, string? Error);
}
