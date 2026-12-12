using System;
using System.Globalization;
using DontForgetTimeAndBattery.Battery;
using DontForgetTimeAndBattery.Overlay;
using DontForgetTimeAndBattery.Overlay.Modules;
using DontForgetTimeAndBattery.Overlay.Themes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;

namespace DontForgetTimeAndBattery;

/// <summary>
/// Renders the real-world clock, battery indicator, theme frame, and optional helper modules on the HUD.
/// Uses cached textures and per-second string/measurement caching so steady-state frames perform zero allocations.
/// </summary>
public sealed class HudRenderer : IDisposable
{
    private static readonly Color ChargingColor = new(120, 220, 120);
    private static readonly Color LowBatteryColor = new(235, 85, 75);
    private static readonly Color WarningAmberColor = new(240, 173, 78);
    private static readonly Color DefaultAccentColor = new(232, 180, 90);
    private const string BreakLabelText = "stretch";
    private const string LowTagLiteral = "LOW";

    private readonly TextureCache _textures = new();
    private readonly OverlayAnimator _animator = new();
    private readonly BreakReminderTracker _breakReminder = new();

    private IModHelper? _modHelper;
    private Action<string>? _logWarn;
    private float _elapsedSeconds;

    // Custom 9-slice frame cache
    private string? _cachedCustomFramePath;
    private Texture2D? _customFrameTexture;
    private bool _customFrameLoadAttempted;

    // Parsed colour & bedtime cache
    private string? _cachedTextColorHex;
    private Color _cachedUserTextColor = Color.White;
    private string? _cachedAccentColorHex;
    private Color _cachedAccentColor = DefaultAccentColor;
    private string? _cachedBedtimeRaw;
    private bool _hasParsedBedtime;
    private TimeSpan _parsedBedtime;

    // Per-second string & measurement cache (zero per-frame allocations)
    private long _lastCacheSecond = long.MinValue;
    private SpriteFont? _cachedFont;
    private float _cachedScale = -1f;
    private bool _cachedShowTime;
    private bool _cachedUse24Hour;
    private bool _cachedShowSeconds;
    private bool _cachedShowBattery;
    private bool _cachedShowAc;
    private bool _cachedBatKnown;
    private bool _cachedBatHasBattery;
    private int _cachedBatPercent = -1;
    private bool _cachedBatCharging;
    private int _cachedLowThreshold = -1;
    private bool _cachedShowBedtime;
    private string? _cachedBedtimeKey;
    private bool _cachedShowSecondClock;
    private string? _cachedSecondLabel;
    private float _cachedSecondOffset = float.NaN;

    private string _timeText = string.Empty;
    private Vector2 _timeSize;
    private string _batteryText = string.Empty;
    private Vector2 _batterySize;
    private bool _isLowBattery;
    private Vector2 _lowTagSize;
    private BedtimeSnapshot _bedtimeSnapshot = BedtimeSnapshot.Inactive;
    private string _bedtimeText = string.Empty;
    private Vector2 _bedtimeSize;
    private string _secondClockText = string.Empty;
    private Vector2 _secondClockSize;
    private Vector2 _breakTextSize;

    /// <summary>True when the overlay (or its fade/slide exit transition) should draw this frame.</summary>
    public bool ShouldDraw => this._animator.ShouldDraw;

    /// <summary>Attach optional SMAPI helper and logger for loading custom 9-slice frame PNGs.</summary>
    public void Initialize(IModHelper helper, Action<string> logWarn)
    {
        this._modHelper = helper;
        this._logWarn = logWarn;
    }

    /// <summary>Advance animation, pulse clock, and break reminder timers from <c>GameLoop.UpdateTicked</c>.</summary>
    public void Update(float deltaSeconds, ModConfig config, bool isWorldReady)
    {
        if (deltaSeconds < 0f)
            deltaSeconds = 0f;

        this._elapsedSeconds += deltaSeconds;

        OverlayAnimationKind anim = OverlayConfigParser.ParseAnimation(config.Animation);
        this._animator.Update(deltaSeconds, isWorldReady && config.Enabled, anim);

        if (isWorldReady)
            this._breakReminder.Update(deltaSeconds, config.BreakIntervalMinutes);
    }

