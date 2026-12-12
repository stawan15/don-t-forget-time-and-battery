using System;
using System.Globalization;
using DontForgetTimeAndBattery.Battery;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace DontForgetTimeAndBattery;

/// <summary>Draws the real-world clock and battery overlay on the HUD.</summary>
public sealed class HudRenderer
{
    private static readonly Color ChargingColor = new(120, 220, 120);
    private static readonly Color LowBatteryColor = new(235, 85, 75);
    private static readonly Color IconOutlineColor = Color.White * 0.85f;

    private Texture2D? _pixel;

    /// <summary>Draw the overlay. Must be called on the main thread with an open sprite batch.</summary>
    public void Draw(SpriteBatch batch, ModConfig config, BatteryStatus battery)
    {
        // Game1.uiViewport uses xTile's Rectangle type (not Microsoft.Xna.Framework.Rectangle).
        int viewportWidth = Game1.uiViewport.Width;
        int viewportHeight = Game1.uiViewport.Height;
        if (viewportWidth <= 0 || viewportHeight <= 0)
            return;

        SpriteFont font = Game1.smallFont;
        if (font is null)
            return;

        float scale = Math.Clamp(config.Scale, 0.5f, 3f);

        string timeText = config.ShowTime ? FormatTime(DateTime.Now, config) : string.Empty;
        string batteryText = config.ShowBattery ? FormatBattery(battery, config) : string.Empty;
        bool showIcon = config.ShowBattery
            && config.ShowBatteryIcon
            && battery.IsKnown
            && battery.HasBattery
            && battery.Percent.HasValue;

        if (timeText.Length == 0 && batteryText.Length == 0 && !showIcon)
            return;

        Vector2 timeSize = timeText.Length > 0 ? font.MeasureString(timeText) * scale : Vector2.Zero;
        Vector2 batterySize = batteryText.Length > 0 ? font.MeasureString(batteryText) * scale : Vector2.Zero;

        float iconWidth = showIcon ? IconWidth(scale) : 0f;
        float iconHeight = showIcon ? IconHeight(scale) : 0f;
        float gap = 10f * scale;
        float iconGap = 5f * scale;
        float padding = 7f * scale;

        float batteryGroupWidth = iconWidth + (iconWidth > 0 && batterySize.X > 0 ? iconGap : 0f) + batterySize.X;
        float contentWidth = timeSize.X + (timeSize.X > 0 && batteryGroupWidth > 0 ? gap : 0f) + batteryGroupWidth;
        float contentHeight = Math.Max(Math.Max(timeSize.Y, batterySize.Y), iconHeight);
        if (contentWidth <= 0 || contentHeight <= 0)
            return;

        float boxWidth = contentWidth + padding * 2f;
        float boxHeight = contentHeight + padding * 2f;

        GetAnchor(config, viewportWidth, viewportHeight,
            out bool anchorRight, out bool anchorBottom, out bool anchorCenter,
            out float offsetX, out float offsetY);

        float boxX = anchorRight
            ? viewportWidth - boxWidth - offsetX
            : anchorCenter
                ? (viewportWidth - boxWidth) / 2f + offsetX
                : offsetX;
        float boxY = anchorBottom ? viewportHeight - boxHeight - offsetY : offsetY;

        boxX = MathF.Round(boxX);
        boxY = MathF.Round(boxY);

        this.EnsurePixel(Game1.graphics.GraphicsDevice);

        float backgroundOpacity = Math.Clamp(config.BackgroundOpacity, 0f, 1f);
        if (backgroundOpacity > 0.001f && this._pixel is not null)
        {
            batch.Draw(
                this._pixel,
                new Rectangle((int)boxX, (int)boxY, (int)MathF.Ceiling(boxWidth), (int)MathF.Ceiling(boxHeight)),
                Color.Black * backgroundOpacity
            );
        }

        Color textColor = ParseColor(config.TextColor, Color.White);
        float contentX = boxX + padding;
        float contentY = boxY + padding;

        if (timeText.Length > 0)
        {
            DrawText(batch, font, timeText, new Vector2(contentX, contentY + (contentHeight - timeSize.Y) / 2f), textColor, scale);
            contentX += timeSize.X + gap;
        }

        if (showIcon)
        {
            float iconX = contentX;
            float iconY = contentY + (contentHeight - iconHeight) / 2f;
            this.DrawBatteryIcon(batch, new Vector2(iconX, iconY), scale, battery, textColor, config);
            contentX += iconWidth + (batteryText.Length > 0 ? iconGap : 0f);
        }

        if (batteryText.Length > 0)
        {
            DrawText(batch, font, batteryText, new Vector2(contentX, contentY + (contentHeight - batterySize.Y) / 2f), textColor, scale);
        }
    }

