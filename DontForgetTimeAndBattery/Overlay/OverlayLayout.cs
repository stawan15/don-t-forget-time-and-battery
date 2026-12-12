using System;
using Microsoft.Xna.Framework;

namespace DontForgetTimeAndBattery.Overlay;

/// <summary>Measured element sizes and placement options passed into <see cref="OverlayLayout.Compute"/>.</summary>
public readonly struct OverlayLayoutInput
{
    public int ViewportWidth { get; init; }
    public int ViewportHeight { get; init; }
    public string? Position { get; init; }
    public int OffsetX { get; init; }
    public int OffsetY { get; init; }
    public float Scale { get; init; }
    public float AnimationOffsetY { get; init; }
    public OverlayFrameInsets FrameInsets { get; init; }

    // Primary row elements (zero width/height = hidden)
    public Vector2 DayPhaseIconSize { get; init; }
    public Vector2 AnalogClockSize { get; init; }
    public Vector2 TimeTextSize { get; init; }
    public Vector2 BatteryIconSize { get; init; }
    public Vector2 BatteryTextSize { get; init; }
    public Vector2 LowTagSize { get; init; }
    public Vector2 BedtimeIconSize { get; init; }
    public Vector2 BedtimeTextSize { get; init; }
    public bool ShowBedtimeBar { get; init; }

    // Optional secondary rows
    public Vector2 SecondClockTextSize { get; init; }
    public Vector2 BreakIconSize { get; init; }
    public Vector2 BreakTextSize { get; init; }

    // Optional corner seasonal accent
    public Vector2 SeasonalAccentSize { get; init; }
}

/// <summary>Pixel-aligned positions for the outer frame and every visible element (value type, zero allocation).</summary>
public readonly struct OverlayLayoutResult
{
    public bool IsEmpty { get; init; }
    public bool AnchorBottom { get; init; }
    public Rectangle FrameBox { get; init; }

    public Rectangle DayPhaseIconRect { get; init; }
    public Rectangle AnalogClockRect { get; init; }
    public Vector2 TimeTextPos { get; init; }
    public Rectangle BatteryIconRect { get; init; }
    public Vector2 BatteryTextPos { get; init; }
    public Vector2 LowTagPos { get; init; }
    public Rectangle BedtimeIconRect { get; init; }
    public Vector2 BedtimeTextPos { get; init; }
    public Rectangle BedtimeBarRect { get; init; }

    public Vector2 SecondClockTextPos { get; init; }
    public Rectangle BreakIconRect { get; init; }
    public Vector2 BreakTextPos { get; init; }
    public Rectangle SeasonalAccentRect { get; init; }

    public static readonly OverlayLayoutResult Empty = new() { IsEmpty = true };
}

