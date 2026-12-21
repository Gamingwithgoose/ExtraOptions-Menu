# Retro filter development: current status and rejected approaches

Last updated: 2026-12-08.

## Goal
Custom > Filter: None / MP Retro / GBC Retro. Preserve original image detail, smooth camera movement, palette changes, lighting, UI, and World Zoom. GBC should resemble gameboy-color-dot-matrix.slangp, not an independent screen-door grid.

## Confirmed facts
- Unity 2022.3.37f1, D3D11. Matching editor installed.
- Native MP Retro uses _RetroOn and Hidden/RetroPixelGrid on a screen-space canvas; user observes similar apparent settling when stopping.
- CameraFollow uses smooth interpolation; no evidence of actual shader frame latency.
- Runtime sprite density diagnostic: 100 pixels per world unit, projected 480x270 at tested zoom. This is not a universal native framebuffer size.
- GBC bundle needs com.unity.modules.assetbundle enabled. Missing module produced incompatible bundle despite successful editor exit. Fixed and runtime loading confirmed.
- Current GBC implementation is NOT a faithful seven-pass Libretro port.
- MP Retro remains dependent on native game shaders. Independent preservation is incomplete.

## Rejected / incomplete experiments (do not repeat blindly)

| Experiment | Observed result | Decision |
|---|---|---|
| Procedural transparent 160x144 grid | Screen-door appearance; grid larger than game pixels | Rejected |
| Full-resolution postprocess, guessed 270-line center sampling | Blurred text and sprites | Reject arbitrary re-quantization |
| Full-resolution direct UV, weak LCD mask | Nearly vanilla appearance | Insufficient contrast |
| Direct UV, stronger 270-line grid | Visible, usable fallback but misaligned grid | Preserve only as fallback |
| Direct UV, 180-line grid | Still floating; apparent lag while walking/broom riding and stopping | Do not solve by guessing another grid size |
| World-projected grid with center resampling | Initial NullReferenceException disabled filter; after guard fix severe text corruption and dense grid | Rejected; do not resample UI on world lattice |
| Low-resolution main camera target, 480x270 gameplay | Blurred UI and jerky movement when stopping | Rejected; do not modify camera target, viewport, zoom, or smoothing |
| Sprite UV, Sprites/Default only | Shader loaded, eligible materials=0 on title screen | Insufficient coverage |
| Sprite UV with reconstructed Custom/SwapTwoColors | Shader loaded; no visible title-screen effect; grid visible in overworld but movement jumpy and not smooth | Rejected for gameplay smoothness; palette/mask parity not established |

## Latest evidence
Player.log 2026-12-08 13:01:48:
    [GBC UV] shader loaded
    [GBC UV] replacing Custom/SwapTwoColors
    [GBC UV] eligible materials=1
User screenshot shows no visible title-screen grid. Subsequent user gameplay test confirms visible overworld grid but jumpy, unsmooth movement. Reject this implementation as a release candidate.

## Next investigation gates
1. Inventory actual active SpriteRenderer, TilemapRenderer, CanvasRenderer, Image, RawImage and TMP material/shader names, texture dimensions, UV scales and active scene. Log unique counts; do not replace materials during inventory.
2. Identify actual UI shader variants and world shader behavior, including palette and light-mask logic. Obtain original shader source or establish equivalent behavior before replacement. Do not assume mask polarity.
3. Establish a controlled single-sprite and UI comparison against None with a known source texture. Verify effect coverage before requesting another general visual test.
4. Preserve original camera pipeline. Avoid full-frame re-quantization and guessed global grid pitches.
5. Compare original Libretro pass equations and dependencies; keep a distinction between approximations and faithful port. Respect upstream license for any derived code.
6. Every future build must append specific user-observed results, logs, and decisions here. Read this file before implementing a new approach.