    /// <summary>Reset per-session state and release GPU textures when returning to the title screen.</summary>
    public void ResetForTitle()
    {
        this._breakReminder.Reset();
        this._animator.Snap(false);
        this._textures.Dispose();
        this._cachedCustomFramePath = null;
        this._customFrameTexture = null;
        this._customFrameLoadAttempted = false;
    }

    /// <summary>Draw the overlay. Must be called on the main thread with an open sprite batch.</summary>
    public void Draw(SpriteBatch batch, ModConfig config, BatteryStatus battery)
    {
        if (!this._animator.ShouldDraw)
            return;

        // Game1.uiViewport uses xTile's Rectangle type (not Microsoft.Xna.Framework.Rectangle).
        int viewportWidth = Game1.uiViewport.Width;
        int viewportHeight = Game1.uiViewport.Height;
        if (viewportWidth <= 0 || viewportHeight <= 0)
            return;

        SpriteFont? font = Game1.smallFont;
        if (font is null)
            return;

        if (!this._textures.EnsureInitialized(Game1.graphics?.GraphicsDevice))
            return;

        float scale = Math.Clamp(config.Scale, 0.5f, 3f);
        DateTimeOffset nowOffset = DateTimeOffset.Now;
        DateTime now = nowOffset.LocalDateTime;

        this.RefreshCachedConfigValues(config);
        this.RefreshCachedStringsAndMeasurements(font, scale, config, battery, nowOffset, now);

        OverlayThemeKind themeKind = OverlayConfigParser.ParseTheme(config.Theme);
        IOverlayTheme theme = OverlayThemeRegistry.Get(themeKind);
        BatteryStyleKind batteryStyle = OverlayConfigParser.ParseBatteryStyle(config.BatteryStyle);
        OverlayAnimationKind animKind = OverlayConfigParser.ParseAnimation(config.Animation);

        DayPhase dayPhase = DayPhaseCalculator.GetDayPhase(now.Hour);
        SeasonKind season = DayPhaseCalculator.ResolveSeason(Game1.currentSeason, now.Month);

        bool showBatteryIcon = config.ShowBattery
            && config.ShowBatteryIcon
            && batteryStyle != BatteryStyleKind.Text
            && battery.IsKnown
            && battery.HasBattery
            && battery.Percent.HasValue;

        Vector2 batteryIconSize = !showBatteryIcon
            ? Vector2.Zero
            : batteryStyle == BatteryStyleKind.Donut
                ? new Vector2(16f * scale, 16f * scale)
                : new Vector2(24f * scale, 12f * scale);

        Vector2 dayIconSize = config.ShowDayPhaseIcon
            ? new Vector2(16f * scale, 16f * scale)
            : Vector2.Zero;

        Vector2 analogClockSize = config.ShowAnalogClock
            ? new Vector2(20f * scale, 20f * scale)
            : Vector2.Zero;

        bool showBedtime = this._bedtimeSnapshot.IsActive && this._bedtimeText.Length > 0;
        Vector2 bedtimeIconSize = showBedtime ? new Vector2(12f * scale, 12f * scale) : Vector2.Zero;

        bool showBreak = this._breakReminder.IsReminderVisible;
        Vector2 breakIconSize = showBreak ? new Vector2(14f * scale, 12f * scale) : Vector2.Zero;

        Vector2 seasonalSize = config.SeasonalAccent ? new Vector2(12f * scale, 10f * scale) : Vector2.Zero;

        Texture2D? customFrame = this.ResolveCustomFrameTexture(config.CustomFrameTexture);
        OverlayFrameInsets frameInsets = customFrame is not null
            ? GetCustomFrameInsets(config.FrameMargins, scale)
            : theme.GetInsets(scale);

        OverlayLayout.ParseAnchor(config.Position, out _, out bool anchorBottom, out _);
        float animOffsetY = this._animator.GetVerticalOffset(scale, anchorBottom, animKind);

        OverlayLayoutInput layoutInput = new()
        {
            ViewportWidth = viewportWidth,
            ViewportHeight = viewportHeight,
            Position = config.Position,
            OffsetX = config.OffsetX,
            OffsetY = config.OffsetY,
            Scale = scale,
            AnimationOffsetY = animOffsetY,
            FrameInsets = frameInsets,
            DayPhaseIconSize = dayIconSize,
            AnalogClockSize = analogClockSize,
            TimeTextSize = this._timeText.Length > 0 ? this._timeSize : Vector2.Zero,
            BatteryIconSize = batteryIconSize,
            BatteryTextSize = this._batteryText.Length > 0 ? this._batterySize : Vector2.Zero,
            LowTagSize = (this._isLowBattery && config.ShowBattery) ? this._lowTagSize : Vector2.Zero,
            BedtimeIconSize = bedtimeIconSize,
            BedtimeTextSize = showBedtime ? this._bedtimeSize : Vector2.Zero,
            ShowBedtimeBar = showBedtime,
            SecondClockTextSize = this._secondClockText.Length > 0 ? this._secondClockSize : Vector2.Zero,
            BreakIconSize = breakIconSize,
            BreakTextSize = showBreak ? this._breakTextSize : Vector2.Zero,
            SeasonalAccentSize = seasonalSize
        };

        OverlayLayoutResult layout = OverlayLayout.Compute(in layoutInput);
        if (layout.IsEmpty)
            return;

        float opacity = this._animator.Opacity;
        ThemeState themeState = new(
            isNight: DayPhaseCalculator.IsNight(dayPhase),
            season: season,
            isCharging: battery.IsCharging,
            isLowBattery: this._isLowBattery,
            accentColor: this._cachedAccentColor,
            backgroundOpacity: Math.Clamp(config.BackgroundOpacity, 0f, 1f),
            masterOpacity: opacity,
            scale: scale,
            elapsedSeconds: this._elapsedSeconds
        );

        // 1. Frame background (custom PNG 9-slice if configured & loaded, otherwise active theme)
        if (customFrame is not null)
        {
            int scaledMargin = Math.Max(0, (int)MathF.Round(Math.Max(0, config.FrameMargins) * scale));
            PrimitiveDraw.DrawNineSlice(batch, customFrame, layout.FrameBox, scaledMargin, Color.White * opacity);
        }
        else
        {
            theme.DrawFrame(batch, layout.FrameBox, themeState, this._textures);
        }

        Color textColor = theme.ResolveTextColor(config.TextColor, this._cachedUserTextColor, themeState) * opacity;
        Color shadowColor = theme.ResolveShadowColor(themeState);
        Color iconOutline = theme.ResolveIconOutlineColor(themeState);
        Color iconWell = theme.ResolveIconWellColor(themeState);

        // 2. Mini analog clock
        if (layout.AnalogClockRect.Width > 0)
            PrimitiveDraw.DrawAnalogClock(batch, this._textures, layout.AnalogClockRect, now, this._cachedAccentColor, opacity);

        // 3. Day-phase icon
        if (layout.DayPhaseIconRect.Width > 0)
            batch.Draw(this._textures.GetDayPhaseTexture(dayPhase), layout.DayPhaseIconRect, Color.White * opacity);

        // 4. Real-world time text
        if (this._timeText.Length > 0)
            DrawShadowedText(batch, font, this._timeText, layout.TimeTextPos, textColor, shadowColor, scale);

        // 5. Battery icon (Bar / Segments / Donut) with charging bolt & pulse or low-battery pulse
        if (layout.BatteryIconRect.Width > 0 && battery.Percent is int percent)
        {
            float pulse = BatteryVisualHelper.GetPulseFactor(this._elapsedSeconds, battery.IsCharging || this._isLowBattery);
            Color baseFill = battery.IsCharging
                ? ChargingColor
                : this._isLowBattery
                    ? LowBatteryColor
                    : theme.ResolveTextColor(config.TextColor, this._cachedUserTextColor, themeState);
            Color fillColor = baseFill * pulse;

            if (batteryStyle == BatteryStyleKind.Donut)
            {
                PrimitiveDraw.DrawBatteryDonut(
                    batch, this._textures, layout.BatteryIconRect,
                    percent, battery.IsCharging, this._isLowBattery,
                    iconOutline * 0.30f, fillColor, opacity
                );
            }
            else
            {
                PrimitiveDraw.DrawBatteryBody(
                    batch, this._textures, layout.BatteryIconRect,
                    scale, percent, batteryStyle, battery.IsCharging, this._isLowBattery,
                    iconOutline, iconWell, fillColor, opacity
                );
            }
        }

        // 6. Battery text + non-colour LOW accessibility tag
        if (this._batteryText.Length > 0)
        {
            Color batTextColor = (batteryStyle == BatteryStyleKind.Text && this._isLowBattery)
                ? LowBatteryColor * opacity
                : (batteryStyle == BatteryStyleKind.Text && battery.IsCharging)
                    ? ChargingColor * opacity
                    : textColor;

            DrawShadowedText(batch, font, this._batteryText, layout.BatteryTextPos, batTextColor, shadowColor, scale);
        }

        if (this._isLowBattery && config.ShowBattery)
        {
            float lowPulse = BatteryVisualHelper.GetPulseFactor(this._elapsedSeconds, active: true, speedRadiansPerSecond: 5.0f);
            DrawShadowedText(batch, font, LowTagLiteral, layout.LowTagPos, LowBatteryColor * (lowPulse * opacity), shadowColor, scale);
        }

        // 7. Bedtime countdown (hourglass + label + urgency-coloured progress bar)
        if (showBedtime)
        {
            Color urgencyColor = this._bedtimeSnapshot.Urgency switch
            {
                BedtimeUrgency.Critical => LowBatteryColor,
                BedtimeUrgency.Warning => WarningAmberColor,
                _ => this._cachedAccentColor
            };

            if (layout.BedtimeIconRect.Width > 0)
                batch.Draw(this._textures.Hourglass, layout.BedtimeIconRect, Color.White * opacity);

            Color labelColor = this._bedtimeSnapshot.Urgency == BedtimeUrgency.Normal
                ? textColor
                : urgencyColor * opacity;
            DrawShadowedText(batch, font, this._bedtimeText, layout.BedtimeTextPos, labelColor, shadowColor, scale);

            if (layout.BedtimeBarRect.Width > 0 && layout.BedtimeBarRect.Height > 0)
            {
                batch.Draw(this._textures.Pixel, layout.BedtimeBarRect, iconWell * opacity);
                int fillW = (int)MathF.Round(layout.BedtimeBarRect.Width * this._bedtimeSnapshot.BarFraction);
                if (fillW > 0)
                {
                    Rectangle fillRect = new(layout.BedtimeBarRect.X, layout.BedtimeBarRect.Y, fillW, layout.BedtimeBarRect.Height);
                    batch.Draw(this._textures.Pixel, fillRect, urgencyColor * opacity);
                }
            }
        }

        // 8. Seasonal accent icon
        if (layout.SeasonalAccentRect.Width > 0)
            batch.Draw(this._textures.GetSeasonTexture(season), layout.SeasonalAccentRect, Color.White * opacity);

        // 9. Optional second timezone clock row
        if (this._secondClockText.Length > 0)
            DrawShadowedText(batch, font, this._secondClockText, layout.SecondClockTextPos, textColor * 0.90f, shadowColor, scale * 0.85f);

        // 10. Optional break reminder row (teacup + "stretch")
        if (showBreak)
        {
            float pulse = BatteryVisualHelper.GetPulseFactor(this._elapsedSeconds, active: true, speedRadiansPerSecond: 3.0f);
            if (layout.BreakIconRect.Width > 0)
                batch.Draw(this._textures.Teacup, layout.BreakIconRect, Color.White * (pulse * opacity));

            DrawShadowedText(batch, font, BreakLabelText, layout.BreakTextPos, this._cachedAccentColor * (pulse * opacity), shadowColor, scale * 0.90f);
        }
    }

