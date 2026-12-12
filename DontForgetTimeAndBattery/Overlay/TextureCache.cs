using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace DontForgetTimeAndBattery.Overlay;

/// <summary>
/// Lazily generates and caches all procedural pixel-art textures once per <see cref="GraphicsDevice"/>
/// so the HUD draw loop performs zero allocations and needs zero bundled image files.
/// </summary>
public sealed class TextureCache : IDisposable
{
    private GraphicsDevice? _device;

    public Texture2D Pixel { get; private set; } = null!;
    public Texture2D WoodGrain { get; private set; } = null!;
    public Texture2D RoundedCorner { get; private set; } = null!;
    public Texture2D RoundedBorder { get; private set; } = null!;
    public Texture2D ClockFace { get; private set; } = null!;

    public Texture2D DaySunrise { get; private set; } = null!;
    public Texture2D DaySun { get; private set; } = null!;
    public Texture2D DaySunset { get; private set; } = null!;
    public Texture2D DayMoon { get; private set; } = null!;

    public Texture2D ChargingBolt { get; private set; } = null!;
    public Texture2D LowWarningIcon { get; private set; } = null!;
    public Texture2D Hourglass { get; private set; } = null!;
    public Texture2D Teacup { get; private set; } = null!;

    public Texture2D SeasonSpring { get; private set; } = null!;
    public Texture2D SeasonSummer { get; private set; } = null!;
    public Texture2D SeasonFall { get; private set; } = null!;
    public Texture2D SeasonWinter { get; private set; } = null!;

    /// <summary>Ensure all cached textures exist and match the current <see cref="GraphicsDevice"/>.</summary>
    public bool EnsureInitialized(GraphicsDevice? device)
    {
        if (device is null || device.IsDisposed)
            return false;

        if (ReferenceEquals(this._device, device) && this.Pixel is not null && !this.Pixel.IsDisposed)
            return true;

        this.Dispose();
        this._device = device;

        this.Pixel = CreateSolid(device, 1, 1, Color.White);
        this.WoodGrain = CreateWoodGrain(device);
        this.RoundedCorner = CreateRoundedCornerMask(device, 6, borderOnly: false);
        this.RoundedBorder = CreateRoundedCornerMask(device, 6, borderOnly: true);
        this.ClockFace = CreateClockFace(device);

        this.DaySunrise = CreateFromArt(device, SunriseArt, MapDayPalette);
        this.DaySun = CreateFromArt(device, SunArt, MapDayPalette);
        this.DaySunset = CreateFromArt(device, SunsetArt, MapDayPalette);
        this.DayMoon = CreateFromArt(device, MoonArt, MapDayPalette);

        this.ChargingBolt = CreateFromArt(device, BoltArt, MapMonoIcon);
        this.LowWarningIcon = CreateFromArt(device, LowWarnArt, MapMonoIcon);
        this.Hourglass = CreateFromArt(device, HourglassArt, MapHourglassPalette);
        this.Teacup = CreateFromArt(device, TeacupArt, MapTeacupPalette);

        this.SeasonSpring = CreateFromArt(device, SpringArt, MapSeasonPalette);
        this.SeasonSummer = CreateFromArt(device, SummerArt, MapSeasonPalette);
        this.SeasonFall = CreateFromArt(device, FallArt, MapSeasonPalette);
        this.SeasonWinter = CreateFromArt(device, WinterArt, MapSeasonPalette);

        return true;
    }

    public Texture2D GetDayPhaseTexture(DayPhase phase) => phase switch
    {
        DayPhase.Sunrise => this.DaySunrise,
        DayPhase.Day => this.DaySun,
        DayPhase.Sunset => this.DaySunset,
        _ => this.DayMoon
    };

    public Texture2D GetSeasonTexture(SeasonKind season) => season switch
    {
        SeasonKind.Spring => this.SeasonSpring,
        SeasonKind.Summer => this.SeasonSummer,
        SeasonKind.Fall => this.SeasonFall,
        _ => this.SeasonWinter
    };

    public void Dispose()
    {
        SafeDispose(this.Pixel);
        SafeDispose(this.WoodGrain);
        SafeDispose(this.RoundedCorner);
        SafeDispose(this.RoundedBorder);
        SafeDispose(this.ClockFace);
        SafeDispose(this.DaySunrise);
        SafeDispose(this.DaySun);
        SafeDispose(this.DaySunset);
        SafeDispose(this.DayMoon);
        SafeDispose(this.ChargingBolt);
        SafeDispose(this.LowWarningIcon);
        SafeDispose(this.Hourglass);
        SafeDispose(this.Teacup);
        SafeDispose(this.SeasonSpring);
        SafeDispose(this.SeasonSummer);
        SafeDispose(this.SeasonFall);
        SafeDispose(this.SeasonWinter);
        this._device = null;
    }