## Rollback
Local backups under C:\Monsterpatch_Dumps\RetroFilter-Preservation:
- Working-GBC-270-visible (preferred visible fallback, hash-verified)
- Working-GBC-180-visible
- Pre-LowRes-Pipeline
- Rejected-LowRes-Pipeline
- Pre-SpriteUV
- Pre-CustomUV

Restore matching DLL, shader bundle, shader source and runtime source together; do not mix variants. Keep backups outside installed BepInEx patchers.

## Gameplay follow-up (2026-12-08 13:02)
Custom UV replacement affects overworld but user reports jumpy movement. Potential causes: global renderer/material enumeration every 0.5 seconds, shader cost, spatial aliasing, or unrelated frame pacing. No measured frame timings yet; do not assume a cause. Before another shader change, compare None vs GBC frame times and isolate periodic scanning from shader cost. Do not expand the current replacement to UI until movement regression is resolved.
Latest log excerpts:
    [GBC UV] shader loaded
    [GBC UV] replacing Custom/SwapTwoColors
    [GBC UV] eligible materials=1
    Direct3D: detected that using refresh rate causes time drift. Will stop trusting refresh rate until the game window is moved.
    Direct3D: detected that vsync is broken (it does not limit frame rate properly). Delta time will now be calculated using cpu-side time stampling until the game window is moved.
    [GBC UV] replacing Sprites/Default
    [GBC UV] eligible materials=2
    Direct3D: detected that using refresh rate causes time drift. Will stop trusting refresh rate until the game window is moved.
    Direct3D: detected that vsync is broken (it does not limit frame rate properly). Delta time will now be calculated using cpu-side time stampling until the game window is moved.

## Frame pacing isolation build
Removed periodic renderer scans. Material replacement now occurs on filter application and detected active-scene change only. No shader changes. Logs [GBC PERF] scan duration and 10-second frame timing windows (FPS, median, p95, p99, max, counts >25/50ms) for all three modes after warmup. Unity unscaledDeltaTime is a frame-pacing proxy, not GPU timing. Newly spawned unique materials may remain unfiltered until next toggle/scene. Compare walking in same area with None and GBC; no claim of fix until tested. Pre-FrameDiagnostics backup verified.

## Frame pacing results (2026-12-08 13:38)
User completed None, MP Retro and GBC movement tests. Reports grid darker/more visible during motion, lighter when stationary. Player.log 13:37:59 shows None 119.7/120.7 FPS, MP Retro 117.6/120.2/122.3 FPS, GBC 119.2/121.0/119.6/119.8 FPS. All measured windows had zero frames over 25 ms or 50 ms. Worst frame None 16.67 ms, MP Retro 19.95 ms, GBC 17.45 ms. Scene/toggle scan 26.31-28.49 ms for ~6690 renderers. No sustained performance regression evident after periodic scan removal. Timing is Unity unscaledDeltaTime, not direct display present timing. Motion-dependent grid contrast suggests spatial aliasing / subpixel coverage variation; not proven. Next target: analytic per-output-pixel integrated LCD cell coverage using UV derivatives; maintain constant average brightness as phase shifts, preserve original sample colors and camera. Do not reintroduce periodic global scans or camera render-target changes. UI remains unsupported.

## User-confirmed smooth baseline (2026-12-08 13:41)
Correction: diagnostic build had NO visible stutter. User likes overworld grid, requests slightly thicker lines, stable visibility when stopping, and coverage everywhere including UI/title/battles. Hash-verified smooth baseline archived in Working-GBC-UV-Smooth. Previous custom UV stutter is not present after periodic scan removal. Do not regress camera or scanning.

## Integrated LCD coverage test
Preserves smooth baseline architecture. Replaces smoothstep approximation with periodic box-integrated UV coverage using fwidth; increases gap from 13% to 18% of cell pitch, removes phase-dependent dot shading. Adds UI material inventory on existing scene/toggle scans; does not yet replace UI shaders or claim global coverage. Test motion and stationary contrast; gather [GBC UI] names for next coverage work.

