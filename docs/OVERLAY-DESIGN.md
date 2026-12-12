# Overlay Design Plan — More Than Numbers

Status: **proposal** (nothing implemented yet)
**Tracking issue:** [#3](https://github.com/stawan15/don-t-forget-time-and-battery/issues/3)
Goal: make the in-game overlay feel like a cosy part of Stardew Valley, not a debug readout,
without hurting readability or performance.

---

## 1. Design goals

1. **Readable first.** One glance, day or night, at 1× scale on a 1080p screen.
2. **Fits the game.** Warm, chunky, pixel-art friendly. No modern flat-UI glass unless chosen.
3. **More than digits.** At least one visual element that communicates state without reading text.
4. **Cheap to draw.** Primitives and cached textures only; no per-frame allocations.
5. **Optional.** Defaults stay close to today's look; every extra is a config toggle.

---

## 2. Theme options

Pick one as the default. All four share the same layout engine, so switching is a config value.

### A. Cozy Wooden Sign — *recommended*

A small hanging wooden plaque, like the farm signs in game. Rope in the top-left corner,
two nail heads, warm wood grain, cream text.

```
   ╭───────────────────╮
   │ ◔ 18:42   ▮▮▮▯ 96% │   ← rope + nails, wood border
   ╰───────────────────╯
```

- Best fit for Stardew's art style.
- Seasonal wood tint: spring light oak, summer warm, fall amber, winter cool grey.
- Risk: too much texture hurts contrast → keep the inner panel near-solid dark.

### B. Paper Note

A torn sticky note with a piece of tape, dark ink text. Cute, "farmer's to-do list" vibe.

```
   ┌ ─ ─ ─ ─ ─ ─ ─ ┐
     18:42   96%
   └ ─ ─ ─ ─ ─ ─ ─ ┘
```

- Cheapest to draw (two rounded rects + a few notches).
- Contrast is the hard part: needs dark text on cream, which fights night scenes.

### C. Glass Card

Rounded translucent card, thin light border, soft shadow, crisp white text.

```
   ╭────────────────╮
   │ 18:42   ▮▮▮▯ 96%│
   ╰────────────────╯
```

- Most readable in every scene, most "modern".
- Least Stardew-like. Good accessibility option.

### D. Vanilla HUD

Reuse the game's own 9-slice menu texture (`Game1.menuTexture`) and small font, so it looks
like ConcernedApe shipped it.

- Zero custom art, instantly native.
- Textures are copyrighted game assets: use at runtime, never bundle or redistribute.
- Less room for personality.

---

## 3. Feature modules ("more than numbers")

Each is independent and can ship in any order.

| # | Module | What it adds | Effort |
|---|--------|--------------|--------|
| 1 | **Mini analog clock** | 20 px clock face with real hour/minute hands, drawn with rects/arcs | S |
| 2 | **Day-phase icon** | Sun / sunrise / sunset / moon icon based on real time, tinted by phase | S |
| 3 | **Battery styles** | `Segments` (4 cells), `Bar`, `Donut`, `Text` | M |
| 4 | **Charging bolt** | Small bolt + slow pulse while charging | S |
| 5 | **Low-battery pulse** | Icon breathes and gains a "LOW" tag at ≤ threshold (not colour-only) | S |
| 6 | **Bedtime countdown** | Set `23:30`; shows "1:20 left" + thin progress bar, amber < 30 min, red < 10 | M |
| 7 | **Break reminder** | Every N minutes, a teacup icon + "stretch" for 20 s | S |
| 8 | **Entrance animation** | Fade or 8 px slide when toggled on | S |
| 9 | **Seasonal accent** | Tiny sakura / sun / leaf / snowflake from the **in-game** season | S |
| 10 | **Custom frame PNG** | Optional 9-slice frame texture with configurable margins | M |
| 11 | **Second clock** | Optional second timezone row (e.g. for friends abroad) | M |

"Effort": S ≈ under an hour, M ≈ 1–2 hours including config + menu entries.

### Why the bedtime countdown is the sleeper feature

The mod's whole point is *don't forget time*. A number tells you what time it is;
a countdown tells you **how much time you have left**. That is the emotional feature:
`23:58  9%  ·  bedtime in 2 min` is far more useful than `23:58`.

---

## 4. Recommended combo

**Wooden Sign + analog clock + day-phase icon + segmented battery + bedtime countdown.**

That is one compact line:

```
╭──────────────────────────────╮
│ ◔ 18:42  ▮▮▮▯ 96%  ⏳ 1:20    │
╰──────────────────────────────╯
```

- `◔` = mini analog clock (or sun/moon), 20 px.
- `▮▮▮▯` = four battery cells, green while charging, red at ≤ 20%.
- `⏳ 1:20` = time left until bedtime, hidden when the countdown is off.
- Everything fits in ~240 px at 1×, so it stays out of the way.

---

## 5. Config proposal

Existing keys stay; everything new is additive and defaults to the current behaviour.

```jsonc
{
  // existing
  "Enabled": true,
  "ToggleKey": "F8",
  "ShowTime": true,
  "Use24HourClock": true,
  "ShowSeconds": false,
  "ShowBattery": true,
  "ShowBatteryIcon": true,
  "ShowAcWhenNoBattery": true,
  "Position": "TopLeft",
  "OffsetX": 16,
  "OffsetY": 16,
  "Scale": 1.0,
  "BackgroundOpacity": 0.45,
  "TextColor": "#FFFFFF",
  "LowBatteryThreshold": 20,
  "BatteryRefreshSeconds": 30,

  // new — appearance
  "Theme": "WoodenSign",          // WoodenSign | PaperNote | GlassCard | Vanilla
  "AccentColor": "#E8B45A",
  "ShowDayPhaseIcon": true,       // sun/moon next to the clock
  "ShowAnalogClock": false,       // mini clock face instead of the day-phase icon
  "BatteryStyle": "Segments",     // Segments | Bar | Donut | Text
  "Animation": "Fade",            // None | Fade | Slide
  "SeasonalAccent": true,         // uses the in-game season

  // new — helpers
  "Bedtime": "23:30",             // empty string disables the countdown
  "ShowBedtimeCountdown": true,
  "BreakIntervalMinutes": 45,     // 0 disables the reminder
  "ShowSecondClock": false,
  "SecondClockLabel": "BKK",
  "SecondClockOffsetHours": 0,

  // new — advanced
  "CustomFrameTexture": "",       // e.g. "assets/frame.png"
  "FrameMargins": 8               // 9-slice margin in pixels
}
```

Generic Mod Config Menu gets sections: **Display**, **Theme**, **Helpers**, **Layout**, **Battery**.

---

## 6. Implementation plan

### Phase 1 — theme engine (the foundation)

- Refactor `HudRenderer` into:
  - `OverlayLayout` (measures text/icon sizes, returns a box rect),
  - `IOverlayTheme` with `DrawFrame(SpriteBatch, Rectangle box, ThemeState state)`,
  - `ThemeState` { isNight, season, charging, lowBattery, accentColor }.
- Implement **Wooden Sign** and **Glass Card** first (one decorative, one safe fallback).
- Add `TextureCache` for the 1×1 pixel, rounded corners and generated wood grain.
- Keep the current flat style as `Theme: "None"` for backward compatibility.

### Phase 2 — information modules

- Mini analog clock and day-phase icon (draw with `PrimitiveDraw` helpers).
- Battery styles: `Segments`, `Bar`, `Donut`.
- Charging bolt + low-battery pulse.
- Entrance fade/slide (animate `opacity`/`offset` over ~150 ms in `UpdateTicked`).

### Phase 3 — helpers and polish

- Bedtime countdown (parse `"HH:mm"` once, recompute label at most once per second).
- Break reminder (track elapsed real minutes; show a cup for 20 s).
- Seasonal accent from `Game1.currentSeason` (fall back to real month when no save).
- Custom frame PNG via `Helper.ModContent.Load<Texture2D>`, 9-slice with `FrameMargins`.
- GMCM wiring + `config.json` migration for the new fields.

### Phase 4 — ship

- Update README with screenshots per theme.
- Bump to `1.1.0`, tag, build zip, publish release.
- Optional: Nexus page.

Estimated total: **2–3 evenings** for Phases 1–3, plus testing.

---

## 7. Technical notes

- **No new dependencies.** Rectangles, a cached 1×1 texture and the game's `smallFont` cover
  everything; custom PNGs are optional.
- **Pixel-perfect:** round all positions to integers, draw at `SamplerState.PointClamp`
  (SMAPI already opens the HUD batch that way).
- **Allocation-free draw:** build the display string only when the visible second changes;
  cache measured sizes per string. Never `string.Format` every frame.
- **Textures:** create once per `GraphicsDevice`, dispose on `Game1.Exiting`/`ReturningToTitle`.
- **Config safety:** unknown `Theme`/`BatteryStyle` values fall back to `WoodenSign`/`Segments`
  instead of throwing, so a typo never bricks the HUD.
- **Timezones:** use `DateTimeOffset.Now.ToOffset(...)` for the second clock, never manual DST math.
- **Multiplayer:** purely cosmetic and client-side; no sync, no save data.
- **macOS:** no platform-specific code in the renderer; the only OS-specific parts remain the
  battery readers.

---

## 8. Accessibility & performance

- Never encode meaning in colour alone: the low state also gets a bolt-off icon and a `LOW` tag.
- `Scale` already goes to 3×; add a `HighContrast` preset (solid black panel, pure white text).
- Keep the panel ≤ 30% of screen height; no full-screen vignette.
- Target: **< 0.1 ms per frame** added on a mid-range laptop (measure with a stopwatch around
  the draw call while developing; remove the measurement before release).

---

## 9. Acceptance criteria

- [ ] `Theme` switches between at least Wooden Sign, Glass Card and the current flat look at runtime.
- [ ] Every new element is off by default except the frame theme and day-phase icon.
- [ ] The overlay is still readable on a bright summer day scene and a dark mine level.
- [ ] Bedtime countdown handles midnight rollover (`23:50` → `00:10` shows `0:20`).
- [ ] Battery `Segments` matches the numeric value at 0/25/50/75/100 %.
- [ ] No per-frame allocations in the HUD draw path (verified with a debug counter).
- [ ] `config.json` from 1.0.0 loads without errors and keeps the old appearance.
- [ ] Build is 0 warnings, and the release zip still contains only `manifest.json` + DLL + assets.

---

## 10. สรุปภาษาไทย

- ตอนนี้ overlay เป็นแค่ตัวเลขบนกล่องดำ → แผนนี้ทำให้มันเป็น "ของตกแต่ง" ในเกม
- เลือกธีมได้ 4 แบบ: **ป้ายไม้ (แนะนำ)**, กระดาษโน้ต, การ์ดกระจก, และสไตล์ดั้งเดิมของเกม
- ฟีเจอร์ที่มากกว่าตัวเลข: นาฬิกาเข็มเล็ก, ไอคอนพระอาทิตย์/พระจันทร์ตามเวลาจริง,
  แบตแบบ 4 ช่อง, สายฟ้าตอนชาร์จ, แบตใกล้หมดเต้นเบา ๆ, **นับถอยหลังเวลาเข้านอน**,
  เตือนพักสายตา, แอนิเมชันตอนเปิด, ลายตามฤดูกาล, กรอบ PNG ของตัวเอง
- ฟีเจอร์ที่แนะนำที่สุดคือ **นับถอยหลังเวลาเข้านอน** เพราะบอก "เหลืออีกกี่นาที" ไม่ใช่แค่ "กี่โมง"
- ค่า config ใหม่ทั้งหมดเป็นแบบเสริม ปิดไว้ก่อนได้ และของเดิมยังใช้ได้เหมือนเดิม
- แผนทำ 4 ระยะ: ระบบธีม → โมดูลข้อมูล → ตัวช่วย/โพลิช → ปล่อยเวอร์ชัน 1.1.0
- ใช้เวลา roughly 2–3 คืน และไม่ต้องเพิ่มไลบรารีใหม่
