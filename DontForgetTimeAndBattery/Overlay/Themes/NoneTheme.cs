using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace DontForgetTimeAndBattery.Overlay.Themes;

/// <summary>Exact 1.0.0 flat dark rectangle theme (zero extra borders or insets).</summary>
public sealed class NoneTheme : IOverlayTheme
{
    public OverlayThemeKind Kind => OverlayThemeKind.None;

    public OverlayFrameInsets GetInsets(float scale) => OverlayFrameInsets.Zero;

    public Color ResolveTextColor(string? configuredHex, Color parsedUserColor, ThemeState state) => parsedUserColor;

    public Color ResolveShadowColor(ThemeState state) => Color.Black * (0.75f * state.MasterOpacity);

    public Color ResolveIconOutlineColor(ThemeState state) => Color.White * (0.85f * state.MasterOpacity);

    public Color ResolveIconWellColor(ThemeState state) => Color.Black * (0.55f * state.MasterOpacity);

    public void DrawFrame(SpriteBatch batch, Rectangle box, ThemeState state, TextureCache textures)
    {
        float alpha = state.BackgroundOpacity * state.MasterOpacity;
        if (alpha <= 0.001f)
            return;

        batch.Draw(textures.Pixel, box, Color.Black * alpha);
    }
}