## Integrated coverage user result and UI expansion
User likes movement appearance; requests slightly darker grid. Baseline archived/hash-verified as Working-GBC-IntegratedCoverage. Latest inventory: title 274 and gameplay 1124 Custom/SwapTwoColorsUI Images; TMP and UI/Default also present. GBC frame windows 119.5,119.4,114.8,74.1,74.8 FPS (screen/activity not identified; do not infer regression without paired comparison). New test reduces gap brightness multiplier .70 to .64; adds experimental UI palette shader with stencil/clip support for Custom/SwapTwoColorsUI Image/RawImage only. UI palette behavior not proven equivalent, TMP and UI/Default untouched. No periodic scans or camera changes. Verify title, menus, masking, colors, motion and frame timing.

## UI stretched-texel failure
User screenshots confirm fine LCD grid on artwork and sprites, but huge rectangular grid on stretched/sliced UI panels, buttons, save selection, and team cards. Reject raw source UV grid for stretched UI. Archived Rejected-UI-StretchedTexels with verified hashes. Preserve overworld shaders. Next UI-only correction: cap LCD cell dimensions using screen-space footprint, substitute a uniform UI screen lattice when source texels are stretched; no resampling of UI colors.

UI pitch test: use uniform screen-coordinate 270-line lattice on UI palette images only; retain original UV color sampling and integrated coverage. Provisional UI pitch based on title artwork; not native resolution or full-screen overlay. World shaders unchanged. Text remains excluded. Verify UI pitch, colors, masks, and transitions.

## DMG/GBC modes and title refresh
User approves corrected UI pitch; reports title screen filter switching fails until gameplay loads. Log confirms UI inventory aborted on TargetInvocationException after toggle. Archived Working-GBC-UI-Pitch. New mode names None/DMG Filter/GBC Filter; mode 1 uses same grid and four green luminance shades, mode 2 unchanged palette. Force native RetroFilter.Apply false through IL and save native preference off. Restore/reapply on switch, dirty active canvas graphics, force canvas refresh, one deferred retry, isolate per-graphic failures. No recurring renderer scans. Text remains unfiltered; runtime switching and palette need testing.

## DMG palette refinement
User reports overall good appearance, but four-shade DMG quantization collapses some Mons into dark blocks. Archived previous build/hash-verified as Working-DMG-GBC-FourShade. Replaced hard quantization with continuous three-anchor green luminance ramp and mild shadow lift (gamma .78); LCD grid and GBC mode unchanged. No runtime changes. Verify dark Mon details. Text coverage remains incomplete.

## DMG contrast refinement
User reports excessive contrast in continuous green palette. Backup Pre-DMG-Contrast hash verified. Reduced green/yellow saturation, raised darkest anchor slightly and lowered brightest anchor; gamma .78 to .85. Continuous tonal detail retained. Grid, GBC and runtime unchanged. Visual approval pending.

## DMG black/white endpoints and text tint
User requests whites lightest green and blacks darkest green. Archived Pre-DMG-Endpoints with verified hashes. All three LCD shaders now clamp luminance <=.08 to darkest and >=.92 to lightest green, interpolating continuous middle shades; GBC unchanged via _GooseDMG blend. DMG additionally recolors TMP base text color during existing scene/toggle inventory and restores original colors on mode change. No font shader replacement, grid on glyphs, periodic scanning or camera changes. Rich-text overrides and later dynamic color updates may remain unfiltered; visual confirmation needed.

## DMG olive refinement
User reports prior pale green endpoints look washed out/off. Archived verified Pre-DMG-Olive. Updated all three shaders and text mapping to continuous olive ramp #263b20/#52683a/#85994d/#afc36d with endpoint clamps at .06/.94. DMG-only grid gap multiplier .73 vs GBC .64, highlight multiplier 1.02 vs GBC 1.025; original GBC constants retained. No camera or scan changes. Runtime visual approval pending.

