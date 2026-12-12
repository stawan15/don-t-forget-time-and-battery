using System;
using DontForgetTimeAndBattery.Battery;

namespace DontForgetTimeAndBattery.Overlay.Modules;

/// <summary>Pure battery state and segment calculations shared across battery indicator styles.</summary>
public static class BatteryVisualHelper
{
    /// <summary>Number of cells drawn by the segmented battery indicator.</summary>
    public const int SegmentCount = 4;

    /// <summary>
    /// Map a 0–100 percentage to 0–4 filled segments, matching exact quartile boundaries:
    /// 0% -> 0, 25% -> 1, 50% -> 2, 75% -> 3, 100% -> 4.
    /// </summary>
    public static int GetFilledSegmentCount(int percent)
    {
        int clamped = Math.Clamp(percent, 0, 100);
        if (clamped == 0)
            return 0;

        return Math.Min(SegmentCount, (clamped + 24) / 25);
    }

    /// <summary>Check whether the battery is currently in the low-battery warning state.</summary>
    public static bool IsLowBattery(BatteryStatus battery, int lowThreshold)
    {
        int clampedThreshold = Math.Clamp(lowThreshold, 0, 100);
        return battery.IsKnown
            && battery.HasBattery
            && !battery.IsCharging
            && battery.Percent is int percent
            && percent <= clampedThreshold;
    }

    /// <summary>Compute a gentle 0.68–1.00 breathing pulse multiplier for charging or low-battery emphasis.</summary>
    public static float GetPulseFactor(float elapsedSeconds, bool active, float speedRadiansPerSecond = 3.8f)
    {
        if (!active)
            return 1f;

        float wave = 0.5f + 0.5f * MathF.Sin(elapsedSeconds * speedRadiansPerSecond);
        return 0.68f + 0.32f * wave;
    }
}
