using System.Runtime.InteropServices;

namespace DontForgetTimeAndBattery.Battery;

/// <summary>Reads the battery state on Windows via <c>GetSystemPowerStatus</c>.</summary>
public sealed class WindowsBatteryReader : IBatteryReader
{
    public string PlatformId => "Windows (GetSystemPowerStatus)";

    public BatteryStatus Read()
    {
        if (!GetSystemPowerStatus(out SystemPowerStatus status))
            return BatteryStatus.Unknown;

        // BatteryFlag: 128 = no system battery, 255 = unknown.
        bool hasBattery = status.BatteryFlag != 255 && (status.BatteryFlag & 128) == 0;

        int? percent = status.BatteryLifePercent <= 100 ? status.BatteryLifePercent : null;

        bool charging = (status.BatteryFlag & 8) != 0; // 8 = charging
        bool critical = (status.BatteryFlag & 4) != 0; // 4 = critical (still useful context, not used yet)

        PowerSource source = status.ACLineStatus switch
        {
            0 => PowerSource.Battery,
            1 => PowerSource.Ac,
            _ => PowerSource.Unknown
        };

        // A critical battery is never charging, even if the flag combination looks odd.
        if (critical && percent is <= 5)
            charging = false;

        return new BatteryStatus(percent, hasBattery, charging, source);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SystemPowerStatus
    {
        public byte ACLineStatus;
        public byte BatteryFlag;
        public byte BatteryLifePercent;
        public byte SystemStatusFlag;
        public uint BatteryLifeTime;
        public uint BatteryFullLifeTime;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemPowerStatus(out SystemPowerStatus status);
}