    /*********
    ** Formatting
    *********/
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

    /*********
    ** Drawing helpers
    *********/
    private void DrawText(SpriteBatch batch, SpriteFont font, string text, Vector2 position, Color color, float scale)
    {
        float shadowOffset = Math.Max(1f, MathF.Round(scale));
        batch.DrawString(font, text, position + new Vector2(shadowOffset, shadowOffset), Color.Black * 0.75f, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        batch.DrawString(font, text, position, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
    }

    private void DrawBatteryIcon(SpriteBatch batch, Vector2 position, float scale, BatteryStatus battery, Color textColor, ModConfig config)
    {
        if (this._pixel is null)
            return;

        float border = Math.Max(1f, MathF.Round(scale));
        int x = (int)MathF.Round(position.X);
        int y = (int)MathF.Round(position.Y);
        int width = (int)MathF.Round(IconWidth(scale) - NubWidth(scale));
        int height = (int)MathF.Round(IconHeight(scale));

        // Outline.
        batch.Draw(this._pixel, new Rectangle(x, y, width, height), IconOutlineColor);

        // Inner well (shows the "empty" part of the battery).
        int innerX = x + (int)border;
        int innerY = y + (int)border;
        int innerWidth = width - (int)border * 2;
        int innerHeight = height - (int)border * 2;
        if (innerWidth > 0 && innerHeight > 0)
            batch.Draw(this._pixel, new Rectangle(innerX, innerY, innerWidth, innerHeight), Color.Black * 0.55f);

        // Charge level.
        if (battery.Percent is int percent && innerWidth > 0 && innerHeight > 0)
        {
            int fillWidth = (int)MathF.Round(innerWidth * Math.Clamp(percent, 0, 100) / 100f);
            Color fillColor = battery.IsCharging
                ? ChargingColor
                : percent <= config.LowBatteryThreshold
                    ? LowBatteryColor
                    : textColor;

            if (fillWidth > 0)
                batch.Draw(this._pixel, new Rectangle(innerX, innerY, fillWidth, innerHeight), fillColor);
        }

        // Nub on the right side.
        int nubWidth = Math.Max(1, (int)MathF.Round(NubWidth(scale)));
        int nubHeight = Math.Max(1, (int)MathF.Round(5f * scale));
        batch.Draw(this._pixel, new Rectangle(x + width, y + (height - nubHeight) / 2, nubWidth, nubHeight), IconOutlineColor);
    }

    private void EnsurePixel(GraphicsDevice device)
    {
        if (this._pixel is not null && !this._pixel.IsDisposed)
            return;

        this._pixel = new Texture2D(device, 1, 1);
        this._pixel.SetData(new[] { Color.White });
    }

    private static float IconWidth(float scale) => 24f * scale;

    private static float IconHeight(float scale) => 12f * scale;

    private static float NubWidth(float scale) => 2f * scale;

    private static void GetAnchor(ModConfig config, int viewportWidth, int viewportHeight,
        out bool anchorRight, out bool anchorBottom, out bool anchorCenter,
        out float offsetX, out float offsetY)
    {
        string position = (config.Position ?? "TopLeft").Trim().ToLowerInvariant();

        anchorRight = position.Contains("right");
        anchorBottom = position.Contains("bottom");
        anchorCenter = position.Contains("center");

        offsetX = Math.Clamp(config.OffsetX, 0, Math.Max(0, viewportWidth));
        offsetY = Math.Clamp(config.OffsetY, 0, Math.Max(0, viewportHeight));
    }

    private static Color ParseColor(string? hex, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(hex))
            return fallback;

        string value = hex.Trim();
        if (value.StartsWith("#", StringComparison.Ordinal))
            value = value[1..];

        return value.Length == 6
            && int.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int rgb)
                ? new Color((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF)
                : fallback;
    }
}
