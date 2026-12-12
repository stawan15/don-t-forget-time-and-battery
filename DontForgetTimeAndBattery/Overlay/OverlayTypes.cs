using System;
using System.Globalization;
using Microsoft.Xna.Framework;

namespace DontForgetTimeAndBattery.Overlay;

/// <summary>Built-in frame themes for the overlay.</summary>
public enum OverlayThemeKind
{
    None,
    WoodenSign,
    PaperNote,
    GlassCard,
    Vanilla,
    HighContrast
}

/// <summary>Visual representations for the battery indicator.</summary>
public enum BatteryStyleKind
{
    Bar,
    Segments,
    Donut,
    Text
}

/// <summary>Entrance/exit transition styles.</summary>
public enum OverlayAnimationKind
{
    None,
    Fade,
    Slide
}

/// <summary>Real-world time-of-day phases for the day-phase icon.</summary>
public enum DayPhase
{
    Sunrise,
    Day,
    Sunset,
    Night
}

/// <summary>In-game (or real calendar fallback) season for seasonal tinting and accents.</summary>
public enum SeasonKind
{
    Spring,
    Summer,
    Fall,
    Winter
}

/// <summary>Urgency level for the bedtime countdown.</summary>
public enum BedtimeUrgency
{
    Normal,
    Warning,
    Critical
}

/// <summary>Extra inset padding (in scaled UI pixels) requested by a frame theme.</summary>
public readonly struct OverlayFrameInsets
{
    public int Left { get; }
    public int Top { get; }
    public int Right { get; }
    public int Bottom { get; }

    public OverlayFrameInsets(int left, int top, int right, int bottom)
    {
        this.Left = left;
        this.Top = top;
        this.Right = right;
        this.Bottom = bottom;
    }

    public static readonly OverlayFrameInsets Zero = new(0, 0, 0, 0);
}

/// <summary>Immutable per-draw visual context passed into theme renderers (value type, zero allocation).</summary>
public readonly struct ThemeState
{
    public bool IsNight { get; }
    public SeasonKind Season { get; }
    public bool IsCharging { get; }
    public bool IsLowBattery { get; }
    public Color AccentColor { get; }
    public float BackgroundOpacity { get; }
    public float MasterOpacity { get; }
    public float Scale { get; }
    public float ElapsedSeconds { get; }

    public ThemeState(
        bool isNight,
        SeasonKind season,
        bool isCharging,
        bool isLowBattery,
        Color accentColor,
        float backgroundOpacity,
        float masterOpacity,
        float scale,
        float elapsedSeconds)
    {
        this.IsNight = isNight;
        this.Season = season;
        this.IsCharging = isCharging;
        this.IsLowBattery = isLowBattery;
        this.AccentColor = accentColor;
        this.BackgroundOpacity = backgroundOpacity;
        this.MasterOpacity = masterOpacity;
        this.Scale = scale;
        this.ElapsedSeconds = elapsedSeconds;
    }
}

/// <summary>Safe config string resolvers and hex colour parsing helpers (never throw on invalid user input).</summary>
public static class OverlayConfigParser
{
    /// <summary>Parse a theme name; unknown values safely fall back to <see cref="OverlayThemeKind.WoodenSign"/>.</summary>
    public static OverlayThemeKind ParseTheme(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return OverlayThemeKind.WoodenSign;

        ReadOnlySpan<char> trimmed = value.AsSpan().Trim();
        if (trimmed.Equals("None", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("Flat", StringComparison.OrdinalIgnoreCase))
            return OverlayThemeKind.None;
        if (trimmed.Equals("WoodenSign", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("Wood", StringComparison.OrdinalIgnoreCase))
            return OverlayThemeKind.WoodenSign;
        if (trimmed.Equals("PaperNote", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("Paper", StringComparison.OrdinalIgnoreCase))
            return OverlayThemeKind.PaperNote;
        if (trimmed.Equals("GlassCard", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("Glass", StringComparison.OrdinalIgnoreCase))
            return OverlayThemeKind.GlassCard;
        if (trimmed.Equals("Vanilla", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("VanillaHud", StringComparison.OrdinalIgnoreCase))
            return OverlayThemeKind.Vanilla;
        if (trimmed.Equals("HighContrast", StringComparison.OrdinalIgnoreCase))
            return OverlayThemeKind.HighContrast;

        return OverlayThemeKind.WoodenSign;
    }

    /// <summary>Parse a battery style name; unknown values safely fall back to <see cref="BatteryStyleKind.Segments"/>.</summary>
    public static BatteryStyleKind ParseBatteryStyle(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return BatteryStyleKind.Segments;

        ReadOnlySpan<char> trimmed = value.AsSpan().Trim();
        if (trimmed.Equals("Bar", StringComparison.OrdinalIgnoreCase))
            return BatteryStyleKind.Bar;
        if (trimmed.Equals("Segments", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("Segmented", StringComparison.OrdinalIgnoreCase))
            return BatteryStyleKind.Segments;
        if (trimmed.Equals("Donut", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("Ring", StringComparison.OrdinalIgnoreCase))
            return BatteryStyleKind.Donut;
        if (trimmed.Equals("Text", StringComparison.OrdinalIgnoreCase))
            return BatteryStyleKind.Text;

        return BatteryStyleKind.Segments;
    }

    /// <summary>Parse an animation name; unknown values safely fall back to <see cref="OverlayAnimationKind.None"/>.</summary>
    public static OverlayAnimationKind ParseAnimation(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return OverlayAnimationKind.None;

        ReadOnlySpan<char> trimmed = value.AsSpan().Trim();
        if (trimmed.Equals("Fade", StringComparison.OrdinalIgnoreCase))
            return OverlayAnimationKind.Fade;
        if (trimmed.Equals("Slide", StringComparison.OrdinalIgnoreCase))
            return OverlayAnimationKind.Slide;

        return OverlayAnimationKind.None;
    }

    /// <summary>Try parsing a 6-digit hex RGB colour (with optional leading '#').</summary>
    public static bool TryParseHexRgb(string? hex, out byte r, out byte g, out byte b)
    {
        r = g = b = 0;
        if (string.IsNullOrWhiteSpace(hex))
            return false;

        ReadOnlySpan<char> span = hex.AsSpan().Trim();
        if (span.Length > 0 && span[0] == '#')
            span = span[1..];

        if (span.Length != 6 || !int.TryParse(span, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int rgb))
            return false;

        r = (byte)((rgb >> 16) & 0xFF);
        g = (byte)((rgb >> 8) & 0xFF);
        b = (byte)(rgb & 0xFF);
        return true;
    }

    /// <summary>Parse a hex colour string into an XNA <see cref="Color"/>, returning <paramref name="fallback"/> if invalid.</summary>
    public static Color ParseColor(string? hex, Color fallback)
    {
        return TryParseHexRgb(hex, out byte r, out byte g, out byte b)
            ? new Color(r, g, b)
            : fallback;
    }

    /// <summary>Check whether a configured text colour is effectively the default pure white "#FFFFFF".</summary>
    public static bool IsDefaultWhite(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
            return true;

        return TryParseHexRgb(hex, out byte r, out byte g, out byte b)
            && r == 255 && g == 255 && b == 255;
    }
}