    public void Dispose()
    {
        this._textures.Dispose();
    }

    /*********
    ** Caching helpers (allocation-free on steady-state frames)
    *********/
    private void RefreshCachedConfigValues(ModConfig config)
    {
        if (!string.Equals(this._cachedTextColorHex, config.TextColor, StringComparison.Ordinal))
        {
            this._cachedTextColorHex = config.TextColor;
            this._cachedUserTextColor = OverlayConfigParser.ParseColor(config.TextColor, Color.White);
        }

        if (!string.Equals(this._cachedAccentColorHex, config.AccentColor, StringComparison.Ordinal))
        {
            this._cachedAccentColorHex = config.AccentColor;
            this._cachedAccentColor = OverlayConfigParser.ParseColor(config.AccentColor, DefaultAccentColor);
        }

        if (!string.Equals(this._cachedBedtimeRaw, config.Bedtime, StringComparison.Ordinal))
        {
            this._cachedBedtimeRaw = config.Bedtime;
            this._hasParsedBedtime = BedtimeCalculator.TryParseBedtime(config.Bedtime, out this._parsedBedtime);
        }
    }

    private void RefreshCachedStringsAndMeasurements(
        SpriteFont font,
        float scale,
        ModConfig config,
        BatteryStatus battery,
        DateTimeOffset nowOffset,
        DateTime now)
    {
        long currentSecond = nowOffset.ToUnixTimeSeconds();
        int percentVal = battery.Percent ?? -1;

        bool unchanged = currentSecond == this._lastCacheSecond
            && ReferenceEquals(font, this._cachedFont)
            && MathF.Abs(scale - this._cachedScale) < 0.0001f
            && config.ShowTime == this._cachedShowTime
            && config.Use24HourClock == this._cachedUse24Hour
            && config.ShowSeconds == this._cachedShowSeconds
            && config.ShowBattery == this._cachedShowBattery
            && config.ShowAcWhenNoBattery == this._cachedShowAc
            && battery.IsKnown == this._cachedBatKnown
            && battery.HasBattery == this._cachedBatHasBattery
            && percentVal == this._cachedBatPercent
            && battery.IsCharging == this._cachedBatCharging
            && config.LowBatteryThreshold == this._cachedLowThreshold
            && config.ShowBedtimeCountdown == this._cachedShowBedtime
            && string.Equals(config.Bedtime, this._cachedBedtimeKey, StringComparison.Ordinal)
            && config.ShowSecondClock == this._cachedShowSecondClock
            && string.Equals(config.SecondClockLabel, this._cachedSecondLabel, StringComparison.Ordinal)
            && MathF.Abs(config.SecondClockOffsetHours - this._cachedSecondOffset) < 0.0001f;

        if (unchanged)
            return;

        this._lastCacheSecond = currentSecond;
        this._cachedFont = font;
        this._cachedScale = scale;
        this._cachedShowTime = config.ShowTime;
        this._cachedUse24Hour = config.Use24HourClock;
        this._cachedShowSeconds = config.ShowSeconds;
        this._cachedShowBattery = config.ShowBattery;
        this._cachedShowAc = config.ShowAcWhenNoBattery;
        this._cachedBatKnown = battery.IsKnown;
        this._cachedBatHasBattery = battery.HasBattery;
        this._cachedBatPercent = percentVal;
        this._cachedBatCharging = battery.IsCharging;
        this._cachedLowThreshold = config.LowBatteryThreshold;
        this._cachedShowBedtime = config.ShowBedtimeCountdown;
        this._cachedBedtimeKey = config.Bedtime;
        this._cachedShowSecondClock = config.ShowSecondClock;
        this._cachedSecondLabel = config.SecondClockLabel;
        this._cachedSecondOffset = config.SecondClockOffsetHours;

        // Time text
        this._timeText = config.ShowTime ? FormatTime(now, config) : string.Empty;
        this._timeSize = this._timeText.Length > 0 ? font.MeasureString(this._timeText) * scale : Vector2.Zero;

        // Battery text & low-battery state
        this._batteryText = config.ShowBattery ? FormatBattery(battery, config) : string.Empty;
        this._batterySize = this._batteryText.Length > 0 ? font.MeasureString(this._batteryText) * scale : Vector2.Zero;
        this._isLowBattery = BatteryVisualHelper.IsLowBattery(battery, config.LowBatteryThreshold);
        this._lowTagSize = this._isLowBattery ? font.MeasureString(LowTagLiteral) * scale : Vector2.Zero;

        // Bedtime countdown
        if (config.ShowBedtimeCountdown && this._hasParsedBedtime)
        {
            this._bedtimeSnapshot = BedtimeCalculator.Compute(now.TimeOfDay, this._parsedBedtime);
            this._bedtimeText = BedtimeCalculator.FormatLabel(this._bedtimeSnapshot);
            this._bedtimeSize = this._bedtimeText.Length > 0 ? font.MeasureString(this._bedtimeText) * scale : Vector2.Zero;
        }
        else
        {
            this._bedtimeSnapshot = BedtimeSnapshot.Inactive;
            this._bedtimeText = string.Empty;
            this._bedtimeSize = Vector2.Zero;
        }

        // Second timezone clock
        if (config.ShowSecondClock)
        {
            this._secondClockText = DayPhaseCalculator.FormatSecondClock(
                nowOffset, config.SecondClockOffsetHours, config.SecondClockLabel,
                config.Use24HourClock, config.ShowSeconds
            );
            this._secondClockSize = font.MeasureString(this._secondClockText) * (scale * 0.85f);
        }
        else
        {
            this._secondClockText = string.Empty;
            this._secondClockSize = Vector2.Zero;
        }

        // Break reminder static label measurement
        this._breakTextSize = font.MeasureString(BreakLabelText) * (scale * 0.90f);
    }

