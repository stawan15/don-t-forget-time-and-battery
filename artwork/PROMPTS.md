# Artwork Plan — Don't Forget Time & Battery

This document is the art brief for the mod's promotional images. It is written so you can
copy the **prompt blocks** straight into Gemini (or any image model) and get a consistent set.

**Tracking issue:** [#1](https://github.com/stawan15/don-t-forget-time-and-battery/issues/1)

> **The mod itself needs no artwork.** It draws the clock, the battery icon and the dark box
> entirely in code with the game's own font. These images are only for the GitHub page,
> the README and (later) Nexus Mods.

---

## 1. What we need

| # | File | Size | Format | Used for |
|---|------|------|--------|----------|
| 1 | `icon-512.png` | 512 × 512 | PNG, sRGB, opaque | Mod icon, Nexus thumbnail |
| 2 | `preview-1280x720.png` | 1280 × 720 | PNG | README hero image, Nexus first image |
| 3 | `banner-1280x640.png` | 1280 × 640 | PNG | GitHub social preview, Nexus header |
| 4 | `detail-overlay.png` | 900 × 500 | PNG | Close-up of the HUD panel (readability) |
| 5 | `toggle.gif` | 640 × 360 | GIF ≤ 5 MB | Short "on/off" demo |

Naming and folder layout:

```
artwork/
├─ prompts.md              ← this plan (prompts below)
├─ source/                 ← raw Gemini outputs, keep untouched
│  ├─ icon-raw.png
│  ├─ preview-raw.png
│  └─ banner-raw.png
└─ export/                 ← final files used on the web
   ├─ icon-512.png
   ├─ preview-1280x720.png
   ├─ banner-1280x640.png
   ├─ detail-overlay.png
   └─ toggle.gif
```

---

## 2. Visual identity

**Name:** Don't Forget Time & Battery
**Short name:** Time & Battery
**Tagline:** *Never lose track of time (or your charger).*
**Mood:** cozy late-night Stardew farmhouse — warm lamp light, dark blue night, chunky pixel art,
a quiet "one more day" feeling.

### Palette (use these exact hex values)

| Role | Hex | Notes |
|------|-----|-------|
| Night ink | `#1B1B26` | Backgrounds, outlines |
| Deep night | `#242436` | Secondary background |
| Night blue | `#3A4A6B` | Sky, shadows, window light |
| Warm cream | `#F4E6C8` | Paper, lamp light, highlights |
| Stardew gold | `#E8B45A` | Accents, wood trim, glow |
| HUD white | `#FFFFFF` | The overlay text |
| Charging green | `#78DC78` | Battery fill while charging |
| Low red | `#EB554B` | Battery fill at ≤ 20% |

### Style rules

- **Pixel art**, chunky blocks (think 32×32 sprites upscaled), hard edges, no anti-aliasing.
- Flat fills with a **single** soft glow source (a lamp or the laptop screen).
- Muted, warm, low-contrast palette; nothing neon except the green battery.
- Composition leaves **empty dark space** where the HUD panel goes — do **not** let the model
  draw the panel, the text, or the battery icon. We add those ourselves (section 4).
- No official Stardew Valley characters, sprites, logo or UI. "Inspired by", not copied.

### ⚠️ Golden rule: never let the AI write text

Image models almost always produce broken letters. Every prompt below asks for **no text**.
The clock, `%`, `AC` and the battery icon are composited afterwards with exact specs.

---

## 3. Prompt pack

Paste one block at a time. If your Gemini version accepts a reference image, feed the previous
output back with *"same palette, same pixel size, same lighting"* to keep the set consistent.

### P1 — Icon (512×512)

```
A square app icon in cozy pixel-art style, inspired by farming games but original.
A tiny wooden desk beside a dark window at night; a small laptop with a glowing screen,
a warm brass desk lamp, a round wall clock, and a single small green battery-shaped
glowing emblem on the desk. Dark navy background (#1B1B26, #242436), warm cream and
gold light (#F4E6C8, #E8B45A), one small green accent (#78DC78).
Chunky 32x32 pixel blocks, crisp hard edges, flat colors, subtle vignette,
centered composition with generous empty margin on all sides.
Absolutely no text, no letters, no numbers, no logos, no watermark, no HUD panel.
Square 1:1.
```

Negative prompt:

```
text, letters, numbers, watermark, logo, blurry, 3D render, photorealistic, smooth gradients,
anti-aliased edges, anime face, existing game sprites, Stardew Valley characters
```

### P2 — Preview screenshot (1280×720)

```
16:9 pixel-art game scene, original and cozy: a small farm at dusk seen from a slight
top-down angle. Wooden farmhouse with warm lit windows, tidy crop rows, a pond reflecting
early stars, a few lanterns, dark blue evening sky (#3A4A6B) with the first stars.
Muted warm palette (#1B1B26, #F4E6C8, #E8B45A, #78DC78).
The TOP-LEFT corner must be a calm, empty dark area (simple dark wood/sky, nothing detailed)
with roughly 320x90 pixels of clean space reserved for an overlay.
Chunky pixel art, hard edges, flat colors, no anti-aliasing, no characters in the foreground.
Absolutely no text, no numbers, no UI, no HUD boxes, no logos.
16:9, 1280x720.
```

### P3 — Social banner (1280×640)

```
Wide 2:1 pixel-art banner, cozy night farm scene. Right 45%: a warm farmhouse window with
a desk lamp and a small laptop, with a soft green battery glow. Left 55%: intentionally
calm, dark, low-detail sky and hillside, empty space reserved for a title.
Palette: #1B1B26, #242436, #3A4A6B, #F4E6C8, #E8B45A, #78DC78.
Chunky pixel blocks, hard edges, flat colors, no anti-aliasing.
No text, no letters, no logos, no watermark, no UI elements.
2:1, 1280x640.
```

### P4 — Overlay close-up (900×500)

```
A tight pixel-art close-up of a dark wooden desk at night: a laptop corner, a mug of tea,
a warm lamp glow, deep navy shadows (#1B1B26, #242436).
Leave a large clean dark rectangle across the upper-left third of the image,
plain and uncluttered, for a text overlay.
Chunky pixel art, crisp edges, flat colors. No text, no numbers, no UI, no logos.
16:9-ish, 900x500.
```

### P5 — Toggle GIF (storyboard, 3 frames)

Render three stills at 640×360, then assemble in any GIF tool at ~2 fps:

1. **Frame 1:** the farm scene from P2, no overlay, clock hidden.
2. **Frame 2:** same frame + the HUD panel fading in (composite, section 4), `18:42  96%`.
3. **Frame 3:** same frame, panel visible with `23:58  9%` in red to show the low-battery state.

Keep the loop short (2–3 s). Do not generate the GIF with AI; only the background still is AI.

---

## 4. Compositing the real overlay (do this by hand)

Draw the overlay on top in Photopea / Photoshop / Canva / Figma, or use the HTML mock
in `artwork/overlay-mock.html` and screenshot it. These are the mod's actual values, so the
image matches the game exactly.

### Panel

| Property | Value at 1× | At 4× (for 1280×720 art) |
|---|---|---|
| Background | `#000000` at **45%** opacity | same |
| Padding | 7 px | 28 px |
| Corner radius | 0 (sharp) | 0 |
| Distance from screen edge | 16 px | 64 px |
| Gap between clock and battery | 10 px | 40 px |
| Gap between icon and `%` | 5 px | 20 px |

### Clock text

- Font: any clean pixel/mono font (e.g. *Silkscreen*, *Press Start 2P*, or the game's own look).
- Colour: `#FFFFFF`
- Shadow: black at 75%, offset **1 px right + 1 px down** at 1× (4 px at 4×).
- Formats: `18:42` (24 h) or `6:42 PM` (12 h). Use `18:42` in the hero image.

### Battery icon

| Part | Value at 1× | At 4× |
|---|---|---|
| Outline size | 24 × 12 px | 96 × 48 px |
| Outline colour | white at **85%** | same |
| Border thickness | 1 px | 4 px |
| Inner well | black at 55% | same |
| Nub | 2 × 5 px, right side, white 85% | 8 × 20 px |
| Fill | white `#FFFFFF`; green `#78DC78` charging; red `#EB554B` at ≤ 20% | same |

### Copy for each image

| Image | Overlay text | Notes |
|---|---|---|
| Preview | `18:42   96%` | green fill, looks "healthy" |
| Detail | `18:42   96%` | larger crop, shows the icon clearly |
| Banner | `18:42   96%` | optional; title text is separate |
| GIF frame 3 | `23:58   9%` | red fill, sells the "don't forget" idea |

---

## 5. Optional title text

If you add the mod name to the banner/README image, use one of these:

- Font: **Silkscreen** or **Press Start 2P** (both free on Google Fonts).
- Title: `DON'T FORGET` on line 1, `TIME & BATTERY` on line 2, `#F4E6C8`.
- Tagline: `Never lose track of time (or your charger).` at ~50% size, `#E8B45A`.
- Keep 5% safe margin; GitHub crops social previews around the centre.

---

## 6. Export checklist

- [ ] PNG-24, sRGB, no JPEG artefacts (pixel art dies in JPEG).
- [ ] Icon is exactly 512×512 and looks readable at 64×64 (zoom out to check).
- [ ] Preview is exactly 1280×720; GitHub README renders at ~800 px wide.
- [ ] Banner is 1280×640 (GitHub social preview) — check the 2:1 crop.
- [ ] GIF under 5 MB, loops cleanly, no text flicker between frames.
- [ ] Text is sharp: composite the overlay **after** scaling the background, never scale the
      finished image up.
- [ ] No official Stardew Valley art, logo, character or font anywhere.
- [ ] If you publish on Nexus, mention that the background art is AI-generated.

---

## 7. Where each file goes

1. `preview-1280x720.png` → top of `README.md` (`![Preview](artwork/export/preview-1280x720.png)`).
2. `banner-1280x640.png` → GitHub **Settings → Social preview** upload.
3. `icon-512.png` → Nexus mod image / future mod-page icon.
4. `detail-overlay.png` → README "What it looks like" section.
5. `toggle.gif` → Nexus description and, if small enough, the README.

---

## 8. ภาษาไทย (สรุปสั้น ๆ)

- ตัวมอด **ไม่ต้องใช้ภาพเลย** เพราะวาดเวลากับไอคอนแบตด้วยโค้ดล้วน ๆ
- ภาพชุดนี้ใช้แค่หน้า GitHub / README / Nexus
- ภาพที่ต้องทำ: ไอคอน 512×512, ภาพพรีวิว 1280×720, แบนเนอร์ 1280×640, ภาพระยะใกล้, GIF สาธิต
- **ห้ามให้ AI เขียนตัวหนังสือ** เพราะจะเพี้ยน ให้สร้างภาพพื้นหลังเปล่า ๆ แล้วเอาไปแปะข้อความเอง
  ตามสเปกในหัวข้อ 4 (ฟอนต์ขาว `#FFFFFF`, กรอบดำ 45%, แบตเขียว `#78DC78`, แบตแดง `#EB554B`)
- โทนภาพ: ฟาร์มกลางคืนอบอุ่นสไตล์พิกเซลอาร์ต สีหลัก `#1B1B26` `#3A4A6B` `#F4E6C8` `#E8B45A`
- ข้อความในภาพ: `18:42  96%` (ปกติ) และ `23:58  9%` (แบตใกล้หมด)
- ห้ามลอกอาร์ต/โลโก้/ตัวละครจริงจาก Stardew Valley
