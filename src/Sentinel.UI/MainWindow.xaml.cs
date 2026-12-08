using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;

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
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
    }

    private async Task RefreshStatusAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(2));
            await using var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
            await pipe.ConnectAsync(timeout.Token);
            var request = Encoding.UTF8.GetBytes("{\"version\":1,\"operation\":\"status\"}\n");
            await pipe.WriteAsync(request, timeout.Token);
            await pipe.FlushAsync(timeout.Token);

            var responseBuffer = new byte[MaxResponseBytes];
            var length = 0;
            while (length < responseBuffer.Length)
            {
                var read = await pipe.ReadAsync(responseBuffer.AsMemory(length, 1), timeout.Token);
                if (read == 0 || responseBuffer[length] == (byte)'\n') break;
                length += read;
            }
            if (length == 0 || length >= MaxResponseBytes) throw new InvalidDataException("Réponse IPC invalide.");
            var response = JsonSerializer.Deserialize<StatusResponse>(responseBuffer.AsSpan(0, length), JsonOptions);
            if (response is not { Version: 1, Success: true, Status: "running" })
            {
                SetUnavailable("Réponse du service non valide");
                return;
            }

            ConnectionText.Text = "Sentinel Core connecté";
            ConnectionDot.Fill = Brushes.LightGreen;
            CpuValueText.Text = response.Snapshot?.CpuLoadPercent is double cpu ? $"{cpu:0.0}%" : "Collecte…";
            MemoryValueText.Text = response.Snapshot?.MemoryUsedPercent is double memory ? $"{memory:0.0}%" : "Indisponible";
            LastUpdatedText.Text = response.Snapshot is null
                ? "En attente de mesures du service…"
                : $"Dernière mesure reçue à {response.Snapshot.CapturedAtUtc.ToLocalTime():HH:mm:ss}";
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { SetUnavailable("Délai de connexion dépassé"); }
        catch (TimeoutException) { SetUnavailable("Service Sentinel Core arrêté"); }
        catch (IOException) { SetUnavailable("Service Sentinel Core non installé ou arrêté"); }
        catch (JsonException) { SetUnavailable("Réponse du service invalide"); }
        catch (Exception) { SetUnavailable("État du service indisponible"); }
    }

    private void SetUnavailable(string message)
    {
        ConnectionText.Text = message;
        ConnectionDot.Fill = Brushes.Orange;
        CpuValueText.Text = "—";
        MemoryValueText.Text = "—";
        LastUpdatedText.Text = "Aucune mesure reçue";
    }

    private void ShowDashboard()
    {
        PageEyebrow.Text = "CENTRE DE CONTRÔLE";
        PageTitle.Text = "Vue d’ensemble";
        DashboardPage.Visibility = Visibility.Visible;
        FeaturePage.Visibility = Visibility.Collapsed;
        UserSpacePage.Visibility = Visibility.Collapsed;
    }

    private void ShowFeature(string eyebrow, string title, string icon, string description)
    {
        PageEyebrow.Text = eyebrow.ToUpperInvariant();
        PageTitle.Text = title;
        FeatureIcon.Text = icon;
        FeatureTitle.Text = title;
        FeatureDescription.Text = description;
        DashboardPage.Visibility = Visibility.Collapsed;
        FeaturePage.Visibility = Visibility.Visible;
        UserSpacePage.Visibility = Visibility.Collapsed;
    }

    private void ShowUserSpace()
    {
        PageEyebrow.Text = "COMPTE SENTINEL";
        PageTitle.Text = "Espace utilisateur";
        DashboardPage.Visibility = Visibility.Collapsed;
        FeaturePage.Visibility = Visibility.Collapsed;
        UserSpacePage.Visibility = Visibility.Visible;
    }

    private void Dashboard_Click(object sender, RoutedEventArgs e) => ShowDashboard();
    private void Protection_Click(object sender, RoutedEventArgs e) =>
        ShowFeature("Bouclier", "Protection", "⛨", "Le futur centre de protection en temps réel : surveillance des fichiers, détection des menaces et état des modules. Le moteur temps réel n’est pas encore activé.");
    private void Scan_Click(object sender, RoutedEventArgs e) =>
        ShowFeature("Analyse", "Analyses", "⌕", "L’analyse à la demande sera pilotée ici. L’adaptateur ClamAV et le pipeline de classification existent dans le code, mais le lancement depuis l’interface n’est pas encore disponible.");
    private void Quarantine_Click(object sender, RoutedEventArgs e) =>
        ShowFeature("Coffre sécurisé", "Quarantaine", "▣", "Le coffre chiffré et le journal SQLite sont en cours d’intégration. La consultation, la restauration et les contrôles d’accès depuis l’interface restent à construire.");
    private void History_Click(object sender, RoutedEventArgs e) =>
        ShowFeature("Événements", "Historique", "◷", "Cette page affichera les analyses, détections, événements système et actions de Sentinel. La vue historique n’est pas encore reliée à la base de données.");
    private void Settings_Click(object sender, RoutedEventArgs e) =>
        ShowFeature("Configuration", "Paramètres", "⚙", "Les paramètres de protection, les exclusions, les préférences de confidentialité et les options de démarrage seront regroupés ici. Aucun réglage de protection n’est actuellement modifiable.");
    
    private void UserSpace_Click(object sender, RoutedEventArgs e) => ShowUserSpace();

    private sealed record StatusResponse(int Version, bool Success, string Status, DateTimeOffset? StartedAtUtc, string? Error, SystemSnapshot? Snapshot);
    private sealed record SystemSnapshot(DateTimeOffset CapturedAtUtc, double? CpuLoadPercent, double? CpuTemperatureCelsius, double? GpuLoadPercent, double? GpuTemperatureCelsius, double? MemoryUsedPercent);
}