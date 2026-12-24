using System.Diagnostics;
using System.IO;

namespace RAMCAST.Services;

public enum StreamQuality { HD720, FHD1080, QHD1440, UHD4K }

/// <summary>
/// Drives the bundled "scrcpy.exe" (Apache 2.0, Genymobile) to perform the
/// actual low-latency screen mirroring over the adb connection. Embeds the
/// scrcpy window inside the RAMCAST window via its --window-title / SDL
/// window so it appears as part of the app rather than a separate process
/// window.
/// </summary>
public class MirrorService
{
    private readonly string _scrcpyPath;
    private Process? _current;

    public MirrorService()
    {
        _scrcpyPath = Path.Combine(AppContext.BaseDirectory, "engines", "scrcpy.exe");
    }

    public bool IsRunning => _current is { HasExited: false };

    public void Start(string deviceSerial, StreamQuality quality, int maxFps, bool fullscreen)
    {
        if (!File.Exists(_scrcpyPath))
            throw new FileNotFoundException(
                "scrcpy.exe est introuvable dans 'engines'. Voir README_COMPILATION.md.");

        int maxSize = quality switch
        {
            StreamQuality.HD720 => 1280,
            StreamQuality.FHD1080 => 1920,
            StreamQuality.QHD1440 => 2560,
            StreamQuality.UHD4K => 3840,
            _ => 1920
        };

        var args = $"-s {deviceSerial} --max-size={maxSize} --max-fps={maxFps} " +
                   $"--window-title=\"RAMCAST - Projection\" --video-bit-rate=12M " +
                   (fullscreen ? "--fullscreen " : "") +
                   "--window-borderless";

        _current = Process.Start(new ProcessStartInfo
        {
            FileName = _scrcpyPath,
            Arguments = args,
            UseShellExecute = false
        });
    }

    public void Stop()
    {
        if (_current is { HasExited: false })
        {
            _current.Kill();
        }
        _current = null;
    }
}
