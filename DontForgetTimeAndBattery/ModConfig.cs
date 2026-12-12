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

    /// <summary>Supported visual themes for the HUD frame.</summary>
    public static readonly string[] Themes =
    {
        "WoodenSign", "PaperNote", "GlassCard", "Vanilla", "HighContrast", "None"
    };

    /// <summary>Supported battery indicator styles.</summary>
    public static readonly string[] BatteryStyles =
    {
        "Segments", "Bar", "Donut", "Text"
    };

    /// <summary>Supported entrance/exit animation styles.</summary>
    public static readonly string[] Animations =
    {
        "None", "Fade", "Slide"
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

    /// <summary>Opacity of the dark box behind the text (0 = no box, 1 = solid).</summary>
    public float BackgroundOpacity { get; set; } = 0.45f;

    /// <summary>Text colour as a hex string, e.g. "#FFFFFF".</summary>
    public string TextColor { get; set; } = "#FFFFFF";

    /****
    ** Battery
    ****/
    /// <summary>Battery percentage at or below which the battery indicator turns red and displays a LOW tag.</summary>
    public int LowBatteryThreshold { get; set; } = 20;

    /// <summary>How often to re-read the battery level, in seconds.</summary>
    public int BatteryRefreshSeconds { get; set; } = 30;

    /****
    ** Appearance (1.1.0)
    ****/
    /// <summary>Visual frame theme. One of <see cref="Themes"/>.</summary>
    public string Theme { get; set; } = "WoodenSign";

    /// <summary>Accent hex colour used for decorative trim, hands, and countdown progress.</summary>
    public string AccentColor { get; set; } = "#E8B45A";

    /// <summary>Whether to show a sunrise/sun/sunset/moon icon next to the clock based on real time.</summary>
    public bool ShowDayPhaseIcon { get; set; } = true;

    /// <summary>Whether to show a mini 20 px analog clock face with live hour and minute hands.</summary>
    public bool ShowAnalogClock { get; set; } = false;

    /// <summary>Battery visual style. One of <see cref="BatteryStyles"/>.</summary>
    public string BatteryStyle { get; set; } = "Bar";

    /// <summary>Entrance/exit animation when toggling visibility. One of <see cref="Animations"/>.</summary>
    public string Animation { get; set; } = "None";

    /// <summary>Whether to show a small seasonal icon (sakura/sun/leaf/snowflake) matching the in-game season.</summary>
    public bool SeasonalAccent { get; set; } = false;

    /****
    ** Helpers (1.1.0)
    ****/
    /// <summary>Target bedtime in 24-hour "HH:mm" format (e.g. "23:30"). Empty disables the countdown.</summary>
    public string Bedtime { get; set; } = "";

    /// <summary>Whether to display the bedtime countdown when <see cref="Bedtime"/> is set.</summary>
    public bool ShowBedtimeCountdown { get; set; } = false;

    /// <summary>Show a 20-second break reminder every N minutes of real play time (0 disables).</summary>
    public int BreakIntervalMinutes { get; set; } = 0;

    /// <summary>Whether to show a second timezone clock row below the main HUD.</summary>
    public bool ShowSecondClock { get; set; } = false;

    /// <summary>Short label for the second timezone clock (e.g. "BKK", "UTC").</summary>
    public string SecondClockLabel { get; set; } = "BKK";

    /// <summary>UTC offset in hours for the second timezone clock (supports half-hour steps, e.g. 5.5).</summary>
    public float SecondClockOffsetHours { get; set; } = 0f;

    /****
    ** Advanced (1.1.0)
    ****/
    /// <summary>Optional relative path to a custom 9-slice frame PNG inside the mod folder (e.g. "assets/frame.png").</summary>
    public string CustomFrameTexture { get; set; } = "";

    /// <summary>9-slice corner margin in pixels for <see cref="CustomFrameTexture"/>.</summary>
    public int FrameMargins { get; set; } = 8;
}
