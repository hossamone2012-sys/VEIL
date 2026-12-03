# VEIL — Dependency and License Inventory

Project owner: HOSSAM KHALIL — © 2026 HOSSAM KHALIL. All rights reserved.

Engine: **Unity 6000.3.29f1** (Unity 6 LTS line). License: user-supplied Personal license
(activation pending — see KNOWN BLOCKERS in the delivery report; no license data is
stored in this repository).

## Package manifest (Packages/manifest.json)

All packages are official Unity packages under the Unity Companion License (UCL) or
Unity engine EULA, resolved at the pinned versions below:

| Package | Version | License | Purpose in VEIL |
|---|---|---|---|
| com.unity.render-pipelines.universal | 17.3.0 | Unity Companion License | URP + 2D Renderer, Light2D, sprite shaders |
| com.unity.shadergraph | 17.3.0 | Unity Companion License | Shader authoring backend |
| com.unity.inputsystem | 1.20.1 | Unity Companion License | Keyboard/gamepad/touch input (`VEIL.Input.VeilInput`) |
| com.unity.cinemachine | 3.1.8 | Unity Companion License | (available; current rig is custom `CameraRig2D`) |
| com.unity.2d.animation | 13.0.6 | Unity Companion License | Sprite skinning/sprite-swap animation |
| com.unity.2d.tilemap.extras | 6.0.3 | Unity Companion License | Tilemap brushes/rules |
| com.unity.2d.psdimporter | 12.0.2 | Unity Companion License | Layered PSD import (future art pipeline) |
| com.unity.2d.sprite / 2d.tilemap | 1.0.0 | Unity Companion License | Core 2D |
| com.unity.ugui / textmeshpro | 2.0.0 / 5.0.0 | Unity Companion License | UI, Arabic/English text |
| com.unity.localization | 1.5.14 | Unity Companion License | EN/AR localization tables |
| com.unity.addressables | 5.0.0 | Unity Companion License | (available; not yet required by build) |
| com.unity.netcode.gameobjects | 2.14.0 | Unity Companion License | Local-network co-op (host/join by IP) |
| com.unity.transport | 2.7.5 | Unity Companion License | NGO transport (UTP) |
| com.unity.collections / burst / mathematics | 2.7.1 / 1.8.31 / 1.3.3 | Unity Companion License | NGO dependencies |
| com.unity.timeline | 1.8.13 | Unity Companion License | (available; cinematics currently scripted) |
| com.unity.test-framework | local tgz (offline-resolved) | Unity Companion License | EditMode tests |
| com.unity.mobile.android-logcat | 1.4.5 | Unity Companion License | Android debugging |
| com.unity.ide.rider / visualstudio | 3.0.38 / 2.0.25 | Unity Companion License | IDE integration |

Notes:
- The test framework is pinned to a local tarball (`Packages/local/com.unity.test-framework.tgz`)
  because the sandbox has no live access to the Unity package registry.
- **No third-party packages are currently installed.** DOTween, Yarn Spinner, Ink and
  FMOD/Wwise were evaluated and deliberately not added: their functionality is covered
  by original VEIL code (`VeilFX` tweens, `DialogueLibrary` dialogue, Unity Audio) and
  adding them would duplicate systems without measurable benefit offline. If added
  later, record license + version here.

## Original assets (all © 2026 HOSSAM KHALIL)

- `Assets/VEIL/Art/` — procedurally authored sprite sheets (26 character sheets,
  13 enemy/boss sheets, 7 region parallax sets, 7 tilesets, water strips, props, UI).
- `Assets/VEIL/Audio/` — 29 original WAV files (region music, boss themes, ambience, SFX).
- `Assets/VEIL/Shaders/` — 4 hand-written URP 2D HLSL shaders
  (`VEIL/WaterSurface`, `VEIL/FogDrift`, `VEIL/MemoryShimmer`, `VEIL/LightShaft`).
- `Assets/VEIL/Data/Resources/dialogue.json` — original bilingual (EN/AR) story dialogue.
- All C# source in `Assets/VEIL/Scripts/` and `Assets/VEIL/Editor/`.

## Historical content

- `project/` (repo root) — the original user-supplied VEIL Godot project, preserved
  unmodified as required.
