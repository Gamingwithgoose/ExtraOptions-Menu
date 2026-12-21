## v0.3.7 - Sparkly Odds

Custom > Sparkly Odds now offers 1/300 (vanilla), 1/200, 1/150, 1/100, 1/50 and 1/25. Scaling uses the new base of 300; existing saved denominators remain intact.

## v0.3.6 — Monsterpatch December 20, 2026 native options tabs

ExtraOptions now integrates into the three native tabs instead of providing its own category list. Custom is the fourth tab, and all four buttons share the stock tab strip's measured width. The game's tab navigation and settings-opening behavior remain native.

Custom rows: Shiny Odds, EXP Rate, SATs Multiplier, World Zoom, Filter (None / DMG Filter / GBC Filter). The custom Filter row is now independent of the removed native Retro Filter row; the stock Pixel Filter remains in the original native tab.

The legacy Options Menu Layout configuration entries and layout INI do not control the new tab geometry. Existing gameplay/retro settings and their storage remain unchanged. The notes below describe older releases and experiments.

Validation: clean Release compile; offline Mono.Cecil patch of December 20 Assembly-CSharp.dll written and read successfully. In-game display and mouse/controller behavior still require testing. Build with build.bat and install the resulting single patcher; do not install the validation copy of Assembly-CSharp.dll.

# Monsterpatch Extra Options

Merged preloader patcher for Monsterpatch that combines the working Extra Options features into one DLL.

Release: **v0.1.3 (beta)**

Catch To Box has been removed; native storage handling is untouched. This version targets the beta. Unsupported old shiny denominators fall back to 1/200; supported settings are preserved. Source-level compatibility checked against the beta dump; in-game verification pending.

## What this patcher does

Monsterpatch Extra Options replaces the older separate option patchers with one preloader patcher:

- Shiny Odds option row
- EXP Rate option row
- SATs Multiplier option row
- Options menu layout/reflow for the latest game update

The latest game update added more vanilla Options menu rows, so this build reflows the menu around the new layout and includes the newer rows:

- Music
- SFX
- Fullscreen
- Resolution
- VSync
- Pixel Filter
- Shiny Odds
- EXP Rate
- SATs Multiplier
- Dim Light
- Battle Cam Move

## Important install note

Use only this merged patcher:

```text
BepInEx\patchers\Monsterpatch_ExtraOptions_Patcher.dll
```

Do not install the older separate option patchers at the same time, especially:

```text
Monsterpatch_ShinyOdds_Patcher.dll
Monsterpatch_ExpRates_Patcher.dll
Monsterpatch_CatchToBox_Patcher.dll
Monsterpatch_ZZZ_OptionsMenuLayout_Patcher.dll
```

Loading the old separate patchers together with this merged patcher can cause duplicate menu rows, conflicting shiny odds behavior, or layout issues.

## Features

### Catch To Box

Captured and hatched mons are moved to the Box when box space is available.

There is no longer a **Send To** Options menu row or Box/Town toggle. The Send To option was removed from the code. The behavior is Box-first when possible.

Config setting:

```ini
[Shiny Odds]
OddsDenominator = 200
```

Valid values:

```text
200, 150, 100, 50, 25
```

### EXP Rate

Adds an EXP Rate row to the Options menu.

Available choices:

```text
1x
1.5x
2x
2.5x
3x
```

Config settings:

```ini
[EXP Rate]
GlobalExpMultiplier = 1
```

The multiplier is applied immediately before the native EXP rounding call. At 1x the beta formula is unchanged.

### SATs Multiplier

Adds a SATs Multiplier row with 1x (vanilla), 2x and 3x. Scales positive amounts entering GameScript.AddSATS(int), including sales and rewards. Purchases and other negative amounts remain unchanged; the native 999999 wallet cap remains active. The setting is persisted in the same config. Existing balances are not multiplied.

```ini
[SATs Multiplier]
GlobalSatsMultiplier = 1
```

### Options menu layout

