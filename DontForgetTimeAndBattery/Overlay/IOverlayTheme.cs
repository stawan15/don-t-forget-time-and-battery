using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace DontForgetTimeAndBattery.Overlay;

/// <summary>Contract implemented by every built-in HUD overlay frame theme.</summary>
public interface IOverlayTheme
{
    /// <summary>Theme identifier.</summary>
    OverlayThemeKind Kind { get; }

    /// <summary>Extra border/decorative inset pixels needed around content padding at the given scale.</summary>
    OverlayFrameInsets GetInsets(float scale);

    /// <summary>Resolve text colour, allowing light-background themes (PaperNote, Vanilla) to default to dark ink.</summary>
    Color ResolveTextColor(string? configuredHex, Color parsedUserColor, ThemeState state);

    /// <summary>Resolve drop-shadow colour for text rendered on top of this theme.</summary>
    Color ResolveShadowColor(ThemeState state);

    /// <summary>Resolve battery icon outline colour so it stays readable on both light and dark frames.</summary>
    Color ResolveIconOutlineColor(ThemeState state);

    /// <summary>Resolve battery icon inner well colour.</summary>
    Color ResolveIconWellColor(ThemeState state);

    /// <summary>Draw the frame background and decorative trim for <paramref name="box"/>.</summary>
    void DrawFrame(SpriteBatch batch, Rectangle box, ThemeState state, TextureCache textures);
}