    private Texture2D? ResolveCustomFrameTexture(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath) || this._modHelper is null)
            return null;

        if (!string.Equals(this._cachedCustomFramePath, relativePath, StringComparison.Ordinal))
        {
            this._cachedCustomFramePath = relativePath;
            this._customFrameTexture = null;
            this._customFrameLoadAttempted = false;
        }

        if (this._customFrameLoadAttempted)
            return (this._customFrameTexture is not null && !this._customFrameTexture.IsDisposed) ? this._customFrameTexture : null;

        this._customFrameLoadAttempted = true;
        try
        {
            this._customFrameTexture = this._modHelper.ModContent.Load<Texture2D>(relativePath.Trim());
        }
        catch (Exception ex)
        {
            this._customFrameTexture = null;
            this._logWarn?.Invoke($"Could not load CustomFrameTexture '{relativePath}': {ex.Message}. Falling back to Theme.");
        }

        return this._customFrameTexture;
    }

    private static OverlayFrameInsets GetCustomFrameInsets(int margins, float scale)
    {
        int m = Math.Clamp((int)MathF.Round(Math.Max(0, margins) * scale * 0.5f), 0, 32);
        return new OverlayFrameInsets(m, m, m, m);
    }

    private static string FormatTime(DateTime now, ModConfig config)
    {
        string format = config.Use24HourClock
            ? (config.ShowSeconds ? "HH:mm:ss" : "HH:mm")
            : (config.ShowSeconds ? "h:mm:ss tt" : "h:mm tt");

        return now.ToString(format, CultureInfo.InvariantCulture);
    }

    private static string FormatBattery(BatteryStatus battery, ModConfig config)
    {
        if (!battery.IsKnown)
            return "...";

        if (!battery.HasBattery)
            return config.ShowAcWhenNoBattery ? "AC" : string.Empty;

        return battery.Percent is int percent
            ? $"{Math.Clamp(percent, 0, 100)}%"
            : "--";
    }

    private static void DrawShadowedText(
        SpriteBatch batch,
        SpriteFont font,
        string text,
        Vector2 position,
        Color color,
        Color shadowColor,
        float scale)
    {
        float shadowOffset = Math.Max(1f, MathF.Round(scale));
        batch.DrawString(font, text, new Vector2(position.X + shadowOffset, position.Y + shadowOffset), shadowColor, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        batch.DrawString(font, text, position, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
    }
}
