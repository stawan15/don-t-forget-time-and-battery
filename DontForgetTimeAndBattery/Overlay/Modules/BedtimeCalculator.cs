using System;
using System.Globalization;

namespace DontForgetTimeAndBattery.Overlay.Modules;

/// <summary>Computed bedtime countdown state for a single moment in time.</summary>
public readonly struct BedtimeSnapshot
{
    public bool IsActive { get; }
    public bool IsPastOrNow { get; }
    public TimeSpan Remaining { get; }
    public BedtimeUrgency Urgency { get; }

    /// <summary>Remaining fraction (1.0 when >= 2 hours left, draining smoothly to 0.0 at bedtime).</summary>
    public float BarFraction { get; }

    public BedtimeSnapshot(bool isActive, bool isPastOrNow, TimeSpan remaining, BedtimeUrgency urgency, float barFraction)
    {
        this.IsActive = isActive;
        this.IsPastOrNow = isPastOrNow;
        this.Remaining = remaining;
        this.Urgency = urgency;
        this.BarFraction = barFraction;
    }

    public static readonly BedtimeSnapshot Inactive = new(false, false, TimeSpan.Zero, BedtimeUrgency.Normal, 0f);
}

/// <summary>Midnight-safe bedtime parsing and countdown calculation.</summary>
public static class BedtimeCalculator
{
    /// <summary>Window (in minutes) after bedtime during which the overlay displays "Bedtime!" before rolling to tomorrow.</summary>
    public const int PastGraceMinutes = 60;

    /// <summary>Window (in minutes) represented by the full bedtime countdown progress bar.</summary>
    public const double ProgressWindowMinutes = 120.0;

    /// <summary>Parse a 24-hour "HH:mm" or "H:mm" bedtime string. Returns false for empty or malformed values.</summary>
    public static bool TryParseBedtime(string? raw, out TimeSpan bedtime)
    {
        bedtime = TimeSpan.Zero;
        if (string.IsNullOrWhiteSpace(raw))
            return false;

        ReadOnlySpan<char> span = raw.AsSpan().Trim();
        int colonIndex = span.IndexOf(':');
        if (colonIndex <= 0 || colonIndex >= span.Length - 1)
            return false;

        ReadOnlySpan<char> hourSpan = span[..colonIndex];
        ReadOnlySpan<char> minSpan = span[(colonIndex + 1)..];
        if (hourSpan.Length > 2 || minSpan.Length != 2)
            return false;

        if (!int.TryParse(hourSpan, NumberStyles.None, CultureInfo.InvariantCulture, out int hour)
            || !int.TryParse(minSpan, NumberStyles.None, CultureInfo.InvariantCulture, out int minute))
            return false;

        if (hour < 0 || hour > 23 || minute < 0 || minute > 59)
            return false;

        bedtime = new TimeSpan(hour, minute, 0);
        return true;
    }

    /// <summary>
    /// Compute remaining time until <paramref name="bedtime"/> from <paramref name="nowTimeOfDay"/>.
    /// Handles midnight rollover safely (e.g. 23:50 -> 00:10 yields 0:20 remaining, never negative).
    /// </summary>
    public static BedtimeSnapshot Compute(TimeSpan nowTimeOfDay, TimeSpan bedtime)
    {
        TimeSpan day = TimeSpan.FromHours(24);
        TimeSpan normalizedNow = TimeSpan.FromTicks(((nowTimeOfDay.Ticks % day.Ticks) + day.Ticks) % day.Ticks);
        TimeSpan normalizedBed = TimeSpan.FromTicks(((bedtime.Ticks % day.Ticks) + day.Ticks) % day.Ticks);

        TimeSpan remaining = normalizedBed - normalizedNow;
        if (remaining < TimeSpan.Zero)
            remaining += day;

        // If we are right at bedtime (00:00 remaining) or within the past-bedtime grace window (e.g. 23:35 for 23:30),
        // treat it as bedtime rather than jumping immediately to 23:55.
        TimeSpan elapsedSinceBedtime = day - remaining;
        if (remaining == TimeSpan.Zero || elapsedSinceBedtime <= TimeSpan.FromMinutes(PastGraceMinutes))
        {
            return new BedtimeSnapshot(
                isActive: true,
                isPastOrNow: true,
                remaining: TimeSpan.Zero,
                urgency: BedtimeUrgency.Critical,
                barFraction: 0f
            );
        }

        double totalMinutes = remaining.TotalMinutes;
        BedtimeUrgency urgency = totalMinutes < 10.0
            ? BedtimeUrgency.Critical
            : totalMinutes < 30.0
                ? BedtimeUrgency.Warning
                : BedtimeUrgency.Normal;

        float barFraction = (float)Math.Clamp(totalMinutes / ProgressWindowMinutes, 0.0, 1.0);
        return new BedtimeSnapshot(
            isActive: true,
            isPastOrNow: false,
            remaining: remaining,
            urgency: urgency,
            barFraction: barFraction
        );
    }

    /// <summary>Format the countdown text (e.g. "1:20", "0:20", or "Bedtime!").</summary>
    public static string FormatLabel(BedtimeSnapshot snapshot)
    {
        if (!snapshot.IsActive)
            return string.Empty;

        if (snapshot.IsPastOrNow)
            return "Bedtime!";

        int roundedMinutes = (int)Math.Ceiling(snapshot.Remaining.TotalMinutes);
        if (roundedMinutes <= 0)
            return "Bedtime!";

        int hours = roundedMinutes / 60;
        int minutes = roundedMinutes % 60;
        return $"{hours}:{minutes:00}";
    }
}
