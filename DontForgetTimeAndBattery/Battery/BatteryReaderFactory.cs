using System.Runtime.InteropServices;

namespace DontForgetTimeAndBattery.Battery;

/// <summary>Chooses the right battery reader for the current platform.</summary>
public static class BatteryReaderFactory
{
    public static IBatteryReader Create()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            return new WindowsBatteryReader();

        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            return new MacBatteryReader();

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            return new LinuxBatteryReader();

        return new UnsupportedBatteryReader();
    }
}

/// <summary>Fallback for platforms without battery support: reports nothing, so the overlay just shows the clock.</summary>
public sealed class UnsupportedBatteryReader : IBatteryReader
{
    public string PlatformId => "unsupported platform";

    public BatteryStatus Read() => BatteryStatus.Unknown;
}
