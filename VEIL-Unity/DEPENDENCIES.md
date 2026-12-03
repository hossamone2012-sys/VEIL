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

## Open-source ecosystem scan (December 2026)

Evaluated against Unity 6000.3.29f1 / URP 2D / Android. Classification per the
APPROVED / ADAPT / REFERENCE ONLY / REJECTED protocol.

| Candidate | License | Status | Verdict | Reason |
|---|---|---|---|---|
| KirillKuzyk/PrimeTween | custom free license (source redistribution restricted) | active | REJECTED | License forbids shipping source inside derivative projects; VEIL only needs ~200 lines of tween code, now original in `VeilTweens.cs` |
| TinyPlay/URPShadersCollection | MIT | unmaintained (5 commits, last real change Jan 2022) | REJECTED | Targets pre-Unity-6 URP; several shaders require camera depth texture (mobile GPU cost); VEIL already ships 4 original URP 2D shaders |
| Ibralogue/Ibralogue | MIT | active (v1.4.0) | REJECTED | Duplicate: VEIL has its own bilingual (EN/AR, RTL) dialogue system driven by `dialogue.json` + `DialogueTrigger`; two dialogue stacks would conflict |
| Brackeys/2D-Character-Controller | MIT | archived-ish | REFERENCE ONLY | VEIL movement (coyote, jump buffer, variable height, dash) already implemented in `VeilPlayer` |
| Unity-Technologies/com.unity.multiplayer.samples.coop (Boss Room) | Unity Companion License | active | REFERENCE ONLY | Architecture study only; VEIL co-op uses NGO directly via `NetPortal`, no relay services wanted |
| UnityTechnologies/GalacticKittens | Unity Companion License | active | REFERENCE ONLY | Same as Boss Room |
| Unity-Technologies/2d-animation-samples | Unity Companion License | active | REFERENCE ONLY | VEIL uses frame-based sprite animation (`PlayerAnimatorLink` CrossFade FSM), not skeletal rigs |
| Camiloasc1/UnityProcedural2DTileWorld, Gugorrex/Unity-2D-WorldGen, W1ll-Gale/DynamicDungeon, RobProductions/VisualTerrain | various | varied | REJECTED | VEIL world generation is deterministic in `VeilWorldBuilder` tied to the campaign; external generators target different structures (3D terrain / unrelated room formats) |
| universityofgames/2d-platformer-toolkit | various | active | REJECTED | Would replace rather than extend VEIL's existing movement; risk > benefit |

**Decision: zero new third-party dependencies.** Every evaluated domain is covered
by original VEIL systems; the scan's real value was confirming the in-house
architecture and motivating the original `VeilTweens` utility (easing core covered
by EditMode tests).

## Historical content

- `project/` (repo root) — the original user-supplied VEIL Godot project, preserved
  unmodified as required.
