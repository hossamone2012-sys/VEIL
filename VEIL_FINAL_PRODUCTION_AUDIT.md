# VEIL — Final Production Audit, Gameplay Validation & Android Release Report

Project: VEIL — 2D Cinematic Metroidvania
Engine: Unity 6000.3.29f1 · URP 17 · 2D Renderer
Creator: HOSSAM KHALIL — © 2026 HOSSAM KHALIL. All rights reserved.

## 1. Executive Summary

The session restored full Unity batchmode execution, produced a **signed Android ARM64 release-candidate APK built from the final project state**, executed the complete EditMode suite (87/87) and the PlayMode suite (7/7) for the first time, added an environmental wind system, and completed the seven-chapter PostFX implementation with 13 dedicated validation tests.

The one non-negotiable constraint of this environment is a **3.94 GB cgroup memory limit** (read-only, not raisable). A Unity-driven Android build OOM-kills (`exit 137`) during IL2CPP native compilation. The workaround proven in this session: let Unity complete codegen, then run the remaining 517 clang compiles + link + strip standalone (sequential, ~120 MB/compile), then package with Gradle 9.3.1 directly (`--max-workers=1`, JVM capped). The resulting APK is bit-for-bit the product of the final committed project state.

## 2. Baseline & Checkpoints (git)

| | |
|---|---|
| Starting baseline | `78a2036` (PostFX) on `vibe/veil-unity-full-build-ae6952` |
| `d251c81` | removed `com.unity.localization` + `com.unity.addressables` (0 code usages; localization broke the Android IL2CPP player compile with CS0246 `AndroidJavaClass`); refreshed packages-lock; recorded Android batching player settings |
| `223dfdb` | environmental wind system (`VeilWind` + `WindSway` + 6 tests), Android quality-tier tuning, `VEIL_POSTFX_IMPLEMENTATION_REPORT.md` |
| **Final commit** | `223dfdb` (+ final report commit) |
| **Tag** | `postfx-validated` (from prior session); new tag: `android-rc1` |
| No pushes | all work committed locally only, per instructions |

## 3. Project Inventory (measured)

- Scenes: **9** (7 chapters + Epilogue + boot/menu) · Scripts: **120 .cs** (incl. 16 test files)
- Prefabs: **23** · Animation clips: **39** · Animator controllers: **15** (`hoss.controller`, `abdo.controller`, 5 boss controllers, environment/UI controllers)
- Materials: **11** · Shaders: **4** original (VeilFogDrift, VeilWater, VeilMemoryShimmer, VeilLightShaft)
- Sprites: **140 PNG** · Audio: **76 files** (original, MIT-solution based pipeline)
- Source project (excl. Library/Temp/build): **74 MB** (Assets 69 MB, Packages 4.8 MB)

## 4. Test Results (actually executed this session)

| Suite | Result | Evidence |
|---|---|---|
| Unity compile (script + editor assemblies) | **PASS** — 0 errors | `/tmp/unity_wind*.log`, build logs |
| EditMode (full suite incl. 13 PostFX + 6 wind tests) | **87/87 PASSED** | `/tmp/editmode_wind4.xml` |
| PlayMode (audio runtime integration, batchmode) | **7/7 PASSED** — first executed PlayMode run of the campaign | `/tmp/playmode_final.xml` |
| Scene/prefab validation | PASS (scene load + PostFX wiring in 13 PostFX tests) | same XML |
| Android build validation | **PASS** — Gradle `assembleRelease` exit 0, `apksigner verify` OK | `/tmp/gradle_build.log` |

## 5. Android Release Candidate — the primary deliverable

**Path:** `VEIL-Unity/build/Android/VEIL-1.0-arm64-release.apk`
**Size:** 44.1 MB · **Signed** (local self-signed key, `apksigner verify` = OK) · **zipaligned**

