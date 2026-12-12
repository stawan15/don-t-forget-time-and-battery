namespace DontForgetTimeAndBattery.Battery;

/// <summary>Reads the current battery state from the operating system.</summary>
public interface IBatteryReader
{
    /// <summary>A short human-readable name for the data source, shown in the SMAPI log.</summary>
    string PlatformId { get; }

    /// <summary>Read the current battery state. May block briefly (macOS starts a helper process).</summary>
    BatteryStatus Read();
}
