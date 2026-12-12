using System;
using System.Globalization;

namespace DontForgetTimeAndBattery.Overlay.Modules;

/// <summary>Pure real-world day-phase, season fallback, and second-timezone clock helpers.</summary>
public static class DayPhaseCalculator
{
    /// <summary>Determine the visual day phase from a 24-hour local hour (0–23).</summary>
    public static DayPhase GetDayPhase(int hour)
    {
        int h = ((hour % 24) + 24) % 24;
        if (h >= 5 && h <= 7)
            return DayPhase.Sunrise;
        if (h >= 8 && h <= 16)
            return DayPhase.Day;
        if (h >= 17 && h <= 19)
            return DayPhase.Sunset;
        return DayPhase.Night;
    }

    /// <summary>True during night hours (20:00–04:59).</summary>
    public static bool IsNight(DayPhase phase) => phase == DayPhase.Night;

    /// <summary>Resolve an in-game Stardew Valley season name, falling back to the real-world calendar month.</summary>
    public static SeasonKind ResolveSeason(string? inGameSeason, int fallbackMonth)
    {
        if (!string.IsNullOrWhiteSpace(inGameSeason))
        {
            ReadOnlySpan<char> span = inGameSeason.AsSpan().Trim();
            if (span.Equals("spring", StringComparison.OrdinalIgnoreCase))
                return SeasonKind.Spring;
            if (span.Equals("summer", StringComparison.OrdinalIgnoreCase))
                return SeasonKind.Summer;
            if (span.Equals("fall", StringComparison.OrdinalIgnoreCase) || span.Equals("autumn", StringComparison.OrdinalIgnoreCase))
                return SeasonKind.Fall;
            if (span.Equals("winter", StringComparison.OrdinalIgnoreCase))
                return SeasonKind.Winter;
        }

        return fallbackMonth switch
        {
            3 or 4 or 5 => SeasonKind.Spring,
            6 or 7 or 8 => SeasonKind.Summer,
            9 or 10 or 11 => SeasonKind.Fall,
            _ => SeasonKind.Winter
        };
    }

    /// <summary>
    /// Format a second timezone clock row using <see cref="DateTimeOffset.ToOffset"/> (never manual DST math).
    /// </summary>
    public static string FormatSecondClock(
        DateTimeOffset now,
        float offsetHours,
        string? label,
        bool use24Hour,
        bool showSeconds)
    {
        double clampedMinutes = Math.Clamp(Math.Round(offsetHours * 60.0), -14.0 * 60.0, 14.0 * 60.0);
        DateTimeOffset target = now.ToOffset(TimeSpan.FromMinutes(clampedMinutes));

        string format = use24Hour
            ? (showSeconds ? "HH:mm:ss" : "HH:mm")
            : (showSeconds ? "h:mm:ss tt" : "h:mm tt");

        string timeStr = target.ToString(format, CultureInfo.InvariantCulture);
        string cleanLabel = string.IsNullOrWhiteSpace(label) ? string.Empty : label.Trim();
        return cleanLabel.Length > 0 ? $"{cleanLabel} {timeStr}" : timeStr;
    }
}
