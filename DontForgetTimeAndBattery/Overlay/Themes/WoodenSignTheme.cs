using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace DontForgetTimeAndBattery.Overlay.Themes;

/// <summary>
/// Cozy hanging wooden farm sign: braided rope loops, seasonal wood plank frame,
/// brass nail heads, and a high-contrast dark inner plaque.
/// </summary>
public sealed class WoodenSignTheme : IOverlayTheme
{
    private static readonly Color DefaultCreamText = new(244, 230, 200);
    private static readonly Color OuterInk = new(34, 22, 16);
    private static readonly Color RopeColor = new(196, 164, 114);
    private static readonly Color RopeShadow = new(92, 68, 42);
    private static readonly Color InnerPlaque = new(27, 22, 24);

    public OverlayThemeKind Kind => OverlayThemeKind.WoodenSign;

    public OverlayFrameInsets GetInsets(float scale)
    {
        int m = Math.Max(4, (int)MathF.Round(4f * scale));
        return new OverlayFrameInsets(m, m, m, m);
    }

    public Color ResolveTextColor(string? configuredHex, Color parsedUserColor, ThemeState state)
    {
        return OverlayConfigParser.IsDefaultWhite(configuredHex)
            ? DefaultCreamText
            : parsedUserColor;
    }

    public Color ResolveShadowColor(ThemeState state) => Color.Black * (0.80f * state.MasterOpacity);

    public Color ResolveIconOutlineColor(ThemeState state) => DefaultCreamText * (0.88f * state.MasterOpacity);

    public Color ResolveIconWellColor(ThemeState state) => Color.Black * (0.60f * state.MasterOpacity);

    public void DrawFrame(SpriteBatch batch, Rectangle box, ThemeState state, TextureCache textures)
    {
        float alpha = state.MasterOpacity;
        if (alpha <= 0.001f)
            return;

        Texture2D px = textures.Pixel;
        int unit = Math.Max(1, (int)MathF.Round(state.Scale));
        int border = Math.Max(3, (int)MathF.Round(3f * state.Scale));

        // 1. Subtle drop shadow
        Rectangle shadowRect = new(box.X + unit, box.Y + unit * 2, box.Width, box.Height);
        batch.Draw(px, shadowRect, Color.Black * (0.38f * alpha));

        // 2. Small braided hanging rope cords peeking from top-left and top-right
        int ropeInset = Math.Max(6, (int)MathF.Round(8f * state.Scale));
        int ropeW = Math.Max(2, unit * 2);
        int ropeH = Math.Max(3, (int)MathF.Round(4f * state.Scale));
        DrawRopeTab(batch, px, box.X + ropeInset, box.Y - ropeH, ropeW, ropeH, unit, alpha);
        DrawRopeTab(batch, px, box.Right - ropeInset - ropeW, box.Y - ropeH, ropeW, ropeH, unit, alpha);

        // 3. Seasonal wood plank border with procedural wood grain
        Color woodTint = GetSeasonalWoodTint(state.Season);
        batch.Draw(textures.WoodGrain, box, woodTint * alpha);

        // Top bevel highlight + bottom bevel shade on wood border
        batch.Draw(px, new Rectangle(box.X + unit, box.Y + unit, Math.Max(0, box.Width - unit * 2), unit), Color.White * (0.18f * alpha));
        batch.Draw(px, new Rectangle(box.X + unit, box.Bottom - unit * 2, Math.Max(0, box.Width - unit * 2), unit), Color.Black * (0.28f * alpha));

        // Outer crisp dark wood ink outline
        PrimitiveDraw.DrawRectBorder(batch, px, box, unit, OuterInk * alpha);

        // 4. High-contrast dark inner plaque so text stays crisp on bright summer grass and dark mines
        int innerInset = border + unit;
        Rectangle innerRect = new(
            box.X + innerInset,
            box.Y + innerInset,
            Math.Max(0, box.Width - innerInset * 2),
            Math.Max(0, box.Height - innerInset * 2)
        );
        if (innerRect.Width > 0 && innerRect.Height > 0)
        {
            float innerOpacity = Math.Clamp(Math.Max(state.BackgroundOpacity, 0.78f), 0f, 0.96f);
            batch.Draw(px, innerRect, InnerPlaque * (innerOpacity * alpha));
            PrimitiveDraw.DrawRectBorder(batch, px, innerRect, unit, OuterInk * (0.75f * alpha));
        }

        // 5. Two warm brass nail heads on top corners of the wooden border
        int nailSize = Math.Max(2, (int)MathF.Round(2f * state.Scale));
        int nailOffset = Math.Max(2, unit + 1);
        Color nailHead = state.AccentColor * alpha;
        Color nailShadow = OuterInk * (0.85f * alpha);

        DrawNail(batch, px, box.X + nailOffset, box.Y + nailOffset, nailSize, nailHead, nailShadow);
        DrawNail(batch, px, box.Right - nailOffset - nailSize, box.Y + nailOffset, nailSize, nailHead, nailShadow);
    }

    private static void DrawRopeTab(SpriteBatch batch, Texture2D px, int x, int y, int w, int h, int unit, float alpha)
    {
        batch.Draw(px, new Rectangle(x - unit, y, w + unit * 2, h), RopeShadow * alpha);
        batch.Draw(px, new Rectangle(x, y, w, h), RopeColor * alpha);
        batch.Draw(px, new Rectangle(x, y + h / 2, w, Math.Max(1, unit)), RopeShadow * (0.7f * alpha));
    }

    private static void DrawNail(SpriteBatch batch, Texture2D px, int x, int y, int size, Color head, Color shadow)
    {
        batch.Draw(px, new Rectangle(x + 1, y + 1, size, size), shadow);
        batch.Draw(px, new Rectangle(x, y, size, size), head);
    }

    private static Color GetSeasonalWoodTint(SeasonKind season) => season switch
    {
        SeasonKind.Spring => new Color(188, 140, 92),   // light warm oak
        SeasonKind.Summer => new Color(172, 118, 66),   // warm golden cedar
        SeasonKind.Fall => new Color(156, 88, 48),      // rich autumn amber
        _ => new Color(130, 138, 152)                   // cool winter slate-oak
    };
}
