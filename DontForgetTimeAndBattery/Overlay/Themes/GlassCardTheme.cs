using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace DontForgetTimeAndBattery.Overlay.Themes;

/// <summary>
/// Modern rounded translucent card with soft shadow, thin luminous border,
/// and subtle top edge highlight — crisp readability in every scene.
/// </summary>
public sealed class GlassCardTheme : IOverlayTheme
{
    private static readonly Color GlassTint = new(18, 20, 32);

    public OverlayThemeKind Kind => OverlayThemeKind.GlassCard;

    public OverlayFrameInsets GetInsets(float scale)
    {
        int h = Math.Max(3, (int)MathF.Round(3f * scale));
        int v = Math.Max(2, (int)MathF.Round(2f * scale));
        return new OverlayFrameInsets(h, v, h, v);
    }

    public Color ResolveTextColor(string? configuredHex, Color parsedUserColor, ThemeState state) => parsedUserColor;

    public Color ResolveShadowColor(ThemeState state) => Color.Black * (0.75f * state.MasterOpacity);

    public Color ResolveIconOutlineColor(ThemeState state) => Color.White * (0.88f * state.MasterOpacity);

    public Color ResolveIconWellColor(ThemeState state) => Color.Black * (0.55f * state.MasterOpacity);

    public void DrawFrame(SpriteBatch batch, Rectangle box, ThemeState state, TextureCache textures)
    {
        float alpha = state.MasterOpacity;
        if (alpha <= 0.001f)
            return;

        int unit = Math.Max(1, (int)MathF.Round(state.Scale));
        int radius = Math.Max(4, (int)MathF.Round(6f * state.Scale));

        // Soft drop shadow
        Rectangle shadowRect = new(box.X, box.Y + unit * 2, box.Width, box.Height);
        PrimitiveDraw.DrawRoundedRect(batch, textures, shadowRect, radius, Color.Black * (0.30f * alpha), Color.Transparent, 0);

        // Frosted dark glass body + thin luminous border
        float fillAlpha = Math.Clamp(Math.Max(state.BackgroundOpacity, 0.58f), 0f, 0.92f) * alpha;
        Color borderColor = Color.White * (0.30f * alpha);
        PrimitiveDraw.DrawRoundedRect(batch, textures, box, radius, GlassTint * fillAlpha, borderColor, unit);

        // Subtle top rim reflection sheen
        int sheenW = Math.Max(0, box.Width - radius * 2);
        if (sheenW > 0)
            batch.Draw(textures.Pixel, new Rectangle(box.X + radius, box.Y + unit, sheenW, unit), Color.White * (0.14f * alpha));
    }
}