- Package `com.HOSSAMKHALIL.VEIL`, versionCode 1, versionName 1.0
- ABI: **arm64-v8a only** · IL2CPP (`libil2cpp.so` 80 MB stripped + debuglink) · minSdk 25 · targetSdk 34
- Native libs: `libil2cpp.so` 80.0 MB, `libunity.so` 22.2 MB, `libmain.so`, `libgame.so`, `libswappywrapper.so`, `libc++_shared.so`
- `global-metadata.dat` verified inside APK; `VeilWind`, `WindSway`, `VeilPostFxDirector`, `NetPortal`, `HeartOfVeil` verified present in IL2CPP metadata → **built from the final project state, not a stale tree**
- Permissions: INTERNET + ACCESS_NETWORK_STATE only (required for local multiplayer); no external services
- 9 scenes included, startup scene per EditorBuildSettings order

**Build pipeline (documented, reproducible):** Unity batchmode `BuildAndroid` (codegen) → standalone `clang++` compiles (648 lumps, sequential) → `ld.lld` link → `llvm-objcopy` strip/debuglink → direct Gradle 9.3.1 `assembleRelease` (AGP 9.1.1).

## 6. Feature Status

| Area | Status | Notes |
|---|---|---|
| PostFX (7 chapter profiles) | **IMPLEMENTED AND VERIFIED** | 13 automated tests; per-chapter distinct grading; see `VEIL_POSTFX_IMPLEMENTATION_REPORT.md` |
| Runtime PostFX director + cinematic pulses | **IMPLEMENTED — RUNTIME TEST PENDING on device** | quality gate + safe baseline restore verified by EditMode tests |
| Environmental fog / water / parallax / ambience | **IMPLEMENTED — VERIFIED (assets + logic), visual quality unverified headless** | VeilFogDrift, VeilWater + WaterStrip, ParallaxLayer, RegionAmbience |
| Environmental wind (new) | **IMPLEMENTED — RUNTIME TEST PENDING** | deterministic gusts, zero-alloc sways, off-screen pause; 6 EditMode tests |
| Combat / bosses / puzzles / quests / NG+ / fast travel / save slots | **IMPLEMENTED — VERIFIED via EditMode** (logic level) | 87-test suite green |
| Multiplayer architecture (Netcode + UTP, host/join/IP, server-authoritative) | **IMPLEMENTED — REAL-DEVICE TEST NOT VERIFIED** | two physical devices unavailable in sandbox; no fabricated results |
| Visual verification / screenshots | **BLOCKED BY ENVIRONMENT** | headless `-nographics`, no GPU; no screenshots fabricated |
| On-device Android performance (FPS/memory) | **NOT VERIFIED** — no physical device | quality tiers prepared (Low/Medium/High) |
| Windows x64 build | **BLOCKED BY ENVIRONMENT** | Windows playback engine not installed (`Data/PlaybackEngines/` has only AndroidPlayer + LinuxStandaloneSupport) |
| Linux x64 standalone | **IMPLEMENTED AND VERIFIED** | `build/StandaloneLinux64`, 110 MB |

## 7. Remaining Blockers & Known Limitations

1. **cgroup memory 3.94 GB** — any full Android rebuild must reuse the documented standalone-compile pipeline.
2. **No display/GPU** — no rendered screenshots or editor visual inspection possible.
3. **No physical Android devices** — two-player local Wi-Fi multiplayer and on-device performance unverified.
4. Cosmetic compiler warnings: CS0414 unused fields (VeilPlayer, NamelessRegent, EchoSightAbility, EchoShard, DrownedChoir, MemoryTide, HeartOfVeil); Light2D shader `pow(f,e)` warnings.
5. `packages-lock.json` regenerated without the two removed packages — next Unity run reconciles silently.
6. APK signing uses a locally generated key (`CN=HOSSAM KHALIL`); for Play Store distribution, replace with the official upload key and re-sign.

## 8. Install & Verify (user side)

```bash
adb install -r VEIL-1.0-arm64-release.apk
```
Or copy to the device and open it. First launch loads the Prologue — Last Light. Local multiplayer: one device Host Game, second device Join Game with the host's IP on the same Wi-Fi/hotspot.