The Options menu layout is updated for the latest game update. It reflows the vanilla rows and the added Shiny Odds / EXP Rate / SATs Multiplier rows so the menu stays aligned with the new Dim Light and Battle Cam Move options.

Default v0.1.3 layout settings:

```ini
[Options Menu Layout]
Enabled = true
AutoCenter = true
ReflowVanillaRows = true
RowSpacing = 16
MinRowSpacing = 0
MaxRowSpacing = 24
VerticalOffset = 17
AutoLiftExtraRows = false
ExtraRowLift = 0
```

## Config file

The config is created here after the game starts once with the patcher installed:

```text
BepInEx\config\goose.monsterpatch.extraoptions.cfg
```

This source package also includes a copy of the default config at:

```text
goose.monsterpatch.extraoptions.cfg
config\goose.monsterpatch.extraoptions.cfg
```

If you already have an old config from a previous Extra Options build, delete the old config once and let this build regenerate it:

```text
BepInEx\config\goose.monsterpatch.extraoptions.cfg
```

## Default config

```ini
## Monsterpatch Extra Options
## Plugin GUID: goose.monsterpatch.extraoptions
## This single preloader patcher replaces the separate Shiny Odds, EXP Rates, and Options Layout patchers.
## Put Monsterpatch_ExtraOptions_Patcher.dll in BepInEx\patchers.

[General]

## Enables the custom Options menu rows for Shiny Odds, EXP Rate and SATs Multiplier.
# Setting type: Boolean
# Default value: true
PatchOptionsMenu = true

[Shiny Odds]

## Shiny odds denominator. Valid values: 200, 150, 100, 50, 25
# Setting type: Int32
# Default value: 200
OddsDenominator = 200

[EXP Rate]

## Global EXP multiplier. Valid values: 1, 1.5, 2, 2.5, 3
# Setting type: Single
# Default value: 1
GlobalExpMultiplier = 1

[SATs Multiplier]

## Positive SATs income multiplier. Valid values: 1, 2, 3
# Setting type: Int32
# Default value: 1
GlobalSatsMultiplier = 1

[Options Menu Layout]

## Enables the extra options menu layout reflow. Updated for the latest Dim Light and Battle Cam Move rows.
# Setting type: Boolean
# Default value: true
Enabled = true

## Centers rows around the captured vanilla menu center.
# Setting type: Boolean
# Default value: true
AutoCenter = true

## If false, layout only reflows when custom rows exist.
# Setting type: Boolean
# Default value: true
ReflowVanillaRows = true

## Vertical spacing between option rows.
# Setting type: Single
# Default value: 18
RowSpacing = 16

## Minimum row spacing clamp.
# Setting type: Single
# Default value: 12
MinRowSpacing = 0

## Maximum row spacing clamp.
# Setting type: Single
# Default value: 24
MaxRowSpacing = 24

## Extra vertical offset applied after centering.
# Setting type: Single
# Default value: 0
VerticalOffset = 17

## Automatically lifts the menu when extra rows are present.
# Setting type: Boolean
# Default value: false
AutoLiftExtraRows = false

## Lift amount per extra row.
# Setting type: Single
# Default value: 0
ExtraRowLift = 0

[Debug]

## Enables console logging for Extra Options.
# Setting type: Boolean
# Default value: true
DebugLogging = true
```

## Building from source

Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0), pull the repository, and double-click `build.bat` in the repository root. The builder targets .NET Framework 4.7.2, uses a local Mono.Cecil.dll when available, and otherwise restores Mono.Cecil 0.11.5 and the framework reference assemblies from NuGet. Internet access may be required for the first restore.

The finished DLL is written to:

```text
release\BepInEx\patchers\Monsterpatch_ExtraOptions_Patcher.dll
```

Copy the `BepInEx` folder from `release` into the game's root folder, merging folders and replacing the existing mod DLL if prompted. The builder does not package BepInEx itself or overwrite existing game configuration. A successful build removes the obsolete flat release DLL from earlier builder versions. Build details are saved to `build.log`. For non-interactive builds, run `build.bat --no-pause`.

## Troubleshooting

### The Options menu still looks wrong

