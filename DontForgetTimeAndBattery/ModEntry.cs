using System;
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
        this._config = helper.ReadConfig<ModConfig>();

        IBatteryReader reader = BatteryReaderFactory.Create();
        this._battery = new BatteryMonitor(reader, message => this.Monitor.Log(message, LogLevel.Warn));

        this.Monitor.Log($"Battery source: {reader.PlatformId}.", LogLevel.Info);

        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.Display.RenderedHud += this.OnRenderedHud;
        helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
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

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        this._battery.Tick(this._config.BatteryRefreshSeconds);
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
        if (!Context.IsWorldReady || !this._config.Enabled)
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

        api.AddSectionTitle(this.ModManifest, () => "Battery");

        api.AddNumberOption(this.ModManifest,
            getValue: () => this._config.LowBatteryThreshold,
            setValue: value => this._config.LowBatteryThreshold = value,
            name: () => "Low battery warning",
            tooltip: () => "The battery icon turns red at or below this percentage.",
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

    private static string FormatPosition(string value)
    {
        return value switch
        {
            "TopLeft" => "Top left",
            "TopCenter" => "Top centre",
            "TopRight" => "Top right",
            "BottomLeft" => "Bottom left",
            "BottomCenter" => "Bottom centre",
            "BottomRight" => "Bottom right",
            _ => value
        };
    }
}
