using System;
using DontForgetTimeAndBattery.Overlay.Modules;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace DontForgetTimeAndBattery.Overlay;

/// <summary>Allocation-free pixel-perfect drawing helpers for frames, clocks, gauges, and batteries.</summary>
public static class PrimitiveDraw
{
    // Precomputed 24-segment unit circle directions (clockwise starting from 12 o'clock) for the Donut battery gauge.
    private static readonly (float X, float Y)[] DonutPoints = BuildCirclePoints(24);

    private static (float X, float Y)[] BuildCirclePoints(int count)
    {
        var pts = new (float X, float Y)[count];
        for (int i = 0; i < count; i++)
        {
            float angle = -MathF.PI / 2f + (i / (float)count) * MathF.Tau;
            pts[i] = (MathF.Cos(angle), MathF.Sin(angle));
        }

        return pts;
    }

    /// <summary>Draw a pixel-stepped line segment using the cached 1×1 pixel texture.</summary>
    public static void DrawPixelLine(
        SpriteBatch batch,
        Texture2D pixel,
        float x0,
        float y0,
        float x1,
        float y1,
        int thickness,
        Color color)
    {
        float dx = x1 - x0;
        float dy = y1 - y0;
        int steps = Math.Max(1, (int)MathF.Ceiling(Math.Max(MathF.Abs(dx), MathF.Abs(dy))));
        int half = thickness / 2;

        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            int px = (int)MathF.Round(x0 + dx * t) - half;
            int py = (int)MathF.Round(y0 + dy * t) - half;
            batch.Draw(pixel, new Rectangle(px, py, thickness, thickness), color);
        }
    }

    /// <summary>Draw a 9-slice scaled texture with crisp corner margins.</summary>
    public static void DrawNineSlice(
        SpriteBatch batch,
        Texture2D texture,
        Rectangle dest,
        int margin,
        Color color)
    {
        if (dest.Width <= 0 || dest.Height <= 0)
            return;

        int srcW = texture.Width;
        int srcH = texture.Height;
        int m = Math.Clamp(margin, 0, Math.Min(Math.Min(srcW / 2, srcH / 2), Math.Min(dest.Width / 2, dest.Height / 2)));

        if (m == 0)
        {
            batch.Draw(texture, dest, color);
            return;
        }

        int srcMidW = Math.Max(0, srcW - m * 2);
        int srcMidH = Math.Max(0, srcH - m * 2);
        int dstMidW = Math.Max(0, dest.Width - m * 2);
        int dstMidH = Math.Max(0, dest.Height - m * 2);

        int dx0 = dest.X;
        int dx1 = dest.X + m;
        int dx2 = dest.Right - m;
        int dy0 = dest.Y;
        int dy1 = dest.Y + m;
        int dy2 = dest.Bottom - m;

        // Corners
        batch.Draw(texture, new Rectangle(dx0, dy0, m, m), new Rectangle(0, 0, m, m), color);
        batch.Draw(texture, new Rectangle(dx2, dy0, m, m), new Rectangle(srcW - m, 0, m, m), color);
        batch.Draw(texture, new Rectangle(dx0, dy2, m, m), new Rectangle(0, srcH - m, m, m), color);
        batch.Draw(texture, new Rectangle(dx2, dy2, m, m), new Rectangle(srcW - m, srcH - m, m, m), color);

        // Edges
        if (dstMidW > 0 && srcMidW > 0)
        {
            batch.Draw(texture, new Rectangle(dx1, dy0, dstMidW, m), new Rectangle(m, 0, srcMidW, m), color);
            batch.Draw(texture, new Rectangle(dx1, dy2, dstMidW, m), new Rectangle(m, srcH - m, srcMidW, m), color);
        }

        if (dstMidH > 0 && srcMidH > 0)
        {
            batch.Draw(texture, new Rectangle(dx0, dy1, m, dstMidH), new Rectangle(0, m, m, srcMidH), color);
            batch.Draw(texture, new Rectangle(dx2, dy1, m, dstMidH), new Rectangle(srcW - m, m, m, srcMidH), color);
        }

        // Center
        if (dstMidW > 0 && dstMidH > 0 && srcMidW > 0 && srcMidH > 0)
            batch.Draw(texture, new Rectangle(dx1, dy1, dstMidW, dstMidH), new Rectangle(m, m, srcMidW, srcMidH), color);
    }

    /// <summary>Draw a 9-slice region extracted from a sub-rectangle of a texture atlas (e.g. Game1.menuTexture).</summary>
    public static void DrawAtlasNineSlice(
        SpriteBatch batch,
        Texture2D atlas,
        Rectangle source,
        Rectangle dest,
        int srcMargin,
        int dstMargin,
        Color color)
    {
        if (dest.Width <= 0 || dest.Height <= 0)
            return;

        int sm = Math.Clamp(srcMargin, 0, Math.Min(source.Width / 2, source.Height / 2));
        int dm = Math.Clamp(dstMargin, 0, Math.Min(dest.Width / 2, dest.Height / 2));

        int srcMidW = Math.Max(0, source.Width - sm * 2);
        int srcMidH = Math.Max(0, source.Height - sm * 2);
        int dstMidW = Math.Max(0, dest.Width - dm * 2);
        int dstMidH = Math.Max(0, dest.Height - dm * 2);

        int sx0 = source.X;
        int sx1 = source.X + sm;
        int sx2 = source.Right - sm;
        int sy0 = source.Y;
        int sy1 = source.Y + sm;
        int sy2 = source.Bottom - sm;

        int dx0 = dest.X;
        int dx1 = dest.X + dm;
        int dx2 = dest.Right - dm;
        int dy0 = dest.Y;
        int dy1 = dest.Y + dm;
        int dy2 = dest.Bottom - dm;

        batch.Draw(atlas, new Rectangle(dx0, dy0, dm, dm), new Rectangle(sx0, sy0, sm, sm), color);
        batch.Draw(atlas, new Rectangle(dx2, dy0, dm, dm), new Rectangle(sx2, sy0, sm, sm), color);
        batch.Draw(atlas, new Rectangle(dx0, dy2, dm, dm), new Rectangle(sx0, sy2, sm, sm), color);
        batch.Draw(atlas, new Rectangle(dx2, dy2, dm, dm), new Rectangle(sx2, sy2, sm, sm), color);

        if (dstMidW > 0 && srcMidW > 0)
        {
            batch.Draw(atlas, new Rectangle(dx1, dy0, dstMidW, dm), new Rectangle(sx1, sy0, srcMidW, sm), color);
            batch.Draw(atlas, new Rectangle(dx1, dy2, dstMidW, dm), new Rectangle(sx1, sy2, srcMidW, sm), color);
        }

        if (dstMidH > 0 && srcMidH > 0)
        {
            batch.Draw(atlas, new Rectangle(dx0, dy1, dm, dstMidH), new Rectangle(sx0, sy1, sm, srcMidH), color);
            batch.Draw(atlas, new Rectangle(dx2, dy1, dm, dstMidH), new Rectangle(sx2, sy1, sm, srcMidH), color);
        }

        if (dstMidW > 0 && dstMidH > 0 && srcMidW > 0 && srcMidH > 0)
            batch.Draw(atlas, new Rectangle(dx1, dy1, dstMidW, dstMidH), new Rectangle(sx1, sy1, srcMidW, srcMidH), color);
    }

    /// <summary>Draw a rounded rectangle fill and thin border using the cached corner mask.</summary>
    public static void DrawRoundedRect(
        SpriteBatch batch,
        TextureCache textures,
        Rectangle rect,
        int radius,
        Color fillColor,
        Color borderColor,
        int borderThickness)
    {
        int r = Math.Clamp(radius, 0, Math.Min(rect.Width / 2, rect.Height / 2));
        Texture2D px = textures.Pixel;

        if (r <= 1)
        {
            batch.Draw(px, rect, fillColor);
            if (borderThickness > 0 && borderColor.A > 0)
                DrawRectBorder(batch, px, rect, borderThickness, borderColor);
            return;
        }

        // Fill center + horizontal/vertical strips
        batch.Draw(px, new Rectangle(rect.X + r, rect.Y, rect.Width - r * 2, rect.Height), fillColor);
        batch.Draw(px, new Rectangle(rect.X, rect.Y + r, r, rect.Height - r * 2), fillColor);
        batch.Draw(px, new Rectangle(rect.Right - r, rect.Y + r, r, rect.Height - r * 2), fillColor);

        // Fill four rounded corners via SpriteEffects flips
        Texture2D corner = textures.RoundedCorner;
        batch.Draw(corner, new Rectangle(rect.X, rect.Y, r, r), null, fillColor, 0f, Vector2.Zero, SpriteEffects.None, 0f);
        batch.Draw(corner, new Rectangle(rect.Right - r, rect.Y, r, r), null, fillColor, 0f, Vector2.Zero, SpriteEffects.FlipHorizontally, 0f);
        batch.Draw(corner, new Rectangle(rect.X, rect.Bottom - r, r, r), null, fillColor, 0f, Vector2.Zero, SpriteEffects.FlipVertically, 0f);
        batch.Draw(corner, new Rectangle(rect.Right - r, rect.Bottom - r, r, r), null, fillColor, 0f, Vector2.Zero, SpriteEffects.FlipHorizontally | SpriteEffects.FlipVertically, 0f);

        if (borderThickness <= 0 || borderColor.A == 0)
            return;

        // Straight border segments
        batch.Draw(px, new Rectangle(rect.X + r, rect.Y, rect.Width - r * 2, borderThickness), borderColor);
        batch.Draw(px, new Rectangle(rect.X + r, rect.Bottom - borderThickness, rect.Width - r * 2, borderThickness), borderColor);
        batch.Draw(px, new Rectangle(rect.X, rect.Y + r, borderThickness, rect.Height - r * 2), borderColor);
        batch.Draw(px, new Rectangle(rect.Right - borderThickness, rect.Y + r, borderThickness, rect.Height - r * 2), borderColor);

        // Rounded border corners
        Texture2D bCorner = textures.RoundedBorder;
        batch.Draw(bCorner, new Rectangle(rect.X, rect.Y, r, r), null, borderColor, 0f, Vector2.Zero, SpriteEffects.None, 0f);
        batch.Draw(bCorner, new Rectangle(rect.Right - r, rect.Y, r, r), null, borderColor, 0f, Vector2.Zero, SpriteEffects.FlipHorizontally, 0f);
        batch.Draw(bCorner, new Rectangle(rect.X, rect.Bottom - r, r, r), null, borderColor, 0f, Vector2.Zero, SpriteEffects.FlipVertically, 0f);
        batch.Draw(bCorner, new Rectangle(rect.Right - r, rect.Bottom - r, r, r), null, borderColor, 0f, Vector2.Zero, SpriteEffects.FlipHorizontally | SpriteEffects.FlipVertically, 0f);
    }

    /// <summary>Draw a hollow rectangular border inside <paramref name="rect"/>.</summary>
    public static void DrawRectBorder(SpriteBatch batch, Texture2D pixel, Rectangle rect, int thickness, Color color)
    {
        int t = Math.Max(1, thickness);
        batch.Draw(pixel, new Rectangle(rect.X, rect.Y, rect.Width, t), color);
        batch.Draw(pixel, new Rectangle(rect.X, rect.Bottom - t, rect.Width, t), color);
        batch.Draw(pixel, new Rectangle(rect.X, rect.Y + t, t, Math.Max(0, rect.Height - t * 2)), color);
        batch.Draw(pixel, new Rectangle(rect.Right - t, rect.Y + t, t, Math.Max(0, rect.Height - t * 2)), color);
    }

    /// <summary>Draw the mini 20 px analog clock face with live hour and minute hands.</summary>
    public static void DrawAnalogClock(
        SpriteBatch batch,
        TextureCache textures,
        Rectangle dest,
        DateTime now,
        Color accentColor,
        float opacity)
    {
        batch.Draw(textures.ClockFace, dest, Color.White * opacity);

        float cx = dest.X + dest.Width / 2f;
        float cy = dest.Y + dest.Height / 2f;
        float radius = Math.Min(dest.Width, dest.Height) / 2f;
        int lineThickness = Math.Max(1, (int)MathF.Round(dest.Width / 16f));

        float minuteFraction = (now.Minute + now.Second / 60f) / 60f;
        float hourFraction = ((now.Hour % 12) + minuteFraction) / 12f;

        float hourAngle = -MathF.PI / 2f + hourFraction * MathF.Tau;
        float minuteAngle = -MathF.PI / 2f + minuteFraction * MathF.Tau;

        float hourLen = radius * 0.44f;
        float minLen = radius * 0.66f;

        // Minute hand (bright cream)
        DrawPixelLine(
            batch, textures.Pixel,
            cx, cy,
            cx + MathF.Cos(minuteAngle) * minLen,
            cy + MathF.Sin(minuteAngle) * minLen,
            lineThickness,
            new Color(244, 230, 200) * opacity
        );

        // Hour hand (accent gold)
        DrawPixelLine(
            batch, textures.Pixel,
            cx, cy,
            cx + MathF.Cos(hourAngle) * hourLen,
            cy + MathF.Sin(hourAngle) * hourLen,
            Math.Max(1, lineThickness),
            accentColor * opacity
        );

        // Center pin
        int pin = Math.Max(2, lineThickness + 1);
        batch.Draw(
            textures.Pixel,
            new Rectangle((int)MathF.Round(cx - pin / 2f), (int)MathF.Round(cy - pin / 2f), pin, pin),
            accentColor * opacity
        );
    }

    /// <summary>Draw a battery indicator in <see cref="BatteryStyleKind.Bar"/> or <see cref="BatteryStyleKind.Segments"/> style.</summary>
    public static void DrawBatteryBody(
        SpriteBatch batch,
        TextureCache textures,
        Rectangle dest,
        float scale,
        int percent,
        BatteryStyleKind style,
        bool isCharging,
        bool isLow,
        Color outlineColor,
        Color wellColor,
        Color fillColor,
        float opacity)
    {
        Texture2D pixel = textures.Pixel;
        int border = Math.Max(1, (int)MathF.Round(scale));
        int nubW = Math.Max(1, (int)MathF.Round(2f * scale));
        int nubH = Math.Max(2, (int)MathF.Round(5f * scale));
        int bodyW = Math.Max(border * 2 + 2, dest.Width - nubW);
        int bodyH = dest.Height;

        Rectangle bodyRect = new(dest.X, dest.Y, bodyW, bodyH);
        DrawRectBorder(batch, pixel, bodyRect, border, outlineColor * opacity);

        int innerX = dest.X + border;
        int innerY = dest.Y + border;
        int innerW = Math.Max(0, bodyW - border * 2);
        int innerH = Math.Max(0, bodyH - border * 2);

        if (innerW > 0 && innerH > 0)
        {
            batch.Draw(pixel, new Rectangle(innerX, innerY, innerW, innerH), wellColor * opacity);

            if (style == BatteryStyleKind.Segments)
            {
                int filledSegments = BatteryVisualHelper.GetFilledSegmentCount(percent);
                int gap = Math.Max(1, (int)MathF.Round(scale));
                int totalGaps = gap * (BatteryVisualHelper.SegmentCount - 1);
                int usableW = Math.Max(BatteryVisualHelper.SegmentCount, innerW - totalGaps);

                for (int i = 0; i < BatteryVisualHelper.SegmentCount; i++)
                {
                    int segStart = innerX + (i * usableW) / BatteryVisualHelper.SegmentCount + i * gap;
                    int segEnd = innerX + ((i + 1) * usableW) / BatteryVisualHelper.SegmentCount + i * gap;
                    int segW = Math.Max(1, segEnd - segStart);
                    if (segStart + segW > innerX + innerW)
                        segW = Math.Max(0, innerX + innerW - segStart);

                    if (segW > 0)
                    {
                        Color cellColor = i < filledSegments ? fillColor * opacity : (outlineColor * (0.16f * opacity));
                        batch.Draw(pixel, new Rectangle(segStart, innerY, segW, innerH), cellColor);
                    }
                }
            }
            else
            {
                int fillW = (int)MathF.Round(innerW * Math.Clamp(percent, 0, 100) / 100f);
                if (fillW > 0)
                    batch.Draw(pixel, new Rectangle(innerX, innerY, fillW, innerH), fillColor * opacity);
            }
        }

        // Right-side terminal nub
        int nubY = dest.Y + (bodyH - nubH) / 2;
        batch.Draw(pixel, new Rectangle(dest.X + bodyW, nubY, nubW, nubH), outlineColor * opacity);

        // Charging bolt overlay (centred over battery body for instant visual recognition)
        if (isCharging)
        {
            int boltH = Math.Max(7, (int)MathF.Round(dest.Height * 0.92f));
            int boltW = Math.Max(5, (int)MathF.Round(boltH * (textures.ChargingBolt.Width / (float)textures.ChargingBolt.Height)));
            int bx = dest.X + (bodyW - boltW) / 2;
            int by = dest.Y + (bodyH - boltH) / 2;
            batch.Draw(textures.ChargingBolt, new Rectangle(bx + 1, by + 1, boltW, boltH), Color.Black * (0.8f * opacity));
            batch.Draw(textures.ChargingBolt, new Rectangle(bx, by, boltW, boltH), new Color(255, 245, 170) * opacity);
        }
        else if (isLow)
        {
            // Small non-colour warning triangle badge on top-right of the battery body
            int warnSize = Math.Max(7, (int)MathF.Round(dest.Height * 0.72f));
            int wx = dest.X + (bodyW - warnSize) / 2;
            int wy = dest.Y + (bodyH - warnSize) / 2;
            batch.Draw(textures.LowWarningIcon, new Rectangle(wx + 1, wy + 1, warnSize, warnSize), Color.Black * (0.75f * opacity));
            batch.Draw(textures.LowWarningIcon, new Rectangle(wx, wy, warnSize, warnSize), new Color(255, 224, 118) * opacity);
        }
    }

    /// <summary>Draw a circular Donut battery ring gauge.</summary>
    public static void DrawBatteryDonut(
        SpriteBatch batch,
        TextureCache textures,
        Rectangle dest,
        int percent,
        bool isCharging,
        bool isLow,
        Color trackColor,
        Color fillColor,
        float opacity)
    {
        Texture2D pixel = textures.Pixel;
        float cx = dest.X + dest.Width / 2f;
        float cy = dest.Y + dest.Height / 2f;
        float ringRadius = Math.Min(dest.Width, dest.Height) * 0.40f;
        int dotSize = Math.Max(2, (int)MathF.Round(Math.Min(dest.Width, dest.Height) / 7f));
        int halfDot = dotSize / 2;

        int litPoints = (int)MathF.Round(DonutPoints.Length * Math.Clamp(percent, 0, 100) / 100f);
        if (percent > 0 && litPoints == 0)
            litPoints = 1;

        for (int i = 0; i < DonutPoints.Length; i++)
        {
            (float ux, float uy) = DonutPoints[i];
            int px = (int)MathF.Round(cx + ux * ringRadius) - halfDot;
            int py = (int)MathF.Round(cy + uy * ringRadius) - halfDot;
            Color c = i < litPoints ? fillColor * opacity : trackColor * opacity;
            batch.Draw(pixel, new Rectangle(px, py, dotSize, dotSize), c);
        }

        if (isCharging)
        {
            int boltH = Math.Max(6, (int)MathF.Round(dest.Height * 0.56f));
            int boltW = Math.Max(4, (int)MathF.Round(boltH * (textures.ChargingBolt.Width / (float)textures.ChargingBolt.Height)));
            batch.Draw(textures.ChargingBolt, new Rectangle((int)(cx - boltW / 2f), (int)(cy - boltH / 2f), boltW, boltH), new Color(255, 245, 170) * opacity);
        }
        else if (isLow)
        {
            int warnSize = Math.Max(6, (int)MathF.Round(dest.Height * 0.48f));
            batch.Draw(textures.LowWarningIcon, new Rectangle((int)(cx - warnSize / 2f), (int)(cy - warnSize / 2f), warnSize, warnSize), new Color(255, 224, 118) * opacity);
        }
    }
}
