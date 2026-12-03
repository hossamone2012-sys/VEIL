# VEIL tool integration audit

## Godot version

The project runs on Godot 4.7.2 stable. The project was imported and smoke-tested with that exact binary.

## Verified external candidates

- **LimboAI v1.8.1** explicitly updates engine builds to Godot 4.7.2. It is a native/GDExtension behavior-tree and state-machine addon. It was not copied into the game because this sandbox does not provide a verified prebuilt extension for the target renderer/platform, and installing its source without building would create an unused dependency.
- **Phantom Camera v0.11.0.3/v0.11.0.4** includes fixes for Godot 4.7.1. VEIL uses a native Camera2D with smoothing, limits, drag/look-ahead behavior, and boss framing. Adding Phantom Camera would duplicate the working camera system without improving the tested build.
- **Dialogue Manager v4.2.0** targets Godot 4.7. VEIL uses a small native dialogue/state layer because the current game has short authored lines rather than a large branching dialogue database. This avoids adding a plugin that would remain unused.

The above compatibility claims were checked against the projects' release pages during this upgrade. The project does not claim that any of these addons are installed. No third-party code or assets were copied into the final build.

## Implemented native equivalents

- `scripts/game_state.gd`: explicit main-menu, playing, dialogue, paused, boss, dead, and complete states.
- `scripts/audio_manager.gd`: Master, Music, SFX, and Ambient buses plus saved volume values.
- `scripts/vfx.gd`: lightweight reusable hit, dash, collectible, and boss burst effects.
- `scripts/touch_controls.gd`: responsive multi-touch action buttons, hidden on ordinary desktop runs.
- `scripts/player.gd`: actual Area2D attack hitbox, movement buffer/coyote time, dash, wall jump, health, invulnerability, and animation player.
- `scripts/enemy.gd`: state-driven patrol/detect/chase/attack/hurt/dead behavior.
- `scripts/boss.gd`: intro, telegraph, attack, recovery, stagger, and two-phase behavior.

## External production tools

Pixelorama, Aseprite Wizard, Material Maker, Tiled, FMOD, Panku Console, GdUnit4, and the Maaack template were not copied into the game. They are external/editor or middleware tools, not runtime requirements. The project uses native Godot testing and procedural original visuals so the delivered build remains reproducible in this environment. Android export still requires an Android SDK and signing key.
