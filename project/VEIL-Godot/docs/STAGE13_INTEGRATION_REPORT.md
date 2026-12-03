# VEIL Stage 13 — Movement, Animation & Combat Feel

## Implemented in this package
- Player movement tuning: acceleration/friction retained, double jump added, coyote time and jump buffering retained, wall jump retained, variable-height jump retained.
- Dash now stores a facing direction at activation and has slightly reduced cooldown.
- Two-hit combo timing and second-swing arc feedback.
- Landing feedback arc, procedural idle bob/shadow, double-jump particle burst.
- Camera hit shake (small and short) tied to player damage.
- Enemy visual pulse/hover and damage flash; stalker vertical physics; wisp float motion.
- Hollow Sentinel phase 2 cycles through four attack patterns and receives clearer attack/phase story cues.
- New story milestone lines for three Echo Shards, expanded prologue, boss context, phase transition, and chapter epilogue.
- Menu buttons receive clearer theme overrides.

## Reference projects
The supplied repositories were inspected for design patterns. This project keeps its original VEIL architecture and does not blindly copy the reference controllers. Movement logic is adapted to VeilPlayer; presentation and combat remain project-specific.

## Known limits / verification
- Godot Engine is not installed in this environment; the project could not be launched or exported here.
- The character is still procedurally drawn; this is not a full sprite-sheet or skeletal animation rig.
- The combo is a timed two-step visual/combat sequence; a full authored animation set and input buffering for attack are future work.
- UI layout remains mostly existing dynamic Control nodes; visual styling is only partially upgraded.
- This ZIP is source project, not a fresh Android export. Open in Godot 4.7 and run the main scene to validate.

## Controls
A/D or arrows: move | Space/J: jump and double jump / wall jump | K or mouse: attack combo | L or Shift: dash | P/Esc: pause | E: interact/continue.

## Story
Prologue: Sea of Ash. The world was sealed rather than destroyed. Recover three Echo Shards to unlock the Observatory. The Hollow Sentinel, once a memory guardian, now protects the seal. Phase II begins when its memory fractures. The chapter ends with Hossam and Abdo restoring the first dawn.

## Credits
VEIL — Echoes of the Lost World
Developed by Hossam Khalil & Abdo
