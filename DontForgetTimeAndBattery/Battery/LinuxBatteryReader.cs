using System;
using System.Globalization;
using System.IO;
using System.Linq;

namespace DontForgetTimeAndBattery.Battery;

/// <summary>Reads the battery state on Linux from <c>/sys/class/power_supply</c>.</summary>
public sealed class LinuxBatteryReader : IBatteryReader
{
    private const string PowerSupplyPath = "/sys/class/power_supply";

    public string PlatformId => "Linux (/sys/class/power_supply)";

    public BatteryStatus Read()
    {
        try
        {
            if (!Directory.Exists(PowerSupplyPath))
                return BatteryStatus.Unknown;

            string? batteryDir = Directory.GetDirectories(PowerSupplyPath, "BAT*").FirstOrDefault();
            if (batteryDir is null)
                return BatteryStatus.Unknown;

            string capacityFile = Path.Combine(batteryDir, "capacity");
            if (!File.Exists(capacityFile))
                return BatteryStatus.Unknown;

            if (!int.TryParse(File.ReadAllText(capacityFile).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int percent))
                return BatteryStatus.Unknown;

            percent = Math.Clamp(percent, 0, 100);

            string stateFile = Path.Combine(batteryDir, "status");
            string state = File.Exists(stateFile) ? File.ReadAllText(stateFile).Trim() : string.Empty;
            bool charging = state.Equals("Charging", StringComparison.OrdinalIgnoreCase)
                || state.Equals("Full", StringComparison.OrdinalIgnoreCase);

            bool onAc = Directory.GetDirectories(PowerSupplyPath, "AC*")
                .Any(dir => ReadInt(Path.Combine(dir, "online")) == 1);

            return new BatteryStatus(
                percent,
                hasBattery: true,
                isCharging: charging,
                source: onAc ? PowerSource.Ac : PowerSource.Battery
            );
        }
        catch
        {
            return BatteryStatus.Unknown;
        }
    }

    private static int? ReadInt(string path)
    {
        try
        {
            return File.Exists(path)
                && int.TryParse(File.ReadAllText(path).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
                    ? value
                    : null;
        }
        catch
        {
            return null;
        }
    }
}
