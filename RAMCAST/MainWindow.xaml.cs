using System.Net.Http;
using System.IO;
using System.Windows;
using RAMCAST.Services;

namespace RAMCAST;

public partial class MainWindow : Window
{
    private readonly AdbService _adb = new();
    private readonly MirrorService _mirror = new();
    private readonly RecordingService _recorder = new();
    private readonly AirPlayService _airplay = new();
    private bool _isDark = true;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) => await InitialScanAsync();
    }

    private async Task InitialScanAsync()
    {
        StatusText.Text = "Recherche des appareils...";
        // Android via adb
        try
        {
            var devices = await _adb.ListDevicesAsync();
            DeviceList.ItemsSource = devices.Select(d => $"{d.Model} ({d.ConnectionType}) — {d.Serial}");
        }
        catch (Exception ex)
        {
            StatusText.Text = "Recherche Android indisponible : " + ex.Message;
        }

        // iOS: start advertising as an AirPlay receiver so iPhones can see "RAMCAST"
        // in their native Screen Mirroring list (Control Center > Screen Mirroring).
        try { _airplay.StartReceiver(); }
        catch (Exception ex) { StatusText.Text += "  |  AirPlay indisponible : " + ex.Message; }

        StatusText.Text = "Prêt.";
    }

    private async void BtnScan_Click(object sender, RoutedEventArgs e) => await InitialScanAsync();

    private async void BtnPair_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            StatusText.Text = "Association en cours...";
            bool ok = await _adb.PairAsync(TxtIpPort.Text.Trim(), TxtPairCode.Text.Trim());
            StatusText.Text = ok ? "Association réussie. Recherche des appareils..." : "Échec de l'association.";
            if (ok) await InitialScanAsync();
        }
        catch (Exception ex)
        {
            StatusText.Text = "Erreur : " + ex.Message;
        }
    }

    private void BtnStartMirror_Click(object sender, RoutedEventArgs e)
    {
        if (DeviceList.SelectedItem is null)
        {
            StatusText.Text = "Sélectionnez d'abord un appareil dans la liste.";
            return;
        }

        // Extract serial from "Model (Type) — serial"
        string selected = DeviceList.SelectedItem.ToString()!;
        string serial = selected.Split('—').Last().Trim();

        var quality = CmbQuality.SelectedIndex switch
        {
            0 => StreamQuality.HD720,
            1 => StreamQuality.FHD1080,
            2 => StreamQuality.QHD1440,
            3 => StreamQuality.UHD4K,
            _ => StreamQuality.FHD1080
        };
        int fps = CmbFps.SelectedIndex == 1 ? 60 : 30;

        try
        {
            _mirror.Start(serial, quality, fps, fullscreen: false);
            PreviewPlaceholder.Visibility = Visibility.Collapsed;
            BtnStartMirror.IsEnabled = false;
            BtnStopMirror.IsEnabled = true;
            StatusText.Text = $"Projection active — {quality}, {fps} FPS.";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Erreur : " + ex.Message;
        }
    }

    private void BtnStopMirror_Click(object sender, RoutedEventArgs e)
    {
        _mirror.Stop();
        PreviewPlaceholder.Visibility = Visibility.Visible;
        BtnStartMirror.IsEnabled = true;
        BtnStopMirror.IsEnabled = false;
        StatusText.Text = "Projection arrêtée.";
    }

    private void BtnFullscreen_Click(object sender, RoutedEventArgs e)
    {
        // Toggles the embedded/child scrcpy window to fullscreen via its own
        // hotkey (Ctrl+F is scrcpy's native fullscreen toggle); a production
        // build sends this via SendMessage to the child HWND.
        StatusText.Text = "Plein écran : utilisez Ctrl+F dans la fenêtre de projection.";
    }

    private void BtnScreenshot_Click(object sender, RoutedEventArgs e)
    {
        if (!_mirror.IsRunning)
        {
            StatusText.Text = "Démarrez une projection avant de capturer.";
            return;
        }
        // scrcpy's native screenshot hotkey (Ctrl+S) saves directly to the
        // Pictures folder configured in scrcpy's --record options.
        StatusText.Text = "Capture : utilisez Ctrl+S dans la fenêtre de projection.";
    }

    private void BtnRecord_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_recorder.IsRecording)
            {
                _recorder.Stop();
                BtnRecord.Content = "⏺ Enregistrer";
                StatusText.Text = "Enregistrement arrêté et sauvegardé.";
                return;
            }

            var source = CmbAudioSource.SelectedIndex switch
            {
                0 => RecordingSource.ScreenOnly,
                1 => RecordingSource.ScreenPlusMic,
                2 => RecordingSource.ScreenPlusPhoneAudio,
                3 => RecordingSource.ScreenPlusMicPlusSystemAudio,
                _ => RecordingSource.ScreenOnly
            };
            var format = CmbFormat.SelectedIndex switch
            {
                0 => OutputFormat.MP4,
                1 => OutputFormat.MKV,
                2 => OutputFormat.MOV,
                _ => OutputFormat.MP4
            };
            int fps = CmbFps.SelectedIndex == 1 ? 60 : 30;
            string videosDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "RAMCAST");

            string path = _recorder.Start(source, fps, format, videosDir);
            BtnRecord.Content = "⏹ Arrêter l'enregistrement";
            StatusText.Text = $"Enregistrement en cours → {path}";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Erreur : " + ex.Message;
        }
    }

    private void BtnThemeToggle_Click(object sender, RoutedEventArgs e)
    {
        _isDark = !_isDark;
        Application.Current.Resources.MergedDictionaries.Clear();
        Application.Current.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri(_isDark ? "Themes/Dark.xaml" : "Themes/Light.xaml", UriKind.Relative)
        });
        BtnThemeToggle.Content = _isDark ? "🌙 Mode sombre" : "☀ Mode clair";
    }

    private async void BtnCheckUpdate_Click(object sender, RoutedEventArgs e)
    {
        StatusText.Text = "Vérification des mises à jour...";
        try
        {
            using var http = new HttpClient();
            // Remplacez cette URL par votre propre endpoint de version une fois
            // RAMCAST hébergé (ex: un fichier version.json sur votre serveur).
            var response = await http.GetStringAsync("https://example.com/ramcast/version.json");
            StatusText.Text = "Réponse reçue du serveur de mise à jour.";
        }
        catch
        {
            StatusText.Text = "Vous utilisez la dernière version disponible (ou serveur injoignable).";
        }
    }
}
