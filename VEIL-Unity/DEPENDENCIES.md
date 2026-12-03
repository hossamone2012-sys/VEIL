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

## Visual expansion scan (Phase 1 — December 2026)

Seven candidate graphics/environment repositories were cloned and inspected at source level
(license file, package.json, commit dates, code paths, 2D-renderer compatibility):

| Repository | License (verified) | Latest activity | Unity 6 / URP 17 / 2D Renderer | Decision |
|---|---|---|---|---|
| [SSS135/Light2D](https://github.com/SSS135/Light2D) | MIT (LICENSE.md) | active (2026-08) | Targets 6000.3+, URP 17.3+; renderer feature explicitly supports **2D Renderer Data** | **APPROVED** — integrated as local UPM package `com.sss13594.light2d` 2.0.0 (commit `3911db0`), feature installed onto `VEIL_Renderer2D`, per-scene `LightingSystem` + `LightSprite` glows + `LightObstacleSprite` occluders |
| [CristianQiu/Unity-URP-Volumetric-Light](https://github.com/CristianQiu/Unity-URP-Volumetric-Light) | MIT | active (2026-09), v0.5.91 | Unity 6 render-graph OK, but built around **3D** lights (spot/point 3D, APV) — not usable under the 2D Renderer | **REFERENCE ONLY** — fog techniques noted; VEIL keeps its own `VEIL/FogDrift` shader |
| [BaronCyrus/PixelEffects](https://github.com/BaronCyrus/PixelEffects) | MIT + NOTICE (port of pixelfx by Patch) | very active (2026-11) | 244 baked pixel VFX sheets; compatible import-wise | **ADAPT (deferred)** — effect *sprites* could enrich VEIL VFX later; this phase shipped original VEIL VFX sheets instead (single visual identity, zero attribution overhead). Revisit before Chapter polish. |
| [1nteractme/Parallax-Unity-Plugin](https://github.com/1nteractme/Parallax-Unity-Plugin) | **none found** (repo + GitHub API return no license) | 2026-04 | n/a | **REJECTED** — no license = all rights reserved by default; VEIL already owns `ParallaxLayer` and it was extended (ultra + foreground layers) instead |
| [dfaruqi/WaveFunctionCollapse](https://github.com/dfaruqi/WaveFunctionCollapse) | **none found** (no LICENSE in repo or API) | active (2026-06) | Unity 6000.0+ target | **REJECTED** as dependency (no license); **REFERENCE ONLY** for its layered block evaluation idea if procedural chunks are ever needed |
| [Camiloasc1/UnityProcedural2DTileWorld](https://github.com/Camiloasc1/UnityProcedural2DTileWorld) | MIT | last commit 2016 | pre-URP era, 3D quads/sprites | **REJECTED** — unmaintained 2016 code, redundant with the deterministic `VeilWorldBuilder` |
| [MatrixRex/Uber-Stylized-Water](https://github.com/MatrixRex/Uber-Stylized-Water) | MIT | active (2026-10) | URP 17, but 96 shader-graph assets built for **3D** water meshes + external RexTools dependency | **REJECTED** — 3D ocean architecture does not fit the 2D scene graph; VEIL keeps its `VEIL/WaterSurface` shader, now extended with animated shoreline foam |

**Decision: one new dependency (`com.sss13594.light2d`, MIT).** Everything else was either
already implemented better in VEIL, 3D-only, unlicensed, or redundant.

## Audio & world-connectivity scan (December 2026)

Seven candidate repositories were cloned to a scratch directory and inspected at source
level (LICENSE, package.json, asmdef files, API surface, batchmode behavior):

| Repository | License (verified) | Unity 6 / Android | Decision |
|---|---|---|---|
| [PRODUKTIVKELLER/simple-audio-solution](https://github.com/PRODUKTIVKELLER/simple-audio-solution) | MIT (v0.2.11, UPM) | Yes | **APPROVED** — integrated as local UPM package `com.produktivkeller.simple-audio-solution`. Used directly: `SoundEvent` (MonoBehaviour event definition: volume/pitch Vector2 ranges, maxInstances, StealingMode, random/shuffle multi-clip) + `SoundEventInstanceManager.GetInstance().CreateOneShotSoundEventInstance(...)` (voice limits + stealing). Its `SoundAccess` singleton and persistence layer are deliberately **NOT** used — `LoadVolume` zeroes volumes in batchmode and the key hierarchy expects "Intern - *" mixer groups; VEIL bakes channel volumes into `SoundEvent.volume` refreshed from `VeilSettings.SettingsChanged` instead. |
| [PRODUKTIVKELLER/simple-coroutines](https://github.com/PRODUKTIVKELLER/simple-coroutines) | MIT | Yes | **APPROVED** — dependency package of the above, installed as local UPM package. |
| [AndriiSviatenko/Prime-Audio-System](https://github.com/AndriiSviatenko/Prime-Audio-System) | MIT | Sample project bundles DOTween | **REFERENCE ONLY** — architecture studied (channel routing, event registry); VEIL's own manager covers the same ground without the extra dependency. |
| [VilleOjala/FMOD-Unity-Tools](https://github.com/VilleOjala/FMOD-Unity-Tools) | MIT | Requires FMOD middleware + FMOD Studio project | **REJECTED** — commercial middleware dependency; directive forbids unverified external runtime licensing. |
| [bitemdev/com.bitemdev.audio-engine](https://github.com/bitemdev/com.bitemdev.audio-engine) | **none found** (no LICENSE file, GitHub API license: null) | n/a | **REJECTED** — no license = all rights reserved by default. |
| [lbarimi/metroidvania-studio](https://github.com/lbarimi/metroidvania-studio) | MIT | Browser map editor with JSON export | **REFERENCE ONLY** — schema studied; VEIL ships its own authored `VeilRoomGraph` (compile-time topology, no import step to break). |
| [SuperValou/SceneLoading](https://github.com/SuperValou/SceneLoading) | **none found** (GitHub API license: null) | targets 2019.4 | **REJECTED** — no license + outdated; VEIL keeps `SceneFlow` (fade + additive load/unload, Bootstrap persistence). |
| [OndrejNepozitek/Edgar-Unity](https://github.com/OndrejNepozitek/Edgar-Unity) | MIT | Procedural dungeon focus | **REJECTED** as dependency — free version lacks the platformer generator and VEIL's campaign must stay intentionally authored; graph concepts noted. |

**New dependencies: 2 (both MIT, both `produktivkeller` audio packages).**
World connectivity, room state, minimap and music direction are native VEIL systems
(`VeilRoomGraph`, `VeilMusicDirector`, `VeilAudioManager`, `VeilSurfaceAudio`,
`VeilVoiceQueue`, `MapScreen` node view) because no inspected repo provides an
authored-topology Metroidvania room graph with state preservation under MIT.

## Advanced-systems scan (December 2026 — Phase 1, library acquisition)

Candidates verified through the GitHub API (license field, activity, archive status):

| Repository | License (verified via API) | Decision | Reason |
|---|---|---|---|
| [Unity-Technologies/2d-animation-samples](https://github.com/Unity-Technologies/2d-animation-samples) | **none declared** (API license: null) | **REJECTED** as import / REFERENCE ONLY | No license file on the repo; VEIL already ships 26 animation sheets + controllers generated by its own pipeline (VeilAssetPipeline.BuildAnimations). Skeletal rigs would require re-authoring characters; documented as future work. |
| [inkle/ink](https://github.com/inkle/ink) | MIT | **REFERENCE ONLY** | Engine is MIT, but inkle/ink-unity-integration returns NOASSERTION and VEIL already has a working localized (EN/AR + RTL) JSON dialogue system with DialogueUI/DialogueLibrary/DialogueTrigger. Adding ink would create a second, competing dialogue architecture — forbidden by the no-duplicates rule. |
| [Unity-Technologies/com.unity.cinemachine](https://github.com/Unity-Technologies/com.unity.cinemachine) | Unity Companion License (UPM package) | **REFERENCE ONLY** | VEIL's CameraRig2D (follow + look-ahead + trauma shake via CameraRig2DShaker) is integrated with gameplay and combat feedback. Swapping to Cinemachine would replace a working system without a documented technical gain. |
| [Unity-Technologies/UIToolkitUnityRoyaleRuntimeDemo](https://github.com/Unity-Technologies/UIToolkitUnityRoyaleRuntimeDemo) | MIT | **REFERENCE ONLY** | Entire UI layer is uGUI (HUD, menus, map, journal, dialogue); mixing UI Toolkit would split the UI architecture for no feature gain. |
| [Unity-Technologies/com.unity.multiplayer.samples.coop](https://github.com/Unity-Technologies/com.unity.multiplayer.samples.coop) | NOASSERTION (custom Unity license file) | **REFERENCE ONLY** | Boss Room architecture studied for host/join/ownership patterns; VEIL's NetPortal + NGO transport already implements the local co-op design. No code copied. |
| [Unity-Technologies/VisualEffectGraph-Samples](https://github.com/Unity-Technologies/VisualEffectGraph-Samples) | NOASSERTION | **REJECTED** | VFX Graph is 3D-render-pipeline focused; VEIL uses its own pooled sprite VFX system (VfxPool) under the 2D Renderer. |
| Netcode for GameObjects (`com.unity.netcode.gameobjects`) | Unity Companion License (official package, already in manifest) | **APPROVED (existing)** | Already integrated (VEIL_NETCODE define, NetPortal, VeilNetPlayer). Two-device validation remains pending real hardware. |

**New external dependencies this phase: 0.** All new gameplay systems (damage types,
hit-stop, energy, vulnerability windows, journal, save slots) are native VEIL code
because every candidate library was either unlicensed, duplicative of an existing
VEIL system, or 3D-only.

## Phase 2 continuation scan (December 2026 — progression & content expansion)

Candidates verified through the GitHub API and prior source-level inspections.
Every new system this phase is native VEIL code; no external dependency was
added because each candidate was either unlicensed, duplicative, or 3D-only.

| Domain | Candidate(s) re-checked | Decision | Reason |
|---|---|---|---|
| Memory puzzles | (no maintained MIT 2D puzzle-sequence framework found in scan) | **NATIVE** | `SequencePuzzleCore` (pure, seeded, deterministic) + `SequencePuzzle`/`MemoryGlyphStone` scene layer implementing `IInteractable` — testable without a scene |
| Quests | Ibralogue, ink (re-checked) | **NATIVE** | `VeilQuestLog` mirrors the authored 8-region campaign; ink/Ibralogue would add a second dialogue/quest stack |
| Fast travel | metroidvania-studio JSON export (re-checked) | **NATIVE** | extends the authored `VeilRoomGraph` — importing a second topology is forbidden by the no-duplicate-graph rule |
| New Game+ | (no OSS NG+ framework exists) | **NATIVE** | `NewGamePlus` with defined carryover set + enemy scaling; additive save fields, legacy-save safe |
| Achievements / Bestiary | Unity Gaming Services (requires account/online) | **NATIVE (offline)** | `VeilAchievements`, `VeilBestiary` persist to JSON in persistentDataPath; no online account |
| Skeletal 2D animation | Unity 2d-animation samples (re-checked) | **DEFERRED** | VEIL ships frame-based sprite animation; re-authoring both characters as skeletal rigs is future work |

**New external dependencies this phase: 0.** Integrated-library count stands at
3 MIT packages (simple-audio-solution, simple-coroutines, light2d) + official
Unity packages listed above.

Related docs: `VEIL_CAMPAIGN_COMPLETION_AUDIT.md` (repo root) — campaign
progression graph, per-segment status, softlock review, test coverage.
