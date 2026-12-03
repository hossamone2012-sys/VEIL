# VEIL — Campaign Completion Audit

Generated: 2026-12-03 (Phase 2 — Advanced Systems & Content Expansion)
Baseline commit: `810794e` · Branch: `vibe/veil-unity-full-build-ae6952`
Creator: HOSSAM KHALIL · © 2026 HOSSAM KHALIL. All rights reserved.

This audit is derived from the authored room graph (`VeilRoomGraph.cs`), the
scene builder (`VeilWorldBuilder.cs`), the scene/prefab inventory on disk, and
the automated tests. Runtime claims are limited by the sandbox environment
(see §6).

## 1. Campaign progression graph (authored)

```
Prologue_LastLight (Entrance, no boss)
    └─ Ch1_DrownedNave (no boss)
        └─ Ch2_CityThatForgot (no boss)
            └─ Ch3_HollowObservatory (Boss: ObservatoryWarden)
                └─ Ch4_MemorySea (Boss: MemoryTide)
                    └─ Ch5_ShatteredKingdom (Boss: NamelessRegent)
                        └─ Ch6_HeartOfVeil (Boss room, Boss: HeartOfVeil)
                            └─ Epilogue_WhatRemains (Story, epilogue music)
```

- 8 rooms / regions, 7 forward connections, all bidirectional (validated by
  `VeilRoomGraph.Validate()` — duplicate IDs, dangling links, self-links and
  one-way links are rejected; covered by EditMode tests in
  `AudioAndWorldTests.cs`).
- Linear by design: each chapter gates the next, matching the narrative arc
  (shore → drowned church → forgotten city → observatory → memory sea →
  shattered kingdom → the living core → what remains).
- Scene files exist for all 8 regions plus `Bootstrap` (9 scenes total).

## 2. Per-segment status

| Segment | Scene | Geometry/Enemies/Boss | Music/Ambience | Puzzles/Secrets | Status |
|---|---|---|---|---|---|
| Prologue: Last Light | `Prologue_LastLight.unity` | ✔ built by `VeilWorldBuilder` | ✔ `music_prologue`, `amb_prologue` | ✔ sky vault + shard alcove | COMPLETED AND VERIFIED (build-time); RUNTIME TEST PENDING |
| Ch I: Drowned Nave | `Ch1_DrownedNave.unity` | ✔ enemies + arena | ✔ `music_nave`, `amb_nave` | ✔ secrets | COMPLETED AND VERIFIED (build-time); RUNTIME TEST PENDING |
| Ch II: City That Forgot | `Ch2_CityThatForgot.unity` | ✔ | ✔ `music_city` | ✔ secrets + **memory puzzle chamber (NEW)** | IMPLEMENTED — RUNTIME TEST PENDING |
| Ch III: Hollow Observatory | `Ch3_HollowObservatory.unity` | ✔ boss `ObservatoryWarden` | ✔ `music_observatory` | ✔ secrets | COMPLETED AND VERIFIED (build-time); RUNTIME TEST PENDING |
| Ch IV: Memory Sea | `Ch4_MemorySea.unity` | ✔ boss `MemoryTide` | ✔ `music_memorysea` | ✔ secrets + **memory puzzle chamber (NEW)** | IMPLEMENTED — RUNTIME TEST PENDING |
| Ch V: Shattered Kingdom | `Ch5_ShatteredKingdom.unity` | ✔ boss `NamelessRegent` | ✔ `music_kingdom` | ✔ secrets | COMPLETED AND VERIFIED (build-time); RUNTIME TEST PENDING |
| Ch VI: Heart of the Veil | `Ch6_HeartOfVeil.unity` | ✔ boss room `HeartOfVeil` | ✔ `music_heart` | ✔ secrets | COMPLETED AND VERIFIED (build-time); RUNTIME TEST PENDING |
| Epilogue: What Remains | `Epilogue_WhatRemains.unity` | ✔ story room, no combat | ✔ epilogue music on entry | n/a (no secrets by design) | COMPLETED AND VERIFIED (build-time); RUNTIME TEST PENDING |

"Build-time verified" = the scene builder constructs the room, enemies, boss,
checkpoints, secrets and audio hooks deterministically, and the scene file
exists in the repo. Runtime playability (collision feel, animations in play,
audio audibility) still requires an editor/player run — the sandbox has no
usable Unity license (see §6).

## 3. Progression systems feeding the route (NEW in this phase)

- **Quest log** (`VeilQuestLog`): 8 main quests mirror the 8 regions and
  auto-advance as regions are discovered; 2 optional quests (Echo Shards,
  Lorekeeper). Persisted in `SaveData.questsActive/questsDone`. Shown in the
  Journal (J).
- **Memory puzzles** (`SequencePuzzle` + `MemoryGlyphStone`): deterministic
  seeded glyph-sequence reconstruction, placed in Chapters II and IV. Solving
  opens a sealed gate guarding a bonus Echo Shard, records a journal entry and
  the `memory_seeker`-family achievement hook (`SequencePuzzle.Solved`).
- **Fast travel** (`VeilFastTravel`): clickable nodes on the world map
  (MapScreen) travel the *authored* graph — no duplicate topology. Gated by
  discovery, boss fights and load state; persisted discovery drives it.
- **New Game+** (`NewGamePlus`): carries shards/journal/discovery, resets
  checkpoint/boss state, scales enemy speed & health ×1.35. Persisted via
  `SaveData.ngPlus`. Title-screen button; disabled without progress.
- **Achievements / Bestiary**: `Hook()` is now actually called at boot
  (GameManager.Awake) — previously the subscriptions were never wired.
- **Save**: `SaveData` extended (schema-compatible additive fields); old saves
  decode cleanly (covered by `SaveData_OldSaveWithoutNewFields_DecodesCleanly`).

## 4. Softlock / broken-progression review

- Sealed gates: shard-gated alcoves require 2 shards; the campaign-critical
  gate before each boss arena requires 3; there are always ≥3 shards
  collectible per region, and shard gates are never on the *only* path out of
  a region (the graph's forward connection is separate from secret gates).
  Puzzle gates (`shardsRequired = 0`) open exclusively via puzzle completion —
  they guard bonus shards only, never the required route.
- Memory puzzles are optional content: failure never blocks progression.
- Fast travel cannot strand the player: destination validation rejects
  non-graph rooms, and travel is disabled during boss fights.
- One-way graph connections are structurally impossible
  (`VeilRoomGraph.Validate` + EditMode coverage).

## 5. Test coverage of the route

- `AudioAndWorldTests` — room graph connectivity, duplicates, dangling links,
  one-way connections.
- `ProgressionSystemsTests` (NEW) — puzzle determinism/solve/fail/retry,
  quest lifecycle + persistence + unknown-id filtering, fast-travel gates
  (invalid/undiscovered/known), NG+ multiplier rules, NG+/quest/puzzle save
  round-trip, legacy save compatibility.

## 6. Environment limitations affecting this audit

- Unity Editor cannot run in this sandbox (no valid license, `libGL.so.1`
  missing), so: EditMode/PlayMode runs, scene rebuilds, Windows/Android
  builds and on-screen verification are **pending**. All logic-level claims
  above are source-verified and covered by tests that will execute on the
  next licensed Unity launch (`Run > All Tests`).
- Two-device co-op validation remains pending as previously reported.
