using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace DontForgetTimeAndBattery.Overlay.Themes;

/// <summary>
/// Cozy farmer's sticky note: warm cream paper, masking tape tab at top,
/// subtle ruled lines, notched torn bottom edge, and crisp dark ink text.
/// </summary>
public sealed class PaperNoteTheme : IOverlayTheme
{
    private static readonly Color PaperCream = new(244, 232, 204);
    private static readonly Color PaperBorder = new(184, 160, 122);
    private static readonly Color RuleLine = new(206, 190, 158);
    private static readonly Color TapeTint = new(230, 214, 174);
    private static readonly Color InkText = new(43, 33, 24);
    private static readonly Color LightHighlight = new(255, 250, 236);

    public OverlayThemeKind Kind => OverlayThemeKind.PaperNote;

    public OverlayFrameInsets GetInsets(float scale)
    {
        int h = Math.Max(3, (int)MathF.Round(3f * scale));
        int v = Math.Max(4, (int)MathF.Round(4f * scale));
        return new OverlayFrameInsets(h, v, h, v);
    }

    public Color ResolveTextColor(string? configuredHex, Color parsedUserColor, ThemeState state)
    {
        return OverlayConfigParser.IsDefaultWhite(configuredHex)
            ? InkText
            : parsedUserColor;
    }

    public Color ResolveShadowColor(ThemeState state) => LightHighlight * (0.55f * state.MasterOpacity);

    public Color ResolveIconOutlineColor(ThemeState state) => InkText * (0.85f * state.MasterOpacity);

    public Color ResolveIconWellColor(ThemeState state) => InkText * (0.18f * state.MasterOpacity);

    public void DrawFrame(SpriteBatch batch, Rectangle box, ThemeState state, TextureCache textures)
    {
        float alpha = state.MasterOpacity;
        if (alpha <= 0.001f)
            return;

        Texture2D px = textures.Pixel;
        int unit = Math.Max(1, (int)MathF.Round(state.Scale));
        int notchH = Math.Max(2, unit * 2);

        // Soft paper drop shadow
        Rectangle shadowRect = new(box.X + unit * 2, box.Y + unit * 2, box.Width, Math.Max(1, box.Height - notchH));
        batch.Draw(px, shadowRect, Color.Black * (0.30f * alpha));

        // Main cream note body (keep high opacity so dark ink stays readable on night/mine scenes)
        float paperAlpha = Math.Clamp(Math.Max(0.92f, state.BackgroundOpacity), 0.85f, 1f) * alpha;
        Rectangle bodyRect = new(box.X, box.Y, box.Width, Math.Max(1, box.Height - notchH));
        batch.Draw(px, bodyRect, PaperCream * paperAlpha);

        // Torn-edge tooth strip along bottom
        int toothStep = Math.Max(4, (int)MathF.Round(6f * state.Scale));
        int toothY = bodyRect.Bottom;
        for (int x = box.X; x < box.Right; x += toothStep)
        {
            int toothW = Math.Min(toothStep - unit, box.Right - x);
            if (toothW > 0)
                batch.Draw(px, new Rectangle(x, toothY, toothW, notchH), PaperCream * paperAlpha);
        }

        // Faint notebook horizontal rule lines
        int lineStep = Math.Max(8, (int)MathF.Round(10f * state.Scale));
        for (int y = box.Y + lineStep; y < bodyRect.Bottom - unit * 2; y += lineStep)
            batch.Draw(px, new Rectangle(box.X + unit * 2, y, Math.Max(0, box.Width - unit * 4), unit), RuleLine * (0.45f * alpha));

        // Crisp paper outline (top, left, right)
        batch.Draw(px, new Rectangle(box.X, box.Y, box.Width, unit), PaperBorder * alpha);
        batch.Draw(px, new Rectangle(box.X, box.Y, unit, bodyRect.Height), PaperBorder * alpha);
        batch.Draw(px, new Rectangle(box.Right - unit, box.Y, unit, bodyRect.Height), PaperBorder * alpha);

        // Translucent masking tape strip centered across top edge
        int tapeW = Math.Clamp(box.Width / 4, Math.Max(18, (int)(22 * state.Scale)), Math.Max(28, (int)(44 * state.Scale)));
        int tapeH = Math.Max(5, (int)MathF.Round(6f * state.Scale));
        Rectangle tapeRect = new(box.X + (box.Width - tapeW) / 2, box.Y - tapeH / 2, tapeW, tapeH);
        batch.Draw(px, tapeRect, TapeTint * (0.86f * alpha));
        PrimitiveDraw.DrawRectBorder(batch, px, tapeRect, unit, PaperBorder * (0.55f * alpha));
    }
}
