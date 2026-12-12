using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace DontForgetTimeAndBattery.Overlay.Themes;

/// <summary>Accessibility preset: solid opaque black panel, crisp pure white border, pure white text.</summary>
public sealed class HighContrastTheme : IOverlayTheme
{
    public OverlayThemeKind Kind => OverlayThemeKind.HighContrast;

    public OverlayFrameInsets GetInsets(float scale)
    {
        int m = Math.Max(3, (int)MathF.Round(3f * scale));
        return new OverlayFrameInsets(m, m, m, m);
    }

    public Color ResolveTextColor(string? configuredHex, Color parsedUserColor, ThemeState state) => Color.White;

    public Color ResolveShadowColor(ThemeState state) => Color.Black * state.MasterOpacity;

    public Color ResolveIconOutlineColor(ThemeState state) => Color.White * state.MasterOpacity;

    public Color ResolveIconWellColor(ThemeState state) => Color.Black * state.MasterOpacity;

    public void DrawFrame(SpriteBatch batch, Rectangle box, ThemeState state, TextureCache textures)
    {
        float alpha = state.MasterOpacity;
        if (alpha <= 0.001f)
            return;

        int border = Math.Max(2, (int)MathF.Round(2f * state.Scale));
        batch.Draw(textures.Pixel, box, Color.Black * alpha);
        PrimitiveDraw.DrawRectBorder(batch, textures.Pixel, box, border, Color.White * alpha);
    }
}
