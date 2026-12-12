using System;
using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;

namespace DontForgetTimeAndBattery.Battery;

/// <summary>Reads the battery state on macOS. <c>pmset</c> is the primary source, with an
/// <c>ioreg</c> fallback in case <c>pmset</c> output changes or is unavailable.</summary>
public sealed class MacBatteryReader : IBatteryReader
{
    private static readonly Regex PercentPattern = new(@"(\d{1,3})%", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex IoregIntPattern = new(@"^\s*(?:\|\s*)*""(\w+)""\s*=\s*(\d+)", RegexOptions.Compiled | RegexOptions.Multiline | RegexOptions.CultureInvariant);

    public string PlatformId => "macOS (pmset / ioreg)";

    public BatteryStatus Read()
    {
        string? output = Run("/usr/bin/pmset", "-g batt");
        if (TryParsePmset(output, out BatteryStatus status))
            return status;

        output = Run("/usr/sbin/ioreg", "-rc AppleSmartBattery -w0");
        if (TryParseIoreg(output, out status))
            return status;

        return BatteryStatus.Unknown;
    }

    /// <summary>Parse typical <c>pmset -g batt</c> output.</summary>
    /// <example>
    /// Now drawing from 'Battery Power'
    ///  -InternalBattery-0 (id=4653155)	85%; discharging; 4:12 remaining present: true
    /// </example>
    internal static bool TryParsePmset(string? output, out BatteryStatus status)
    {
        status = BatteryStatus.Unknown;
        if (string.IsNullOrWhiteSpace(output))
            return false;

        Match match = PercentPattern.Match(output);
        if (!match.Success || !int.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int percent))
            return false;

        percent = Math.Clamp(percent, 0, 100);

        // The state token sits after the percentage, e.g. "85%; discharging; ...".
        string? state = null;
        foreach (string rawLine in output.Split('\n'))
        {
            string line = rawLine.Trim();
            if (!line.Contains('%'))
                continue;

            string[] parts = line.Split(';');
            if (parts.Length > 1)
                state = parts[1].Trim();
            break;
        }

        bool charging =
            state is not null
            && (state.StartsWith("charging", StringComparison.OrdinalIgnoreCase)
                || state.StartsWith("finishing charge", StringComparison.OrdinalIgnoreCase)
                || state.StartsWith("charged", StringComparison.OrdinalIgnoreCase));

        bool onAc = output.Contains("AC Power", StringComparison.OrdinalIgnoreCase);

        status = new BatteryStatus(
            percent,
            hasBattery: true,
            isCharging: charging,
            source: onAc ? PowerSource.Ac : PowerSource.Battery
        );
        return true;
    }

    /// <summary>Parse <c>ioreg -rc AppleSmartBattery -w0</c> output as a fallback.</summary>
    internal static bool TryParseIoreg(string? output, out BatteryStatus status)
    {
        status = BatteryStatus.Unknown;
        if (string.IsNullOrWhiteSpace(output))
            return false;

        int? current = null;
        int? maxCapacity = null;
        int? rawMaxCapacity = null;

        foreach (Match match in IoregIntPattern.Matches(output))
        {
            if (!int.TryParse(match.Groups[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
                continue;

            switch (match.Groups[1].Value)
            {
                case "CurrentCapacity":
                    current = value;
                    break;
                case "MaxCapacity":
                    maxCapacity = value;
                    break;
                case "AppleRawMaxCapacity":
                    rawMaxCapacity = value;
                    break;
            }
        }

        if (current is null)
            return false;

        // Newer macOS versions report percentages (0-100) instead of mAh.
        int? max = rawMaxCapacity is > 100 ? rawMaxCapacity : maxCapacity;
        int percent = max is > 100
            ? (int)Math.Round(current.Value * 100d / max.Value)
            : current.Value;
        percent = Math.Clamp(percent, 0, 100);

        bool charging = Regex.IsMatch(output, @"""IsCharging""\s*=\s*Yes", RegexOptions.CultureInvariant);
        bool external = Regex.IsMatch(output, @"""ExternalConnected""\s*=\s*Yes", RegexOptions.CultureInvariant);

        status = new BatteryStatus(
            percent,
            hasBattery: true,
            isCharging: charging,
            source: external ? PowerSource.Ac : PowerSource.Battery
        );
        return true;
    }

    /// <summary>Run a helper binary and capture its standard output. Returns <c>null</c> on any failure.</summary>
    private static string? Run(string fileName, string arguments)
    {
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using Process? process = Process.Start(startInfo);
            if (process is null)
                return null;

            string output = process.StandardOutput.ReadToEnd();

            if (!process.WaitForExit(3000))
            {
                try { process.Kill(); }
                catch { /* best effort */ }
                return null;
            }

            return process.ExitCode == 0 ? output : null;
        }
        catch
        {
            return null;
        }
    }
}