Delete the old config once so the v0.1.3 defaults regenerate:

```text
BepInEx\config\goose.monsterpatch.extraoptions.cfg
```

Then restart the game.

### Shiny odds do not seem to change

Make sure the old standalone shiny patcher is not installed:

```text
BepInEx\patchers\Monsterpatch_ShinyOdds_Patcher.dll
```

Only this merged patcher should be installed.

Also remember that shiny odds apply to newly generated mons. Existing party, box, or town mons will not change retroactively.

### Duplicate rows appear

Remove old separate option patchers from `BepInEx\patchers` and keep only:

```text
Monsterpatch_ExtraOptions_Patcher.dll
```

## Categorized Options (v0.3.3)

Options opens to Audio/Video, Gameplay, and Custom where available. Back returns to the category list; Confirm saves and exits. Every fresh opening resets the category selection. The category buttons are outside the native GridLayoutGroup so their geometry is not overwritten by Unity.

Build the patcher with build.bat. Install only Release\BepInEx\patchers\Monsterpatch_ExtraOptions_Patcher.dll (requires BepInEx 5). 


### Retro Filter
The native Retro Filter appears under Custom when the game exposes retroFilterText. Versions without the native row remain supported. This change does not recreate the filter if the game removes it.

### Three-mode filter test
Custom > Filter cycles None, MP Retro, GBC Retro. GBC is an experimental procedural LCD grid overlay, not a full Libretro shader port. Native MP Retro remains required. Selection is saved immediately.

### Filter test follow-up
Custom navigation follows native sibling order. The rejected GBC screen-door overlay is disabled pending source-pixel shader implementation; GBC selection currently displays unfiltered graphics.

Retro Filter controller navigation: identify left/right via native click bindings; use world X coordinates for other rows.

### GBC camera shader test
Windows Unity 2022.3.37f1 shader bundle embedded in patcher. GBC Retro uses a camera OnRenderImage blit with source-cell sampling, LCD color mixing and antialiased cell boundaries; no screen-door overlay. Initial source height 270 is provisional. This is a simplified effect, not the original seven-pass preset. Native MP Retro remains dependent on game shaders. Camera attachment, appearance and scene transitions require in-game testing. Shader source and Unity bundle builder are in GBCShaderBuild.

GBC bundle compatibility fix: enable com.unity.modules.assetbundle and imageconversion in the Unity build project. Rebuilt with Unity 2022.3.37f1; previous missing-module warnings absent. Runtime loading still requires verification.

GBC sharpness test: sample original frame UV instead of resampling onto a provisional 270-line grid; reduce LCD gap contrast, color mixing and black-level lift. Cell spacing remains provisional; visual alignment and appearance need testing.

GBC contrast test: retain original frame sampling, increase cell gap width and contrast, add mild LCD color mixing. Grid resolution remains provisional; not a faithful seven-pass port.

GBC alignment test: preserved verified copies of the previous visible 270-height DLL, shader, bundle and runtime source outside the repository in RetroFilter-Preservation/Working-GBC-270-visible. Changed only logical height to 180 (320x180 at 16:9), retaining sharp sampling and contrast. This is a provisional alignment experiment, not a confirmed native resolution.

GBC projected-cell experiment: use player sprite pixelsPerUnit and world scale, current orthographic projection and world-origin phase; sample one framebuffer texel per cell. Title fallback remains 180 lines; gameplay UI and sprite alignment require testing. No temporal history. Previous 180 and 270 builds preserved externally.

GBC projection crash fix: handle absent source texture/properties, isolate projection errors from rendering, use fixed 180-line fallback when projection unavailable. Player.log confirmed shader loaded but UpdateGrid threw NullReferenceException; runtime retest required.

GBC native-target experiment: main camera renders to point-filtered low-resolution RenderTexture (270 lines title; gameplay height derived from sprite density and orthographic size). Post-render shader presents actual source texels to backbuffer. Original camera target/rect restored after each render; None/MP Retro unchanged. Existing offscreen cameras skipped. Experimental camera callback presentation, UI, zoom and scene compatibility need runtime validation. Previous DLL, shader, bundle and runtime source hash-verified under RetroFilter-Preservation/Pre-LowRes-Pipeline.

