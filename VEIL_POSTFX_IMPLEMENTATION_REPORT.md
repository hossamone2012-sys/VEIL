# VEIL — Cinematic Post-Processing Implementation Report

Project: VEIL — Unity 6 (6000.3.29f1), URP 17, 2D Renderer
Creator: HOSSAM KHALIL — © 2026 HOSSAM KHALIL. All rights reserved.
Status baseline: commit `78a2036` (implementation) / this report added alongside the Android release-candidate campaign.

---

## 1. Root cause found (why the seven profiles were empty)

`VeilWorldBuilder.BuildPostFx` created URP VolumeComponents via plain
`Activator.CreateInstance`. Components created this way are **not registered as
sub-assets of the VolumeProfile**, so when the profile was saved, every
component reference serialized as `{fileID: 0}` (null) — producing seven
"profiles" that existed on disk but contained nothing, with `sharedProfile`
also null on all scene Volumes.

## 2. Implementation

### 2.1 Editor authoring — `Assets/VEIL/Editor/VeilPostFxBuilder.cs` (new)

- Typed URP 17 API only (no reflection) — `Bloom`, `Vignette`,
  `ColorAdjustments`, `ChromaticAberration`.
- Profiles are updated **in place**; new components are created with
  `ScriptableObject.CreateInstance<T>()` and registered correctly via
  `AssetDatabase.AddObjectToAsset(component, profile)` with
  `HideFlags.HideInHierarchy` — the exact step the old code was missing.
- Every override's `active`/override state is set explicitly.
- `RepairSceneWiring()` walks `EditorBuildSettings.scenes`, maps each scene to
  its chapter key (including the `Epilogue_WhatRemains → prologue` mapping),
  and fixes: `Volume.isGlobal = true`, `Volume.weight = 1`,
  `Volume.sharedProfile = <chapter profile>`, and
  `camera.GetUniversalAdditionalCameraData().renderPostProcessing = true`.
- Re-runnable: `VeilCiBuild.RepairPostFx` executeMethod entry point.

### 2.2 Runtime director — `Assets/VEIL/Scripts/World/VeilPostFxDirector.cs` (new)

- Runtime singleton registered via `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]`.
- Binds the scene's `GlobalPostFx` Volume (fallback: any enabled global Volume).
- Quality gate:
  - **Low**: `bloom.active = false` (vignette + grading retained).
  - **Medium**: baseline.
  - **High**: chromatic aberration active + `highQualityFiltering = true`.
- Temporary cinematic pulses with **exact baseline capture and restore**
  (coroutine, restores all four channels at end):
  `Pulse(bloomDelta, contrastDelta, saturationDelta, vignetteDelta, duration)`.
- Wired to existing `GameEvents`: `EchoShardCollected` (MemoryGlow pulse),
  `BossEngaged` (BossIntro), `BossDefeated` (BossDefeat), `RegionEntered`
  (ChapterTransition), plus `FinalCinematic` for the Heart of the Veil ending.

## 3. Per-chapter grading (actual authored values)

Bloom = threshold / intensity / scatter / clamp. Vignette = intensity /
smoothness. Color Adjustments = postExposure / contrast / hueShift /
saturation. CA = chromatic aberration intensity (only where justified).

| Chapter | Bloom (T/I/Sc/Cl) | Vignette (I/Sm) | Grade (Exp/Con/Hue/Sat) | CA | Identity |
|---|---|---|---|---|---|
| Prologue — Last Light | 0.85 / 0.35 / 0.50 / 4 | 0.28 / 0.55 | +0.05 / 10 / 0 / −8 | — | Deep blue-black shadows, muted cyan, restrained amber-source glow |
| I — Drowned Nave | 0.80 / 0.48 / 0.55 / 5 | 0.32 / 0.50 | 0.00 / 14 / +5 / −12 | — | Deep underwater blue, cyan reflections, cold shadows |
| II — City That Forgot | 0.85 / 0.45 / 0.50 / 5 | 0.34 / 0.52 | 0.00 / 12 / +8 / −14 | — | Blue-black ruins, teal fog, muted world, amber memory highlights |
| III — Hollow Observatory | 0.82 / 0.52 / 0.55 / 5 | 0.36 / 0.55 | −0.05 / 15 / +12 / −10 | **0.25** | Deep indigo, cold celestial light, subtle cinematic vignette |
| IV — Memory Sea | 0.78 / 0.60 / 0.60 / 6 | 0.26 / 0.60 | +0.05 / 8 / +4 / −6 | — | Ethereal memory highlights, soft glow, controlled saturation |
| V — Shattered Kingdom | 0.92 / 0.40 / 0.45 / 4 | 0.38 / 0.45 | −0.10 / 20 / 0 / −22 | — | Dark desaturated, strong contrast, muted amber, cold shadows |
| VI — Heart of the Veil | 0.80 / 0.65 / 0.65 / 7 | 0.33 / 0.55 | +0.10 / 14 / +6 / +2 | **0.35** | Rich cyan/teal core, deep shadows, strongest selective glow |

