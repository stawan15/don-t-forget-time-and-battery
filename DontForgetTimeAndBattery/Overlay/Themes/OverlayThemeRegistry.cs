namespace DontForgetTimeAndBattery.Overlay.Themes;

/// <summary>Provides pre-allocated theme instances so theme lookup never allocates per frame.</summary>
public static class OverlayThemeRegistry
{
    private static readonly IOverlayTheme None = new NoneTheme();
    private static readonly IOverlayTheme WoodenSign = new WoodenSignTheme();
    private static readonly IOverlayTheme PaperNote = new PaperNoteTheme();
    private static readonly IOverlayTheme GlassCard = new GlassCardTheme();
    private static readonly IOverlayTheme Vanilla = new VanillaHudTheme();
    private static readonly IOverlayTheme HighContrast = new HighContrastTheme();

    /// <summary>Return the theme instance matching <paramref name="kind"/>.</summary>
    public static IOverlayTheme Get(OverlayThemeKind kind) => kind switch
    {
        OverlayThemeKind.None => None,
        OverlayThemeKind.PaperNote => PaperNote,
        OverlayThemeKind.GlassCard => GlassCard,
        OverlayThemeKind.Vanilla => Vanilla,
        OverlayThemeKind.HighContrast => HighContrast,
        _ => WoodenSign
    };
}