### Low-resolution experiment rollback
Rejected by hardware testing: blurred UI and jerky movement on stopping. Archived rejected implementation under RetroFilter-Preservation/Rejected-LowRes-Pipeline; restored hash-verified Working-GBC-270-visible DLL, shader, bundle and runtime source. Full-resolution rendering retained; LCD alignment remains unresolved. Do not use low-resolution camera target or global camera changes for this filter.

### Sprite UV GBC test
GBC mode no longer injects OnRenderImage. Experimental source-texel shader on SpriteRenderer/TilemapRenderer materials using Sprites/Default only; native palette swap, light mask and UI shaders deliberately untouched. Reversible material shader changes, periodic discovery of new objects, original camera/render resolution unchanged. Not full scene coverage or exact Libretro port. See [GBC UV] eligible materials diagnostics. Previous baseline backed up in RetroFilter-Preservation/Pre-SpriteUV.

Custom UV experiment: replace compatible world palette-swap shader using 20 original material color pairs, mask origin/size and texture, then apply per-texel LCD shading. Mask polarity/blending and native shader equivalence are unverified approximations; UI shaders deliberately excluded. Restore original shaders when switching modes. Prior build archived in RetroFilter-Preservation/Pre-CustomUV. Test daytime/nighttime and movement before considering release.

### Retro filter development status
See [RETRO-FILTER-STATUS.md](RETRO-FILTER-STATUS.md) before any further filter changes. It records rejected experiments, verified observations, remaining gaps, and rollback locations. Latest custom UV test replaced one world material but produced no visible title-screen effect.

Custom UV gameplay follow-up: overworld grid visible but movement jumpy; rejected for smoothness. See RETRO-FILTER-STATUS.md for evidence and profiling gates.

Frame-pacing isolation build: removed recurring renderer scan, added [GBC PERF] diagnostics. See RETRO-FILTER-STATUS.md.
Frame diagnostics: all three modes approximately 120 FPS, no measured frames above 25 ms; motion-dependent grid visibility suggests spatial aliasing. See RETRO-FILTER-STATUS.md.

GBC integrated coverage test: thicker lines, analytic UV coverage, UI shader inventory. Smooth baseline preserved; UI not yet filtered.

UI coverage test: darker GBC gaps, texture-space LCD on custom palette UI images. TMP text and other UI remain unsupported; palette parity and clipping need testing. Integrated coverage baseline preserved.

Rejected stretched UI texels; new UI-only uniform pitch test. See RETRO-FILTER-STATUS.md.

DMG Filter replaces native MP Retro; GBC Filter renamed. Shared LCD shaders with green palette in DMG mode. Title switching refresh test, native overlay disabled. See RETRO-FILTER-STATUS.md.

DMG palette refinement: continuous green tonal gradient instead of hard four-shade quantization to preserve dark sprite detail. Previous build preserved.

DMG contrast refinement: muted green ramp, softer highlights and shadows. Backup and detailed status recorded.

DMG endpoint refinement and reversible TMP base text tint. Original colors restored on filter switch. See RETRO-FILTER-STATUS.md for limits.

DMG olive refinement: warmer palette, matching TMP tint and softer DMG-only grid; GBC unchanged. Previous build preserved and status updated.

DMG tonal separation and color-space-aware palette test; previous build preserved. See RETRO-FILTER-STATUS.md.

Resolution-adaptive LCD test: integer UI cell pitch and derivative-based world coverage stabilization, both filters. No camera changes. See RETRO-FILTER-STATUS.md.

### GBC color correction
GBC now preserves source RGB with neutral grid shading and no experimental UI palette substitution. DMG green palette and native world day/night path retained. Visual validation pending.

GBC native-color overlay test: original world and UI shaders retained; screen-space grid only. DMG unchanged. Visual validation pending.

Native palette reconstruction test: original compiled shader matching and mask behavior restored in grid shader implementation. No overlay. In-game validation pending.
