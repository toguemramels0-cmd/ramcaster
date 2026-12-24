using System.Diagnostics;
using System.IO;

namespace RAMCAST.Services;

public enum RecordingSource { ScreenOnly, ScreenPlusMic, ScreenPlusPhoneAudio, ScreenPlusMicPlusSystemAudio }
public enum OutputFormat { MP4, MKV, MOV }

/// <summary>
/// Wraps the bundled "ffmpeg.exe" (LGPL/GPL build, must use the "essentials"
/// or "GPL" build depending on desired codecs — see README_COMPILATION.md)
/// to record the mirrored window region, optionally mixing in microphone
/// and/or system (WASAPI loopback) audio.
/// </summary>
public class RecordingService
{
    private readonly string _ffmpegPath;
    private Process? _current;

    public RecordingService()
    {
        _ffmpegPath = Path.Combine(AppContext.BaseDirectory, "engines", "ffmpeg.exe");
    }

    public bool IsRecording => _current is { HasExited: false };

    public string Start(RecordingSource source, int fps, OutputFormat format, string outputDir)
    {
        if (!File.Exists(_ffmpegPath))
            throw new FileNotFoundException(
                "ffmpeg.exe est introuvable dans 'engines'. Voir README_COMPILATION.md.");

        Directory.CreateDirectory(outputDir);
        string ext = format switch
        {
            OutputFormat.MP4 => "mp4",
            OutputFormat.MKV => "mkv",
            OutputFormat.MOV => "mov",
            _ => "mp4"
        };
        string fileName = $"RAMCAST_{DateTime.Now:yyyyMMdd_HHmmss}.{ext}";
        string fullPath = Path.Combine(outputDir, fileName);

        // gdigrab captures the desktop region where scrcpy's window is shown.
        // In the production build, the exact window handle/region is queried
        // via Win32 (GetWindowRect on the scrcpy SDL window) rather than
        // hardcoded — see MainWindow.xaml.cs BuildCaptureRegionArgs().
        string audioArgs = source switch
        {
            RecordingSource.ScreenOnly => "",
            RecordingSource.ScreenPlusMic => "-f dshow -i audio=\"Microphone\" ",
            RecordingSource.ScreenPlusPhoneAudio => "-f dshow -i audio=\"RAMCAST Virtual Audio\" ",
            RecordingSource.ScreenPlusMicPlusSystemAudio =>
                "-f dshow -i audio=\"Microphone\" -f dshow -i audio=\"virtual-audio-capturer\" ",
            _ => ""
        };

        string args = $"-y -f gdigrab -framerate {fps} -i desktop {audioArgs}" +
                      $"-c:v libx264 -preset veryfast -pix_fmt yuv420p -c:a aac \"{fullPath}\"";

        _current = Process.Start(new ProcessStartInfo
        {
            FileName = _ffmpegPath,
            Arguments = args,
            UseShellExecute = false,
            RedirectStandardInput = true,
            CreateNoWindow = true
        });

        return fullPath;
    }

    public void Stop()
    {
        if (_current is { HasExited: false })
        {
            // ffmpeg exits cleanly (finalizes the file) when it receives 'q' on stdin.
            _current.StandardInput.Write("q");
            _current.StandardInput.Flush();
            _current.WaitForExit(3000);
            if (!_current.HasExited) _current.Kill();
        }
        _current = null;
    }
}
