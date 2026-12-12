using System;
using System.IO;
using DontForgetTimeAndBattery.Battery;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace DontForgetTimeAndBattery;

/// <summary>The mod entry point.</summary>
public sealed class ModEntry : Mod
{
    private const string GmcmModId = "spacechase0.GenericModConfigMenu";

    private ModConfig _config = null!;
    private BatteryMonitor _battery = null!;
    private readonly HudRenderer _hud = new();

    public override void Entry(IModHelper helper)
    {
        string configPath = Path.Combine(helper.DirectoryPath, "config.json");
        bool isLegacyV1Config = ConfigMigration.IsLegacyV1ConfigFile(configPath);

        this._config = helper.ReadConfig<ModConfig>();
        if (isLegacyV1Config)
        {
            ConfigMigration.ApplyLegacyV1Appearance(this._config);
            helper.WriteConfig(this._config);
            this.Monitor.Log("Migrated 1.0.0 config.json while preserving the flat HUD appearance.", LogLevel.Info);
        }

        this._hud.Initialize(helper, message => this.Monitor.Log(message, LogLevel.Warn));

        IBatteryReader reader = BatteryReaderFactory.Create();
        this._battery = new BatteryMonitor(reader, message => this.Monitor.Log(message, LogLevel.Warn));

        this.Monitor.Log($"Battery source: {reader.PlatformId}.", LogLevel.Info);

        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.Display.RenderedHud += this.OnRenderedHud;
        helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
        helper.Events.GameLoop.ReturnedToTitle += this.OnReturnedToTitle;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            this._hud.Dispose();

        base.Dispose(disposing);
    }