## DMG tonal separation test
User screenshots show low separation at night and title; user observes few apparent shades despite continuous ramp. Archived verified Pre-DMG-TonalSeparation. Darkened shadow anchor, expanded dark/mid range using breakpoints .23/.52, reduced endpoint clamp range to .04/.96, retained lightest #afc36d. Conditional linear/gamma conversion for DMG only to avoid treating display palette as linear RGB; actual runtime color space not yet established. Matching text ramp, GBC and LCD geometry unchanged. No hard quantization. Runtime visual approval pending; limited source palette and luminance collisions can still restrict distinct shades.

## Resolution-adaptive LCD test
User accepts DMG tonal build and reports grid uneven/thick outside 1920x1080. Cause candidate confirmed in code: fractional UI pitch (height/270), world texture texel projection may likewise be fractional. Verified backup Pre-ResolutionAdaptiveGrid. UI pitch now rounded to integer device pixels, min 2; preserves 4px at 1080p, 3px at 720/800p, 5px at 1440p. World grid remains texture anchored; integrated coverage uses local phase and blends toward mean coverage at fractional/subresolved projected texel pitch, reducing uneven contrast without changing camera or texture sampling. Both modes affected; palettes unchanged. No actual handheld or GPU visual test yet. Test 720p, 800p, 900p, 1080p, 1440p; compare motion, menus, zoom, resolution switches. Tradeoff: world grid may be more subtle at fractional/small scales; UI pitch may differ slightly from world. No forced resolution, no per-frame scans.

## GBC grid-only color correction
User confirmed shiny Gnoblin color changes with GBC. Removed RGB channel mixing from GBCSprite, removed GBC UI experimental palette remapping (DMG retains previous mapping), removed GBC colored gap lift and highlight boost across active shaders. Grid remains resolution-adaptive; world native palette-swap and light-mask approximation retained, so nighttime remains supported but exact vanilla shader equivalence is not established. Unity asset bundle rebuilt successfully; embedded bundle hash matches output; patcher compiled 0 errors and 0 warnings. Previous release and shaders backed up in sibling ExtraOptions-Pre-GBC-GridOnly folder. Test shiny and normal MoN cards, world colors, night, and DMG. No live game files changed.

## Native-color GBC overlay test
User reports color error persists with verified installed prior build. GBC now bypasses all replacement shaders and renders a neutral black-alpha repeating grid over the native frame via OnGUI, one repaint per frame; pitch rounded from screen height/270. DMG remains on previous shader path. Grid is screen anchored rather than sprite anchored; visual coverage, performance and alignment require testing. Build passed 0 errors/warnings. Previous DLL and source backed up. No live install modified.

## Rejected native-color overlay
User screenshot shows no grid; BepInEx log confirms OnGUI hooks injected and mode GBC selected but no grid draw log. Reverted RetroModes.cs and release DLL to pre-overlay build (known grid working, color bug unresolved). Extracted original Custom/SwapTwoColors and Custom/SwapTwoColorsUI shader property/pass definitions with AssetStudio into NativeShaderAudit; export has no compiled fragment program/source, so exact original palette logic remains unknown. Do not claim equivalent shader behavior or ship overlay again. Next target native compiled shader audit before another visual build. Live installation untouched.

## Native palette reconstruction test
Recovered actual D3D11 vertex/fragment DXBC from installed Unity assets using UnityPy/LZ4, disassembled with Windows SDK fxc. Original non-retro paths use strict Euclidean RGB distance, no tolerance floor, first matching A-T pair, replacement alpha; world uses binary light mask (>0.5 preserves raw times material color) and straight alpha blend; UI multiplies matched RGBA by vertex/material tint. Replaced experimental approximations with these semantics in both grid shaders, retained GBC neutral grid and resolution-adaptive coverage, removed overlay. DMG ramp remains but underlying native palette correction also affects DMG colors. Native bytecode and audit scripts are local reference artifacts, not distributed. Shader bundle and DLL built successfully, zero warnings/errors; actual GPU visual comparison pending. Prior release backed up; no live installation changed.
