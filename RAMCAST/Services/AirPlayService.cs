using System.Diagnostics;
using System.IO;

namespace RAMCAST.Services;

/// <summary>
/// iPhone/iPad mirroring works differently from Android: iOS does not expose
/// a debugging protocol like adb. Apple's native "Screen Mirroring" feature
/// (Control Center) uses AirPlay, and will list ANY AirPlay receiver
/// advertised on the same Wi-Fi network via Bonjour/mDNS — no app install
/// required on the phone.
///
/// RAMCAST bundles "uxplay.exe" (GPL-2.0, open-source AirPlay mirroring
/// receiver) to advertise itself as "RAMCAST" in the iPhone's AirPlay list
/// and receive the H.264 video stream Apple sends.
///
/// IMPORTANT LIMITATION (must be disclosed to the end user): Apple does not
/// license or document AirPlay; UxPlay is a reverse-engineered, unofficial
/// implementation. It works reliably for mirroring on most iOS versions but
/// Apple can change the protocol at any time and break it until UxPlay is
/// updated. There is no way around this without becoming an Apple MFi/
/// AirPlay licensee, which requires a commercial agreement with Apple.
/// USB connection to iPhone for mirroring is not supported for the same
/// reason (no public Apple API for third parties).
/// </summary>
public class AirPlayService
{
    private readonly string _uxplayPath;
    private Process? _current;

    public AirPlayService()
    {
        _uxplayPath = Path.Combine(AppContext.BaseDirectory, "engines", "uxplay.exe");
    }

    public bool IsRunning => _current is { HasExited: false };

    /// <summary>Starts advertising this PC as an AirPlay receiver named "RAMCAST".</summary>
    public void StartReceiver()
    {
        if (!File.Exists(_uxplayPath))
            throw new FileNotFoundException(
                "uxplay.exe est introuvable dans 'engines'. Voir README_COMPILATION.md.");

        _current = Process.Start(new ProcessStartInfo
        {
            FileName = _uxplayPath,
            Arguments = "-n RAMCAST -nh", // -nh = no HLS audio dump, video window only
            UseShellExecute = false,
            CreateNoWindow = true
        });
    }

    public void StopReceiver()
    {
        if (_current is { HasExited: false }) _current.Kill();
        _current = null;
    }
}
