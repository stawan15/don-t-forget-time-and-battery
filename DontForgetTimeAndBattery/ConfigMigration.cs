using System;
using System.IO;
using System.Text.Json;

namespace DontForgetTimeAndBattery;

/// <summary>
/// Preserves the 1.0.0 flat-panel appearance when upgrading an existing 1.0.0 <c>config.json</c>
/// that predates theme fields, while fresh 1.1.0 installs receive the new default theme.
/// </summary>
public static class ConfigMigration
{
    private static readonly JsonDocumentOptions ParseOptions = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip
    };

    /// <summary>Check whether an existing <c>config.json</c> on disk is from 1.0.0 (no <c>Theme</c> field).</summary>
    public static bool IsLegacyV1ConfigFile(string configFilePath)
    {
        if (string.IsNullOrWhiteSpace(configFilePath) || !File.Exists(configFilePath))
            return false;

        try
        {
            string json = File.ReadAllText(configFilePath);
            return IsLegacyV1ConfigJson(json);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Check whether a raw JSON string represents a 1.0.0 config without theme settings.</summary>
    public static bool IsLegacyV1ConfigJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return false;

        try
        {
            using JsonDocument doc = JsonDocument.Parse(json, ParseOptions);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                return false;

            bool hasAnyKnownV1Key = false;
            foreach (JsonProperty prop in doc.RootElement.EnumerateObject())
            {
                if (string.Equals(prop.Name, nameof(ModConfig.Theme), StringComparison.OrdinalIgnoreCase))
                    return false;

                if (string.Equals(prop.Name, nameof(ModConfig.Enabled), StringComparison.OrdinalIgnoreCase)
                    || string.Equals(prop.Name, nameof(ModConfig.Position), StringComparison.OrdinalIgnoreCase)
                    || string.Equals(prop.Name, nameof(ModConfig.BackgroundOpacity), StringComparison.OrdinalIgnoreCase)
                    || string.Equals(prop.Name, nameof(ModConfig.ShowTime), StringComparison.OrdinalIgnoreCase)
                    || string.Equals(prop.Name, nameof(ModConfig.ShowBattery), StringComparison.OrdinalIgnoreCase))
                {
                    hasAnyKnownV1Key = true;
                }
            }

            return hasAnyKnownV1Key;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Apply 1.0.0 visual defaults to a migrated config so existing users keep their old look.</summary>
    public static void ApplyLegacyV1Appearance(ModConfig config)
    {
        config.Theme = "None";
        config.ShowDayPhaseIcon = false;
        config.ShowAnalogClock = false;
        config.BatteryStyle = "Bar";
        config.Animation = "None";
        config.SeasonalAccent = false;
        config.ShowBedtimeCountdown = false;
        config.Bedtime = "";
        config.BreakIntervalMinutes = 0;
        config.ShowSecondClock = false;
    }
}
