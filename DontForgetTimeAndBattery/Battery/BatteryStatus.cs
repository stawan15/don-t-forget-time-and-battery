namespace DontForgetTimeAndBattery.Battery;

/// <summary>Where the device is currently getting its power from.</summary>
public enum PowerSource
{
    /// <summary>The source couldn't be determined.</summary>
    Unknown,

    /// <summary>Running on battery.</summary>
    Battery,

    /// <summary>Plugged into a wall outlet.</summary>
    Ac
}

/// <summary>An immutable snapshot of the laptop battery state.</summary>
public sealed class BatteryStatus
{
    /// <summary>Used before the first read completes.</summary>
    public static BatteryStatus Unknown { get; } = new(percent: null, hasBattery: false, isCharging: false, source: PowerSource.Unknown, isKnown: false);

    /// <summary>The battery charge in percent (0-100), or <c>null</c> if the OS didn't report it.</summary>
    public int? Percent { get; }

    /// <summary>Whether the device has a battery at all (false on most desktops).</summary>
    public bool HasBattery { get; }

    /// <summary>Whether the battery is currently charging.</summary>
    public bool IsCharging { get; }

    /// <summary>Whether the device is running on battery or wall power.</summary>
    public PowerSource Source { get; }

    /// <summary>Whether the OS has actually been queried yet.</summary>
    public bool IsKnown { get; }

    public BatteryStatus(int? percent, bool hasBattery, bool isCharging, PowerSource source, bool isKnown = true)
    {
        this.Percent = percent;
        this.HasBattery = hasBattery;
        this.IsCharging = isCharging;
        this.Source = source;
        this.IsKnown = isKnown;
    }
}