    private static void SafeDispose(Texture2D? texture)
    {
        if (texture is not null && !texture.IsDisposed)
            texture.Dispose();
    }

    private static Texture2D CreateSolid(GraphicsDevice device, int width, int height, Color color)
    {
        Texture2D tex = new(device, width, height);
        Color[] data = new Color[width * height];
        Array.Fill(data, color);
        tex.SetData(data);
        return tex;
    }

    private static Texture2D CreateWoodGrain(GraphicsDevice device)
    {
        const int w = 32;
        const int h = 16;
        Texture2D tex = new(device, w, h);
        Color[] data = new Color[w * h];

        for (int y = 0; y < h; y++)
        {
            bool plankSeam = (y == 7 || y == 15);
            for (int x = 0; x < w; x++)
            {
                int wave = ((x * 3 + y * 5) % 11 == 0) ? -14 : (((x + y * 2) % 7 == 0) ? 10 : 0);
                int shade = plankSeam ? 196 : Math.Clamp(236 + wave, 200, 255);
                data[y * w + x] = new Color(shade, shade, shade, 255);
            }
        }

        tex.SetData(data);
        return tex;
    }

    private static Texture2D CreateRoundedCornerMask(GraphicsDevice device, int radius, bool borderOnly)
    {
        Texture2D tex = new(device, radius, radius);
        Color[] data = new Color[radius * radius];
        float rOuter = radius - 0.15f;
        float rInner = radius - 1.35f;

        // Top-left quadrant mask (rotated/flipped for other corners)
        for (int y = 0; y < radius; y++)
        {
            for (int x = 0; x < radius; x++)
            {
                float dx = (radius - 0.5f) - (x + 0.5f);
                float dy = (radius - 0.5f) - (y + 0.5f);
                float dist = MathF.Sqrt(dx * dx + dy * dy);
                bool inside = dist <= rOuter;
                bool draw = borderOnly ? (inside && dist >= rInner) : inside;
                data[y * radius + x] = draw ? Color.White : Color.Transparent;
            }
        }

        tex.SetData(data);
        return tex;
    }

