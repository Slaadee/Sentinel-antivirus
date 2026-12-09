using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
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
        TodayText.Text = DateTime.Now.ToString("dddd d MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("fr-FR")).ToUpperInvariant();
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
        PageEyebrow.Text = "SENTINEL / ACCUEIL";
        PageTitle.Text = "Vue d’ensemble";
        DashboardPage.Visibility = Visibility.Visible;
        FeaturePage.Visibility = Visibility.Collapsed;
        StudioPage.Visibility = Visibility.Collapsed;
        AccountPage.Visibility = Visibility.Collapsed;
        SetActiveNavigation(DashboardNav);
    }

    private void ShowFeature(string eyebrow, string title, string icon, string description)
    {
        PageEyebrow.Text = $"SENTINEL / {eyebrow.ToUpperInvariant()}";
        PageTitle.Text = title;
        FeatureKicker.Text = $"MODULE / {eyebrow.ToUpperInvariant()}";
        FeatureHeading.Text = title;
        FeatureIcon.Text = icon;
        FeatureDescription.Text = description;
        FeatureStateTitle.Text = title == "Protection" ? "Protection en temps réel inactive" : "Module en préparation";
        FeatureStatus.Text = title == "Protection" ? "Pas de protection active" : "En développement";
        DashboardPage.Visibility = Visibility.Collapsed;
        FeaturePage.Visibility = Visibility.Visible;
        StudioPage.Visibility = Visibility.Collapsed;
        AccountPage.Visibility = Visibility.Collapsed;
    }

    private void SetActiveNavigation(Button active)
    {
        foreach (var button in new[] { DashboardNav, ProtectionNav, ScanNav, QuarantineNav, HistoryNav, StudioNav, SettingsNav, AccountNav })
        {
            button.Background = button == active ? new SolidColorBrush(Color.FromRgb(34, 51, 47)) : Brushes.Transparent;
            button.Foreground = button == active ? Brushes.White : new SolidColorBrush(Color.FromRgb(174, 185, 194));
        }
    }

    private void Dashboard_Click(object sender, RoutedEventArgs e) => ShowDashboard();
    private void Protection_Click(object sender, RoutedEventArgs e) { ShowFeature("Protection", "Protection", "◇", "Le futur centre de protection regroupera l’état des modules, la surveillance des fichiers et les détections. Le moteur temps réel n’est pas actif dans cette préversion."); SetActiveNavigation(ProtectionNav); }
    private void Scan_Click(object sender, RoutedEventArgs e) { ShowFeature("Analyses", "Analyses", "⌕", "L’analyse à la demande sera pilotée ici. L’adaptateur ClamAV et le pipeline de classification existent dans le projet, mais le lancement depuis l’interface n’est pas encore disponible."); SetActiveNavigation(ScanNav); }
    private void Quarantine_Click(object sender, RoutedEventArgs e) { ShowFeature("Quarantaine", "Quarantaine", "▤", "Le coffre chiffré et le journal SQLite sont en cours d’intégration. La consultation, la restauration et les contrôles d’accès depuis l’interface restent à construire."); SetActiveNavigation(QuarantineNav); }
    private void History_Click(object sender, RoutedEventArgs e) { ShowFeature("Historique", "Historique", "◷", "Cette page affichera les analyses, détections, événements système et actions de Sentinel. La vue historique n’est pas encore reliée à la base de données."); SetActiveNavigation(HistoryNav); }
    private void Settings_Click(object sender, RoutedEventArgs e) { ShowFeature("Paramètres", "Paramètres", "⚙", "Les préférences, les exclusions, la confidentialité et les options de démarrage seront regroupées ici. Aucun réglage de protection n’est actuellement modifiable."); SetActiveNavigation(SettingsNav); }
    private void Studio_Click(object sender, RoutedEventArgs e)
    {
        PageEyebrow.Text = "SENTINEL / STUDIO";
        PageTitle.Text = "Studio";
        DashboardPage.Visibility = Visibility.Collapsed;
        FeaturePage.Visibility = Visibility.Collapsed;
        StudioPage.Visibility = Visibility.Visible;
        AccountPage.Visibility = Visibility.Collapsed;
        SetActiveNavigation(StudioNav);
    }
    private void Account_Click(object sender, RoutedEventArgs e)
    {
        PageEyebrow.Text = "SENTINEL / COMPTE";
        PageTitle.Text = "Espace utilisateur";
        DashboardPage.Visibility = Visibility.Collapsed;
        FeaturePage.Visibility = Visibility.Collapsed;
        StudioPage.Visibility = Visibility.Collapsed;
        AccountPage.Visibility = Visibility.Visible;
        SetActiveNavigation(AccountNav);
    }
    
    private sealed record StatusResponse(int Version, bool Success, string Status, DateTimeOffset? StartedAtUtc, string? Error, SystemSnapshot? Snapshot);
    private sealed record SystemSnapshot(DateTimeOffset CapturedAtUtc, double? CpuLoadPercent, double? CpuTemperatureCelsius, double? GpuLoadPercent, double? GpuTemperatureCelsius, double? MemoryUsedPercent);
}