Distinctness guarantees: nave 0.48 vs observatory 0.52 bloom intensity;
city 0.34 vs heart 0.33 vignette intensity; CA appears only on observatory
(celestial) and heart (final climax) where narratively justified.

## 4. Scene wiring (verified by tests)

All 8 built scenes (7 chapters + Epilogue): global Volume with the correct
chapter profile, weight 1, camera post-processing enabled.

## 5. Automated validation — `Assets/VEIL/Tests/EditMode/VeilPostFxTests.cs` (new, 13 tests)

- All 7 profiles exist and are readable.
- Every required override present and enabled.
- Per-chapter distinctness (no duplicated signature values).
- CA present only on observatory + heart.
- Bloom values within readable gameplay range.
- Per-scene: Volume → correct chapter profile wiring + camera post-processing flag.
- Full suite: **82/82 EditMode tests passing** (includes the 13 PostFX tests),
  executed by Unity 6000.3.29f1 batchmode, results XML `/tmp/editmode_full_final.xml`.

## 6. Rendering integration notes

- URP 17 Volume framework; 2D Renderer post-processing enabled at the renderer
  asset level; no Post Processing Stack v2; no new packages.
- The four original shaders (VeilFogDrift, VeilWater, VeilMemoryShimmer,
  VeilLightShaft) render **before** the volume stack, so chapter grading
  composes over them without duplicating any full-screen pass.
- Assembly references added: `Unity.RenderPipelines.Core.Runtime`,
  `Unity.RenderPipelines.Universal.Runtime` (Veil.Runtime + Veil.Tests).

## 7. Visual verification

**BLOCKED BY ENVIRONMENT** — the sandbox is headless (`-nographics`, no
display, no GPU context); Unity cannot render Scene/Game views, so no
screenshots could be captured. **No fabricated screenshots are included.**
Per-parameter visual behavior is covered by automated EditMode validation of
the actual profile assets, scene wiring, and camera flags. On-device visual
review remains a user-side step with the Android release build.

## 8. Android performance expectations (unverified on device)

- Effects kept deliberately cheap for mobile: Bloom (highest cost), Vignette,
  Color Adjustments (near-free), CA on 2 chapters only.
- No Tonemapping (2D LDR content gains nothing measurable) and no Color
  Curves beyond defaults — both omitted to protect silhouette readability
  and mobile frame budget.
- Low preset disables bloom entirely; Medium adds it; High enables CA +
  high-quality filtering.
- On-device FPS/memory measurements: **NOT VERIFIED** (no physical device in
  this environment).

## 9. Files changed

| File | Change |
|---|---|
| `Assets/VEIL/Editor/VeilPostFxBuilder.cs` | new — typed profile authoring + scene wiring |
| `Assets/VEIL/Scripts/World/VeilPostFxDirector.cs` | new — runtime director, quality gate, pulses |
| `Assets/VEIL/Editor/VeilWorldBuilder.cs` | BuildPostFx now uses VeilPostFxBuilder; dead reflection helpers removed |
| `Assets/VEIL/Editor/VeilCiBuild.cs` | `RepairPostFx()` entry + `ConfigureAndroidPlayerSettings()` |
| `Assets/VEIL/Tests/EditMode/VeilPostFxTests.cs` | new — 13 EditMode tests |
| `Assets/VEIL/Scripts/Veil.Runtime.asmdef`, `Assets/VEIL/Tests/Veil.Tests.asmdef` | URP references |
| 7 PostFX VolumeProfiles + 8 scenes | real sub-assets + wiring (committed in `78a2036`) |
