using System;

namespace DontForgetTimeAndBattery.Overlay.Modules;

/// <summary>Tracks real play time and surfaces a 20-second break reminder every N minutes.</summary>
public sealed class BreakReminderTracker
{
    /// <summary>How long the break reminder banner stays visible once triggered.</summary>
    public const double DisplayDurationSeconds = 20.0;

    private double _elapsedSinceLastBreak;
    private double _visibleRemaining;

    /// <summary>Whether the teacup + "stretch" reminder should currently be displayed.</summary>
    public bool IsReminderVisible => this._visibleRemaining > 0.0;

    /// <summary>Advance timers using real elapsed frame delta seconds.</summary>
    public void Update(double deltaSeconds, int intervalMinutes)
    {
        if (intervalMinutes <= 0)
        {
            this.Reset();
            return;
        }

        if (deltaSeconds <= 0.0)
            return;

        // Clamp large frame stalls (e.g. alt-tab / OS sleep) to avoid immediate surprise triggers on resume.
        double clampedDelta = Math.Min(deltaSeconds, 5.0);

        if (this._visibleRemaining > 0.0)
        {
            this._visibleRemaining = Math.Max(0.0, this._visibleRemaining - clampedDelta);
            return;
        }

        this._elapsedSinceLastBreak += clampedDelta;
        double intervalSeconds = intervalMinutes * 60.0;
        if (this._elapsedSinceLastBreak >= intervalSeconds)
        {
            this._elapsedSinceLastBreak = 0.0;
            this._visibleRemaining = DisplayDurationSeconds;
        }
    }

    /// <summary>Clear elapsed time and hide any active reminder.</summary>
    public void Reset()
    {
        this._elapsedSinceLastBreak = 0.0;
        this._visibleRemaining = 0.0;
    }
}