    private static Texture2D CreateClockFace(GraphicsDevice device)
    {
        const int size = 20;
        Texture2D tex = new(device, size, size);
        Color[] data = new Color[size * size];
        float center = (size - 1) / 2f;

        Color rimDark = new(24, 24, 36, 235);
        Color rimLight = new(235, 225, 205, 230);
        Color dial = new(34, 36, 52, 225);
        Color tick = new(244, 230, 200, 220);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float dist = MathF.Sqrt(dx * dx + dy * dy);

                if (dist > 9.6f)
                    data[y * size + x] = Color.Transparent;
                else if (dist > 8.6f)
                    data[y * size + x] = rimDark;
                else if (dist > 7.4f)
                    data[y * size + x] = rimLight;
                else
                    data[y * size + x] = dial;
            }
        }

        // Cardinal tick marks at 12, 3, 6, 9
        data[3 * size + 9] = tick; data[3 * size + 10] = tick;
        data[16 * size + 9] = tick; data[16 * size + 10] = tick;
        data[9 * size + 3] = tick; data[10 * size + 3] = tick;
        data[9 * size + 16] = tick; data[10 * size + 16] = tick;

        tex.SetData(data);
        return tex;
    }

    private static Texture2D CreateFromArt(GraphicsDevice device, string[] rows, Func<char, Color> palette)
    {
        int height = rows.Length;
        int width = rows[0].Length;
        Texture2D tex = new(device, width, height);
        Color[] data = new Color[width * height];

        for (int y = 0; y < height; y++)
        {
            string row = rows[y];
            for (int x = 0; x < width; x++)
                data[y * width + x] = palette(row[x]);
        }

        tex.SetData(data);
        return tex;
    }

    /*********
    ** Pixel-art icon definitions
    *********/
    private static readonly string[] SunArt =
    {
        "......Y.......",
        "..Y...Y...Y...",
        "...Y..Y..Y....",
        ".....GGGG.....",
        "....GYYYYG....",
        "...GYYYYYYG...",
        ".YYGYYYYYYGYY.",
        "...GYYYYYYG...",
        "....GYYYYG....",
        ".....GGGG.....",
        "...Y..Y..Y....",
        "..Y...Y...Y...",
        "......Y.......",
        ".............."
    };

    private static readonly string[] SunriseArt =
    {
        "..............",
        "......Y.......",
        "...Y..Y..Y....",
        "..............",
        ".....OOOO.....",
        "....OYYYYO....",
        "..YOYYYYYYOY..",
        "...OYYYYYYO...",
        ".HHHHHHHHHHHH.",
        "..hhhhhhhhhh..",
        "....OOOOOO....",
        "..............",
        "..............",
        ".............."
    };

    private static readonly string[] SunsetArt =
    {
        "..............",
        "..............",
        "......O.......",
        "...O.....O....",
        ".....RRRR.....",
        "....ROOOOR....",
        "..OROOOOOORO..",
        "...ROYYYYOR...",
        ".HHHHHHHHHHHH.",
        "..rrrrrrrrrr..",
        "....OOOOOO....",
        "..............",
        "..............",
        ".............."
    };

    private static readonly string[] MoonArt =
    {
        "..............",
        ".....MMMM.....",
        "...MMMMMM..S..",
        "..MMMMM.......",
        "..MMMM........",
        ".MMMMM........",
        ".MMMMM.....S..",
        ".MMMMM........",
        "..MMMM........",
        "..MMMMM.......",
        "...MMMMMM.....",
        ".....MMMMMM...",
        "........MM....",
        ".............."
    };

    private static readonly string[] BoltArt =
    {
        "....#..",
        "...##..",
        "..##...",
        ".####..",
        ".#####.",
        "...##..",
        "..##...",
        ".##....",
        ".#....."
    };

    private static readonly string[] LowWarnArt =
    {
        "....#....",
        "...###...",
        "...###...",
        "..##.##..",
        "..##.##..",
        ".###.###.",
        ".#######.",
        "####.####",
        "#########"
    };

    private static readonly string[] HourglassArt =
    {
        ".CCCCCCCC.",
        "..GGGGGG..",
        "..GSSSSG..",
        "...GSSG...",
        "....GG....",
        "....SS....",
        "...G..G...",
        "..G.SS.G..",
        "..GSSSSG..",
        ".CCCCCCCC."
    };

    private static readonly string[] TeacupArt =
    {
        "....S...S.....",
        "...S...S......",
        "....S...S.....",
        "..............",
        ".CCCCCCCCCC...",
        ".CTTTTTTTTCCC.",
        ".CCCCCCCCCC.C.",
        ".CCCCCCCCCC.C.",
        "..CCCCCCCCCC..",
        "...CCCCCC.....",
        ".DDDDDDDDDD..."
    };

    private static readonly string[] SpringArt =
    {
        "...PP.....",
        "..PPPP.PP.",
        "...PPYPPP.",
        ".PP.YYPP..",
        "PPPPYY....",
        ".PP.PP.PP.",
        "....PPPP..",
        ".....PP..."
    };

    private static readonly string[] SummerArt =
    {
        "....Y.....",
        ".Y..Y..Y..",
        "...GGG....",
        "..GYYYG...",
        "YYGYYYGYY.",
        "..GYYYG...",
        "...GGG....",
        ".Y..Y..Y.."
    };

    private static readonly string[] FallArt =
    {
        "....O.....",
        "...OOO....",
        ".O.OOO.O..",
        "OOOOOOOOO.",
        ".OOROROO..",
        "..ORORO...",
        "....R.....",
        "....R....."
    };

    private static readonly string[] WinterArt =
    {
        "....W.....",
        ".B..W..B..",
        "..B.W.B...",
        "...BWB....",
        "WWWWWWWW..",
        "...BWB....",
        "..B.W.B...",
        ".B..W..B.."
    };

    private static Color MapMonoIcon(char c) => c == '#' ? Color.White : Color.Transparent;

    private static Color MapDayPalette(char c) => c switch
    {
        'Y' => new Color(255, 224, 118),
        'G' => new Color(232, 180, 90),
        'O' => new Color(244, 162, 97),
        'R' => new Color(231, 111, 81),
        'H' => new Color(232, 180, 90, 230),
        'h' => new Color(180, 128, 80, 180),
        'r' => new Color(176, 84, 78, 190),
        'M' => new Color(244, 230, 200),
        'S' => new Color(184, 208, 255),
        _ => Color.Transparent
    };

    private static Color MapHourglassPalette(char c) => c switch
    {
        'C' => new Color(232, 180, 90),
        'G' => new Color(235, 240, 250, 210),
        'S' => new Color(244, 230, 200),
        _ => Color.Transparent
    };

    private static Color MapTeacupPalette(char c) => c switch
    {
        'S' => new Color(244, 230, 200, 175),
        'C' => new Color(244, 230, 200),
        'T' => new Color(168, 110, 62),
        'D' => new Color(210, 185, 148),
        _ => Color.Transparent
    };

    private static Color MapSeasonPalette(char c) => c switch
    {
        'P' => new Color(255, 183, 197),
        'Y' => new Color(255, 224, 118),
        'G' => new Color(232, 180, 90),
        'O' => new Color(224, 122, 56),
        'R' => new Color(192, 74, 48),
        'W' => new Color(245, 250, 255),
        'B' => new Color(160, 212, 252),
        _ => Color.Transparent
    };
}