    /*********
    ** Events
    *********/
    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        BatteryStatus battery = this._battery.Current;
        this.Monitor.Log(
            battery.IsKnown
                ? $"Battery: {battery.Percent?.ToString() ?? "unknown"}% " +
                  $"({(battery.HasBattery ? (battery.IsCharging ? "charging" : "on battery") : "no battery")}, {battery.Source})."
                : "Battery: not read yet.",
            LogLevel.Trace
        );
    }

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        this._hud.ResetForTitle();
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        this._battery.Tick(this._config.BatteryRefreshSeconds);

        float deltaSeconds = Game1.currentGameTime is not null
            ? (float)Game1.currentGameTime.ElapsedGameTime.TotalSeconds
            : (1f / 60f);

        this._hud.Update(deltaSeconds, this._config, Context.IsWorldReady);
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady || e.Button != this._config.ToggleKey)
            return;

        this._config.Enabled = !this._config.Enabled;
        this.Helper.WriteConfig(this._config);
        this.Monitor.Log($"Overlay {(this._config.Enabled ? "shown" : "hidden")}.", LogLevel.Trace);
    }

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        if (!Context.IsWorldReady || !this._hud.ShouldDraw)
            return;

        this._hud.Draw(e.SpriteBatch, this._config, this._battery.Current);
    }

    /*********
    ** Config menu
    *********/
    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        IGenericModConfigMenuApi? api = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>(GmcmModId);
        if (api is null)
            return;

        api.Register(
            this.ModManifest,
            reset: () => this._config = new ModConfig(),
            save: () => this.Helper.WriteConfig(this._config)
        );

        // --- Display ---
        api.AddSectionTitle(this.ModManifest, () => "Display");

        api.AddBoolOption(this.ModManifest,
            getValue: () => this._config.Enabled,
            setValue: value => this._config.Enabled = value,
            name: () => "Show overlay",
            tooltip: () => "Turn the real-life clock and battery overlay on or off. You can also press the toggle key in-game.");

        api.AddKeybind(this.ModManifest,
            getValue: () => this._config.ToggleKey,
            setValue: value => this._config.ToggleKey = value,
            name: () => "Toggle key",
            tooltip: () => "Shows or hides the overlay while playing.");

        api.AddBoolOption(this.ModManifest,
            getValue: () => this._config.ShowTime,
            setValue: value => this._config.ShowTime = value,
            name: () => "Show real time",
            tooltip: () => "Show the current real-world time.");

        api.AddBoolOption(this.ModManifest,
            getValue: () => this._config.Use24HourClock,
            setValue: value => this._config.Use24HourClock = value,
            name: () => "24-hour clock",
            tooltip: () => "Use 24-hour time (18:30) instead of 12-hour time (6:30 PM).");

        api.AddBoolOption(this.ModManifest,
            getValue: () => this._config.ShowSeconds,
            setValue: value => this._config.ShowSeconds = value,
            name: () => "Show seconds");

        api.AddBoolOption(this.ModManifest,
            getValue: () => this._config.ShowBattery,
            setValue: value => this._config.ShowBattery = value,
            name: () => "Show battery",
            tooltip: () => "Show the laptop battery percentage.");

        api.AddBoolOption(this.ModManifest,
            getValue: () => this._config.ShowBatteryIcon,
            setValue: value => this._config.ShowBatteryIcon = value,
            name: () => "Show battery icon",
            tooltip: () => "Draw a small battery icon next to the percentage. It turns green while charging and red when low.");

        api.AddBoolOption(this.ModManifest,
            getValue: () => this._config.ShowAcWhenNoBattery,
            setValue: value => this._config.ShowAcWhenNoBattery = value,
            name: () => "Show \"AC\" on desktop PCs",
            tooltip: () => "On a computer without a battery, show \"AC\" instead of hiding the battery section.");

        // --- Theme ---
        api.AddSectionTitle(this.ModManifest, () => "Theme");

        api.AddTextOption(this.ModManifest,
            getValue: () => this._config.Theme,
            setValue: value => this._config.Theme = value,
            name: () => "Frame theme",
            tooltip: () => "Visual frame drawn behind the overlay. Switch anytime at runtime.",
            allowedValues: ModConfig.Themes,
            formatAllowedValue: FormatTheme);

        api.AddTextOption(this.ModManifest,
            getValue: () => this._config.AccentColor,
            setValue: value => this._config.AccentColor = value,
            name: () => "Accent colour",
            tooltip: () => "Hex colour for trim, clock hands, and countdown accents (e.g. #E8B45A).");

        api.AddBoolOption(this.ModManifest,
            getValue: () => this._config.ShowDayPhaseIcon,
            setValue: value => this._config.ShowDayPhaseIcon = value,
            name: () => "Day-phase icon",
            tooltip: () => "Show a sunrise, sun, sunset, or crescent moon icon matching your real-world time.");

        api.AddBoolOption(this.ModManifest,
            getValue: () => this._config.ShowAnalogClock,
            setValue: value => this._config.ShowAnalogClock = value,
            name: () => "Mini analog clock",
            tooltip: () => "Show a small 20 px pixel-art clock face with live hour and minute hands.");

        api.AddTextOption(this.ModManifest,
            getValue: () => this._config.BatteryStyle,
            setValue: value => this._config.BatteryStyle = value,
            name: () => "Battery style",
            tooltip: () => "Visual style for the battery indicator (4-cell Segments, classic Bar, circular Donut, or Text only).",
            allowedValues: ModConfig.BatteryStyles,
            formatAllowedValue: FormatBatteryStyle);

        api.AddTextOption(this.ModManifest,
            getValue: () => this._config.Animation,
            setValue: value => this._config.Animation = value,
            name: () => "Entrance animation",
            tooltip: () => "Optional 150 ms fade or slide transition when toggling the overlay.",
            allowedValues: ModConfig.Animations);

        api.AddBoolOption(this.ModManifest,
            getValue: () => this._config.SeasonalAccent,
            setValue: value => this._config.SeasonalAccent = value,
            name: () => "Seasonal accent",
            tooltip: () => "Show a small sakura, sun, leaf, or snowflake matching the current in-game season.");

        api.AddTextOption(this.ModManifest,
            getValue: () => this._config.CustomFrameTexture,
            setValue: value => this._config.CustomFrameTexture = value,
            name: () => "Custom frame PNG",
            tooltip: () => "Optional relative path inside the mod folder (e.g. assets/frame.png) drawn as a 9-slice frame.");

        api.AddNumberOption(this.ModManifest,
            getValue: () => this._config.FrameMargins,
            setValue: value => this._config.FrameMargins = value,
            name: () => "Custom frame margins",
            tooltip: () => "9-slice corner margin in pixels for Custom frame PNG.",
            min: 0, max: 64, interval: 1);

        // --- Helpers ---
        api.AddSectionTitle(this.ModManifest, () => "Helpers");

        api.AddBoolOption(this.ModManifest,
            getValue: () => this._config.ShowBedtimeCountdown,
            setValue: value => this._config.ShowBedtimeCountdown = value,
            name: () => "Show bedtime countdown",
            tooltip: () => "Display time remaining until your configured bedtime with an urgency progress bar.");

        api.AddTextOption(this.ModManifest,
            getValue: () => this._config.Bedtime,
            setValue: value => this._config.Bedtime = value,
            name: () => "Bedtime (24h HH:mm)",
            tooltip: () => "Target bedtime in 24-hour format (e.g. 23:30 or 00:15). Leave empty to disable.");

        api.AddNumberOption(this.ModManifest,
            getValue: () => this._config.BreakIntervalMinutes,
            setValue: value => this._config.BreakIntervalMinutes = value,
            name: () => "Break reminder (minutes)",
            tooltip: () => "Show a gentle teacup + \"stretch\" prompt for 20 s every N real minutes. Set 0 to disable.",
            min: 0, max: 240, interval: 5,
            formatValue: value => value == 0 ? "Off" : $"{value} min");

        api.AddBoolOption(this.ModManifest,
            getValue: () => this._config.ShowSecondClock,
            setValue: value => this._config.ShowSecondClock = value,
            name: () => "Show second clock",
            tooltip: () => "Show a second timezone clock row underneath the main HUD.");

        api.AddTextOption(this.ModManifest,
            getValue: () => this._config.SecondClockLabel,
            setValue: value => this._config.SecondClockLabel = value,
            name: () => "Second clock label",
            tooltip: () => "Short label shown before the second timezone (e.g. BKK, UTC, NYC).");

        api.AddNumberOption(this.ModManifest,
            getValue: () => this._config.SecondClockOffsetHours,
            setValue: value => this._config.SecondClockOffsetHours = value,
            name: () => "Second clock UTC offset",
            tooltip: () => "UTC offset in hours for the second clock (e.g. 7 for UTC+7, -5 for UTC-5).",
            min: -12f, max: 14f, interval: 0.5f,
            formatValue: value => value >= 0 ? $"UTC+{value:0.#}" : $"UTC{value:0.#}");

        // --- Layout ---
        api.AddSectionTitle(this.ModManifest, () => "Layout");

        api.AddTextOption(this.ModManifest,
            getValue: () => this._config.Position,
            setValue: value => this._config.Position = value,
            name: () => "Position",
            tooltip: () => "Which corner of the screen the overlay sits in.",
            allowedValues: ModConfig.Positions,
            formatAllowedValue: FormatPosition);

        api.AddNumberOption(this.ModManifest,
            getValue: () => this._config.OffsetX,
            setValue: value => this._config.OffsetX = value,
            name: () => "Horizontal offset",
            tooltip: () => "Distance from the left/right screen edge, in UI pixels.",
            min: 0, max: 2000, interval: 1);

        api.AddNumberOption(this.ModManifest,
            getValue: () => this._config.OffsetY,
            setValue: value => this._config.OffsetY = value,
            name: () => "Vertical offset",
            tooltip: () => "Distance from the top/bottom screen edge, in UI pixels.",
            min: 0, max: 2000, interval: 1);

        api.AddNumberOption(this.ModManifest,
            getValue: () => this._config.Scale,
            setValue: value => this._config.Scale = value,
            name: () => "Scale",
            tooltip: () => "Size of the text and battery icon.",
            min: 0.5f, max: 3f, interval: 0.05f,
            formatValue: value => $"{value:0.00}x");

        api.AddNumberOption(this.ModManifest,
            getValue: () => this._config.BackgroundOpacity,
            setValue: value => this._config.BackgroundOpacity = value,
            name: () => "Background opacity",
            tooltip: () => "How dark the box behind the text is. Set to 0 to hide the box.",
            min: 0f, max: 1f, interval: 0.05f,
            formatValue: value => $"{value:P0}");

        api.AddTextOption(this.ModManifest,
            getValue: () => this._config.TextColor,
            setValue: value => this._config.TextColor = value,
            name: () => "Text colour",
            tooltip: () => "Hex colour, e.g. #FFFFFF for white or #FFD27F for a warm gold.");

        // --- Battery ---
        api.AddSectionTitle(this.ModManifest, () => "Battery");

        api.AddNumberOption(this.ModManifest,
            getValue: () => this._config.LowBatteryThreshold,
            setValue: value => this._config.LowBatteryThreshold = value,
            name: () => "Low battery warning",
            tooltip: () => "The battery indicator turns red and displays a LOW tag at or below this percentage.",
            min: 0, max: 50, interval: 1,
            formatValue: value => $"{value}%");

        api.AddNumberOption(this.ModManifest,
            getValue: () => this._config.BatteryRefreshSeconds,
            setValue: value => this._config.BatteryRefreshSeconds = value,
            name: () => "Refresh interval",
            tooltip: () => "How often the battery level is re-read, in seconds.",
            min: 5, max: 300, interval: 5,
            formatValue: value => $"{value}s");
    }

    private static string FormatPosition(string value) => value switch
    {
        "TopLeft" => "Top left",
        "TopCenter" => "Top centre",
        "TopRight" => "Top right",
        "BottomLeft" => "Bottom left",
        "BottomCenter" => "Bottom centre",
        "BottomRight" => "Bottom right",
        _ => value
    };

    private static string FormatTheme(string value) => value switch
    {
        "WoodenSign" => "Cozy Wooden Sign",
        "PaperNote" => "Paper Note",
        "GlassCard" => "Glass Card",
        "Vanilla" => "Vanilla HUD",
        "HighContrast" => "High Contrast",
        "None" => "None (Flat 1.0)",
        _ => value
    };

    private static string FormatBatteryStyle(string value) => value switch
    {
        "Segments" => "Segments (4 cells)",
        "Bar" => "Classic bar",
        "Donut" => "Donut ring",
        "Text" => "Text only",
        _ => value
    };
}