/// <summary>Pure layout engine computing pixel-aligned positions for the HUD frame and modules.</summary>
public static class OverlayLayout
{
    /// <summary>Resolve anchor flags from a position string without allocating.</summary>
    public static void ParseAnchor(string? position, out bool anchorRight, out bool anchorBottom, out bool anchorCenter)
    {
        if (string.IsNullOrWhiteSpace(position))
        {
            anchorRight = false;
            anchorBottom = false;
            anchorCenter = false;
            return;
        }

        ReadOnlySpan<char> span = position.AsSpan().Trim();
        anchorRight = span.IndexOf("right", StringComparison.OrdinalIgnoreCase) >= 0;
        anchorBottom = span.IndexOf("bottom", StringComparison.OrdinalIgnoreCase) >= 0;
        anchorCenter = span.IndexOf("center", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    /// <summary>Compute the pixel-rounded box and every child element position.</summary>
    public static OverlayLayoutResult Compute(in OverlayLayoutInput input)
    {
        if (input.ViewportWidth <= 0 || input.ViewportHeight <= 0)
            return OverlayLayoutResult.Empty;

        float scale = Math.Clamp(input.Scale, 0.5f, 3f);
        float padding = 7f * scale;
        float groupGap = 10f * scale;
        float itemGap = 5f * scale;
        float rowGap = 4f * scale;
        float barGap = Math.Max(2f, MathF.Round(2f * scale));
        float barHeight = Math.Max(2f, MathF.Round(2f * scale));

        // 1. Primary row groups: [Clock group] [Battery group] [Bedtime group]
        bool hasDayIcon = input.DayPhaseIconSize.X > 0f && input.DayPhaseIconSize.Y > 0f;
        bool hasAnalog = input.AnalogClockSize.X > 0f && input.AnalogClockSize.Y > 0f;
        bool hasTimeText = input.TimeTextSize.X > 0f && input.TimeTextSize.Y > 0f;
        bool hasBatIcon = input.BatteryIconSize.X > 0f && input.BatteryIconSize.Y > 0f;
        bool hasBatText = input.BatteryTextSize.X > 0f && input.BatteryTextSize.Y > 0f;
        bool hasLowTag = input.LowTagSize.X > 0f && input.LowTagSize.Y > 0f;
        bool hasBedIcon = input.BedtimeIconSize.X > 0f && input.BedtimeIconSize.Y > 0f;
        bool hasBedText = input.BedtimeTextSize.X > 0f && input.BedtimeTextSize.Y > 0f;

        float clockGroupW = 0f;
        if (hasAnalog) clockGroupW += input.AnalogClockSize.X;
        if (hasDayIcon) clockGroupW += (clockGroupW > 0f ? itemGap : 0f) + input.DayPhaseIconSize.X;
        if (hasTimeText) clockGroupW += (clockGroupW > 0f ? itemGap : 0f) + input.TimeTextSize.X;

        float batteryGroupW = 0f;
        if (hasBatIcon) batteryGroupW += input.BatteryIconSize.X;
        if (hasBatText) batteryGroupW += (batteryGroupW > 0f ? itemGap : 0f) + input.BatteryTextSize.X;
        if (hasLowTag) batteryGroupW += (batteryGroupW > 0f ? itemGap : 0f) + input.LowTagSize.X;

        float bedtimeGroupW = 0f;
        if (hasBedIcon) bedtimeGroupW += input.BedtimeIconSize.X;
        if (hasBedText) bedtimeGroupW += (bedtimeGroupW > 0f ? itemGap : 0f) + input.BedtimeTextSize.X;

        float primaryW = 0f;
        if (clockGroupW > 0f) primaryW += clockGroupW;
        if (batteryGroupW > 0f) primaryW += (primaryW > 0f ? groupGap : 0f) + batteryGroupW;
        if (bedtimeGroupW > 0f) primaryW += (primaryW > 0f ? groupGap : 0f) + bedtimeGroupW;

        float primaryH = 0f;
        primaryH = Math.Max(primaryH, input.DayPhaseIconSize.Y);
        primaryH = Math.Max(primaryH, input.AnalogClockSize.Y);
        primaryH = Math.Max(primaryH, input.TimeTextSize.Y);
        primaryH = Math.Max(primaryH, input.BatteryIconSize.Y);
        primaryH = Math.Max(primaryH, input.BatteryTextSize.Y);
        primaryH = Math.Max(primaryH, input.LowTagSize.Y);
        primaryH = Math.Max(primaryH, input.BedtimeIconSize.Y);
        primaryH = Math.Max(primaryH, input.BedtimeTextSize.Y);

        bool hasBedBar = input.ShowBedtimeBar && bedtimeGroupW > 0f;
        float bedtimeExtraH = hasBedBar ? barGap + barHeight : 0f;
        float primaryRowTotalH = primaryH + bedtimeExtraH;

        // 2. Secondary rows
        bool hasSecondClock = input.SecondClockTextSize.X > 0f && input.SecondClockTextSize.Y > 0f;
        float secondClockW = hasSecondClock ? input.SecondClockTextSize.X : 0f;
        float secondClockH = hasSecondClock ? input.SecondClockTextSize.Y : 0f;

        bool hasBreak = input.BreakTextSize.X > 0f && input.BreakTextSize.Y > 0f;
        bool hasBreakIcon = hasBreak && input.BreakIconSize.X > 0f && input.BreakIconSize.Y > 0f;
        float breakRowW = hasBreak
            ? (hasBreakIcon ? input.BreakIconSize.X + itemGap : 0f) + input.BreakTextSize.X
            : 0f;
        float breakRowH = hasBreak ? Math.Max(input.BreakIconSize.Y, input.BreakTextSize.Y) : 0f;

        // 3. Seasonal accent reserves a small right slot inside primary content if present
        bool hasSeasonal = input.SeasonalAccentSize.X > 0f && input.SeasonalAccentSize.Y > 0f;
        float seasonalReserveW = hasSeasonal ? input.SeasonalAccentSize.X + itemGap : 0f;

        float contentW = Math.Max(primaryW + seasonalReserveW, Math.Max(secondClockW, breakRowW));
        float contentH = 0f;
        if (primaryW > 0f)
            contentH += primaryRowTotalH;
        if (hasSecondClock)
            contentH += (contentH > 0f ? rowGap : 0f) + secondClockH;
        if (hasBreak)
            contentH += (contentH > 0f ? rowGap : 0f) + breakRowH;

        if (contentW <= 0f || contentH <= 0f)
            return OverlayLayoutResult.Empty;

        OverlayFrameInsets insets = input.FrameInsets;
        float boxW = contentW + padding * 2f + insets.Left + insets.Right;
        float boxH = contentH + padding * 2f + insets.Top + insets.Bottom;

        ParseAnchor(input.Position, out bool anchorRight, out bool anchorBottom, out bool anchorCenter);
        float offsetX = Math.Clamp(input.OffsetX, 0, Math.Max(0, input.ViewportWidth));
        float offsetY = Math.Clamp(input.OffsetY, 0, Math.Max(0, input.ViewportHeight));

        float boxX = anchorRight
            ? input.ViewportWidth - boxW - offsetX
            : anchorCenter
                ? (input.ViewportWidth - boxW) / 2f + offsetX
                : offsetX;

        float boxY = (anchorBottom ? input.ViewportHeight - boxH - offsetY : offsetY) + input.AnimationOffsetY;

        int roundedBoxX = (int)MathF.Round(boxX);
        int roundedBoxY = (int)MathF.Round(boxY);
        int roundedBoxW = (int)MathF.Ceiling(boxW);
        int roundedBoxH = (int)MathF.Ceiling(boxH);

        float contentStartX = roundedBoxX + insets.Left + padding;
        float cursorY = roundedBoxY + insets.Top + padding;

        // Position primary row items
        float x = contentStartX;
        Rectangle analogRect = Rectangle.Empty;
        Rectangle dayIconRect = Rectangle.Empty;
        Vector2 timePos = Vector2.Zero;
        Rectangle batIconRect = Rectangle.Empty;
        Vector2 batPos = Vector2.Zero;
        Vector2 lowPos = Vector2.Zero;
        Rectangle bedIconRect = Rectangle.Empty;
        Vector2 bedPos = Vector2.Zero;
        Rectangle bedBarRect = Rectangle.Empty;

        if (clockGroupW > 0f)
        {
            if (hasAnalog)
            {
                analogRect = new Rectangle(
                    (int)MathF.Round(x),
                    (int)MathF.Round(cursorY + (primaryH - input.AnalogClockSize.Y) / 2f),
                    (int)MathF.Round(input.AnalogClockSize.X),
                    (int)MathF.Round(input.AnalogClockSize.Y)
                );
                x += input.AnalogClockSize.X + ((hasDayIcon || hasTimeText) ? itemGap : 0f);
            }

            if (hasDayIcon)
            {
                dayIconRect = new Rectangle(
                    (int)MathF.Round(x),
                    (int)MathF.Round(cursorY + (primaryH - input.DayPhaseIconSize.Y) / 2f),
                    (int)MathF.Round(input.DayPhaseIconSize.X),
                    (int)MathF.Round(input.DayPhaseIconSize.Y)
                );
                x += input.DayPhaseIconSize.X + (hasTimeText ? itemGap : 0f);
            }

            if (hasTimeText)
            {
                timePos = new Vector2(
                    MathF.Round(x),
                    MathF.Round(cursorY + (primaryH - input.TimeTextSize.Y) / 2f)
                );
                x += input.TimeTextSize.X;
            }

            if (batteryGroupW > 0f || bedtimeGroupW > 0f)
                x += groupGap;
        }

        if (batteryGroupW > 0f)
        {
            if (hasBatIcon)
            {
                batIconRect = new Rectangle(
                    (int)MathF.Round(x),
                    (int)MathF.Round(cursorY + (primaryH - input.BatteryIconSize.Y) / 2f),
                    (int)MathF.Round(input.BatteryIconSize.X),
                    (int)MathF.Round(input.BatteryIconSize.Y)
                );
                x += input.BatteryIconSize.X + ((hasBatText || hasLowTag) ? itemGap : 0f);
            }

            if (hasBatText)
            {
                batPos = new Vector2(
                    MathF.Round(x),
                    MathF.Round(cursorY + (primaryH - input.BatteryTextSize.Y) / 2f)
                );
                x += input.BatteryTextSize.X + (hasLowTag ? itemGap : 0f);
            }

            if (hasLowTag)
            {
                lowPos = new Vector2(
                    MathF.Round(x),
                    MathF.Round(cursorY + (primaryH - input.LowTagSize.Y) / 2f)
                );
                x += input.LowTagSize.X;
            }

            if (bedtimeGroupW > 0f)
                x += groupGap;
        }

        if (bedtimeGroupW > 0f)
        {
            float bedStartX = x;
            if (hasBedIcon)
            {
                bedIconRect = new Rectangle(
                    (int)MathF.Round(x),
                    (int)MathF.Round(cursorY + (primaryH - input.BedtimeIconSize.Y) / 2f),
                    (int)MathF.Round(input.BedtimeIconSize.X),
                    (int)MathF.Round(input.BedtimeIconSize.Y)
                );
                x += input.BedtimeIconSize.X + (hasBedText ? itemGap : 0f);
            }

            if (hasBedText)
            {
                bedPos = new Vector2(
                    MathF.Round(x),
                    MathF.Round(cursorY + (primaryH - input.BedtimeTextSize.Y) / 2f)
                );
            }

            if (hasBedBar)
            {
                bedBarRect = new Rectangle(
                    (int)MathF.Round(bedStartX),
                    (int)MathF.Round(cursorY + primaryH + barGap),
                    (int)MathF.Round(bedtimeGroupW),
                    (int)barHeight
                );
            }
        }

        Rectangle seasonalRect = Rectangle.Empty;
        if (hasSeasonal)
        {
            float rightEdge = roundedBoxX + roundedBoxW - insets.Right - padding;
            seasonalRect = new Rectangle(
                (int)MathF.Round(rightEdge - input.SeasonalAccentSize.X),
                (int)MathF.Round(cursorY + (primaryH - input.SeasonalAccentSize.Y) / 2f),
                (int)MathF.Round(input.SeasonalAccentSize.X),
                (int)MathF.Round(input.SeasonalAccentSize.Y)
            );
        }

        if (primaryW > 0f)
            cursorY += primaryRowTotalH;

        Vector2 secondClockPos = Vector2.Zero;
        if (hasSecondClock)
        {
            if (primaryW > 0f)
                cursorY += rowGap;

            secondClockPos = new Vector2(MathF.Round(contentStartX), MathF.Round(cursorY));
            cursorY += secondClockH;
        }

        Rectangle breakIconRect = Rectangle.Empty;
        Vector2 breakTextPos = Vector2.Zero;
        if (hasBreak)
        {
            if (primaryW > 0f || hasSecondClock)
                cursorY += rowGap;

            float bx = contentStartX;
            if (hasBreakIcon)
            {
                breakIconRect = new Rectangle(
                    (int)MathF.Round(bx),
                    (int)MathF.Round(cursorY + (breakRowH - input.BreakIconSize.Y) / 2f),
                    (int)MathF.Round(input.BreakIconSize.X),
                    (int)MathF.Round(input.BreakIconSize.Y)
                );
                bx += input.BreakIconSize.X + itemGap;
            }

            breakTextPos = new Vector2(
                MathF.Round(bx),
                MathF.Round(cursorY + (breakRowH - input.BreakTextSize.Y) / 2f)
            );
        }

        return new OverlayLayoutResult
        {
            IsEmpty = false,
            AnchorBottom = anchorBottom,
            FrameBox = new Rectangle(roundedBoxX, roundedBoxY, roundedBoxW, roundedBoxH),
            DayPhaseIconRect = dayIconRect,
            AnalogClockRect = analogRect,
            TimeTextPos = timePos,
            BatteryIconRect = batIconRect,
            BatteryTextPos = batPos,
            LowTagPos = lowPos,
            BedtimeIconRect = bedIconRect,
            BedtimeTextPos = bedPos,
            BedtimeBarRect = bedBarRect,
            SecondClockTextPos = secondClockPos,
            BreakIconRect = breakIconRect,
            BreakTextPos = breakTextPos,
            SeasonalAccentRect = seasonalRect
        };
    }
}
