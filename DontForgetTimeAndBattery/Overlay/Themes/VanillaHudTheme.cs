using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace DontForgetTimeAndBattery.Overlay.Themes;

/// <summary>
/// Reuses Stardew Valley's runtime <see cref="Game1.menuTexture"/> 9-slice frame so the overlay
/// looks completely native without bundling or redistributing any game assets.
/// </summary>
public sealed class VanillaHudTheme : IOverlayTheme
{
    private static readonly Rectangle MenuBoxSource = new(0, 256, 60, 60);
    private static readonly Color VanillaInk = new(61, 30, 11);
    private static readonly Color VanillaHighlight = new(249, 219, 166);
    private static readonly Color FallbackParchment = new(235, 198, 138);
    private static readonly Color FallbackBorder = new(130, 74, 34);

    public OverlayThemeKind Kind => OverlayThemeKind.Vanilla;

    public OverlayFrameInsets GetInsets(float scale)
    {
        int m = Math.Max(5, (int)MathF.Round(5f * scale));
        return new OverlayFrameInsets(m, m, m, m);
    }

    public Color ResolveTextColor(string? configuredHex, Color parsedUserColor, ThemeState state)
    {
        return OverlayConfigParser.IsDefaultWhite(configuredHex)
            ? VanillaInk
            : parsedUserColor;
    }

    public Color ResolveShadowColor(ThemeState state) => VanillaHighlight * (0.65f * state.MasterOpacity);

    public Color ResolveIconOutlineColor(ThemeState state) => VanillaInk * (0.88f * state.MasterOpacity);

    public Color ResolveIconWellColor(ThemeState state) => VanillaInk * (0.20f * state.MasterOpacity);

    public void DrawFrame(SpriteBatch batch, Rectangle box, ThemeState state, TextureCache textures)
    {
        float alpha = state.MasterOpacity;
        if (alpha <= 0.001f)
            return;

        Texture2D? menuTex = Game1.menuTexture;
        if (menuTex is not null && !menuTex.IsDisposed)
        {
            int dstMargin = Math.Max(8, (int)MathF.Round(10f * state.Scale));
            PrimitiveDraw.DrawAtlasNineSlice(
                batch,
                menuTex,
                MenuBoxSource,
                box,
                srcMargin: 16,
                dstMargin: dstMargin,
                color: Color.White * alpha
            );
            return;
        }

        // Safe fallback if menuTexture is unavailable
        int border = Math.Max(2, (int)MathF.Round(2f * state.Scale));
        batch.Draw(textures.Pixel, box, FallbackParchment * alpha);
        PrimitiveDraw.DrawRectBorder(batch, textures.Pixel, box, border, FallbackBorder * alpha);
    }
}
