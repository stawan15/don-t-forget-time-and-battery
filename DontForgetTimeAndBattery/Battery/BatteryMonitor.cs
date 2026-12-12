using System;
using System.Threading;
using System.Threading.Tasks;

namespace DontForgetTimeAndBattery.Battery;

/// <summary>Reads the battery on a background thread and caches the result, so the render loop never blocks.</summary>
public sealed class BatteryMonitor
{
    private readonly IBatteryReader _reader;
    private readonly Action<string> _logWarning;

    private volatile BatteryStatus _current = BatteryStatus.Unknown;
    private DateTime _nextRefreshUtc = DateTime.MinValue;
    private int _refreshing;

    public BatteryMonitor(IBatteryReader reader, Action<string> logWarning)
    {
        this._reader = reader;
        this._logWarning = logWarning;
    }

    /// <summary>Human-readable name of the data source (for the log).</summary>
    public string PlatformId => this._reader.PlatformId;

    /// <summary>The most recent battery state.</summary>
    public BatteryStatus Current => this._current;

    /// <summary>Trigger a read if the refresh interval has elapsed. Safe to call every tick.</summary>
    /// <param name="refreshSeconds">How often to re-read the battery.</param>
    public void Tick(int refreshSeconds)
    {
        DateTime now = DateTime.UtcNow;
        if (now < this._nextRefreshUtc)
            return;

        int interval = Math.Clamp(refreshSeconds, 5, 300);
        this._nextRefreshUtc = now.AddSeconds(interval);

        // Skip if a previous read is still running.
        if (Interlocked.CompareExchange(ref this._refreshing, 1, 0) != 0)
            return;

        Task.Run(() =>
        {
            try
            {
                this._current = this._reader.Read();
            }
            catch (Exception ex)
            {
                this._logWarning($"Couldn't read the battery level: {ex.Message}");
            }
            finally
            {
                Interlocked.Exchange(ref this._refreshing, 0);
            }
        });
    }
}
