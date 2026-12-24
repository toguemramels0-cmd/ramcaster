using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;

namespace RAMCAST.Services;

public record AndroidDevice(string Serial, string Model, string ConnectionType);

/// <summary>
/// Thin wrapper around the bundled "adb.exe" (Android Debug Bridge, Apache 2.0
/// licensed, part of the Android Open Source Project). RAMCAST does not
/// reimplement the Android protocol itself: it drives the official adb
/// binary, which is the same approach used by every mainstream Android
/// mirroring tool (scrcpy, Vysor, ApowerMirror, etc.).
/// </summary>
public class AdbService
{
    private readonly string _adbPath;

    public AdbService()
    {
        _adbPath = Path.Combine(AppContext.BaseDirectory, "engines", "adb.exe");
    }

    private async Task<string> RunAsync(string args)
    {
        if (!File.Exists(_adbPath))
            throw new FileNotFoundException(
                "adb.exe est introuvable dans le dossier 'engines'. " +
                "Voir README_COMPILATION.md pour l'installer avant de compiler.");

        var psi = new ProcessStartInfo
        {
            FileName = _adbPath,
            Arguments = args,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var proc = Process.Start(psi)!;
        string output = await proc.StandardOutput.ReadToEndAsync();
        await proc.WaitForExitAsync();
        return output;
    }

    /// <summary>Lists devices currently reachable via USB or already-paired Wi-Fi.</summary>
    public async Task<List<AndroidDevice>> ListDevicesAsync()
    {
        var output = await RunAsync("devices -l");
        var devices = new List<AndroidDevice>();

        foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Skip(1))
        {
            if (!line.Contains("device")) continue;
            var serial = line.Split(' ')[0].Trim();
            var modelMatch = Regex.Match(line, @"model:(\S+)");
            var model = modelMatch.Success ? modelMatch.Groups[1].Value : "Appareil Android";
            var connType = serial.Contains(':') ? "Wi-Fi" : "USB";
            devices.Add(new AndroidDevice(serial, model, connType));
        }

        return devices;
    }

    /// <summary>
    /// Wireless pairing via the "code de connexion" flow (Android 11+ built-in
    /// wireless debugging: Paramètres > Options développeur > Débogage sans fil
    /// > Associer avec un code). This is the standard, permission-gated way to
    /// establish a Wi-Fi connection without USB.
    /// </summary>
    public async Task<bool> PairAsync(string ipAndPort, string pairingCode)
    {
        var result = await RunAsync($"pair {ipAndPort} {pairingCode}");
        return result.Contains("Successfully paired");
    }

    public async Task<bool> ConnectAsync(string ipAndPort)
    {
        var result = await RunAsync($"connect {ipAndPort}");
        return result.Contains("connected");
    }
}
