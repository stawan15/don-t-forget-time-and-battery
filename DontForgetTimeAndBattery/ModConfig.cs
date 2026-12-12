using StardewModdingAPI;

namespace DontForgetTimeAndBattery;

/// <summary>The mod settings, saved to <c>config.json</c> in the mod folder.</summary>
public sealed class ModConfig
{
    /// <summary>The screen corners the overlay can be anchored to.</summary>
    public static readonly string[] Positions =
    {
        "TopLeft", "TopCenter", "TopRight",
        "BottomLeft", "BottomCenter", "BottomRight"
    };

    /****
    ** Visibility
    ****/
    /// <summary>Whether the overlay is shown at all. Press <see cref="ToggleKey"/> to flip this in-game.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>The key that shows/hides the overlay.</summary>
    public SButton ToggleKey { get; set; } = SButton.F8;

    /****
    ** Content
    ****/
    /// <summary>Whether to show the real-world clock.</summary>
    public bool ShowTime { get; set; } = true;

    /// <summary>Whether to use a 24-hour clock (true) or 12-hour clock with AM/PM (false).</summary>
    public bool Use24HourClock { get; set; } = true;

    /// <summary>Whether to include seconds in the clock.</summary>
    public bool ShowSeconds { get; set; } = false;

    /// <summary>Whether to show the laptop battery percentage.</summary>
    public bool ShowBattery { get; set; } = true;

    /// <summary>Whether to draw a small battery icon next to the percentage.</summary>
    public bool ShowBatteryIcon { get; set; } = true;

    /// <summary>On a desktop (no battery), show "AC" instead of hiding the battery entirely. Turn off to hide it.</summary>
    public bool ShowAcWhenNoBattery { get; set; } = true;

    /****
    ** Layout
    ****/
    /// <summary>Which screen corner to anchor the overlay to. One of <see cref="Positions"/>.</summary>
    public string Position { get; set; } = "TopLeft";

    /// <summary>Horizontal distance from the screen edge (or from the centre for centred positions), in UI pixels.</summary>
    public int OffsetX { get; set; } = 16;

    /// <summary>Vertical distance from the screen edge, in UI pixels.</summary>
    public int OffsetY { get; set; } = 16;

    /// <summary>Text and icon size multiplier.</summary>
    public float Scale { get; set; } = 1f;

    /// <summary>Opacity of the dark box behind the text (0 = no box, 1 = solid black).</summary>
    public float BackgroundOpacity { get; set; } = 0.45f;

    /// <summary>Text colour as a hex string, e.g. "#FFFFFF".</summary>
    public string TextColor { get; set; } = "#FFFFFF";

    /****
    ** Battery
    ****/
    /// <summary>Battery percentage at or below which the battery bar turns red.</summary>
    public int LowBatteryThreshold { get; set; } = 20;

    /// <summary>How often to re-read the battery level, in seconds.</summary>
    public int BatteryRefreshSeconds { get; set; } = 30;
}
