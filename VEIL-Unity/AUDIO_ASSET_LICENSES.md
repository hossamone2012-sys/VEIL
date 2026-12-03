# VEIL — Audio Asset Licenses

Created by HOSSAM KHALIL
© 2026 HOSSAM KHALIL. All rights reserved.

## 1. Original VEIL audio content (100% of shipped audio)

Every audio file shipped in the game lives in
`VEIL-Unity/Assets/VEIL/Resources/Audio/` and was **generated procedurally for
VEIL** by the project's own synthesis tools:

- `veil_tools/gen_audio.py` — additive/subtractive synthesis of the original 36
  tracks (region themes, boss themes, ambience beds, core SFX).
- `veil_tools/gen_audio2.py` — audio expansion: menu/epilogue themes, 7 combat
  tense stems, victory/game-over stingers, zone ambience beds, 12 footstep
  variants (stone / metal / wood / wet), and the UI / boss / enemy / world SFX set.

- **Author / copyright holder:** HOSSAM KHALIL
- **License:** All rights reserved, part of the VEIL project (© 2026).
- **Third-party content:** none. No samples, loops, recordings, or ripped audio
  from any external source are included. No copyrighted game soundtracks were used.
- **Format:** 44.1 kHz 16-bit PCM WAV, generated with anti-clipping envelopes and
  normalization inside the generators.

### Inventory (counts at time of writing)

| Category          | Naming pattern                     | Notes                                  |
|-------------------|------------------------------------|----------------------------------------|
| Music             | `music_<region>.wav` (7)           | One theme per campaign region          |
| Combat stems      | `music_<region>_tense.wav` (7)     | Loopable, blended by VeilMusicDirector |
| Menu / epilogue   | `music_menu.wav`, `music_epilogue.wav` | Seamless loops                     |
| Boss themes       | `music_boss_*.wav` (5)             | One per boss                           |
| Stingers          | `music_victory.wav`, `music_gameover.wav` | One-shots                      |
| Ambience          | `amb_<region>.wav` (7) + `amb_zone_*.wav` (3) | Region beds + zone layers   |
| Core SFX          | `sfx_*.wav` (17 legacy + 13 new)   | Movement, combat, UI, world events     |
| Footsteps         | `step_{stone,metal,wood,wet}_{1-3}.wav` (12) | Surface variants, no-repeat |

## 2. Third-party audio *code* (no audio content)

| Package | Version | License | Role | Content bundled |
|---------|---------|---------|------|-----------------|
| [PRODUKTIVKELLER/simple-audio-solution](https://github.com/PRODUKTIVKELLER/simple-audio-solution) | v0.2.11 (local copy in `Packages/com.produktivkeller.simple-audio-solution`) | MIT | Runtime sound-event playback (voice limits, stealing, variants) via `SoundEvent` + `SoundEventInstanceManager` | **None** — code only, zero audio files |
| [PRODUKTIVKELLER/simple-coroutines](https://github.com/PRODUKTIVKELLER/simple-coroutines) | local copy in `Packages/com.produktivkeller.simple-coroutines` | MIT | Compile dependency of the package above | None |

The MIT license text of both packages is preserved inside
`Packages/com.produktivkeller.*` (package copies) and their upstream
repositories. No audio data of any kind originates from these packages.

## 3. Placeholders and honesty statement

No placeholder audio is labeled as professional voice acting. VEIL currently
ships **no voice-over recordings**; dialogue uses procedural blip sounds via
`VeilVoiceQueue`. If voice content is added later, each recording must be added
to this file with author, license, and source before shipping.
