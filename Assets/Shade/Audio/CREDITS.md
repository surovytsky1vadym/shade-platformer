# Audio credits and licences

All third-party audio below is **CC0 1.0 (public domain)**: no attribution is required, it is listed for transparency.
Clips were converted to mono 16-bit WAV (SFX) with ffmpeg, some trimmed; the music file is used as is (OGG).
File names in `Sfx/` are prefix + index; the prefix is what the SoundBank builder (`Shade/Build Sound Bank`) groups by.

| Pack | Author | URL | Licence | Used for |
|---|---|---|---|---|
| Impact Sounds | Kenney | https://kenney.nl/assets/impact-sounds | CC0 | `step_*` (footstep_grass), `land_*`, `enemy_hit_*`, `enemy_death_*`, `enemy_kill_*`, `player_hurt_*`, `player_death_*`, `block_*`, `checkpoint_*` (bell), `goal_*` (bell), `trap_extend_*`, `crumble_fall_*`, `toad_land_*` |
| RPG Audio | Kenney | https://kenney.nl/assets/rpg-audio | CC0 | `katana_*` (knifeSlice, drawKnife), `crumble_shake_*` (creak), `trap_warn_*` (metalClick), `trap_retract_*` (metalLatch) |
| Interface Sounds | Kenney | https://kenney.nl/assets/interface-sounds | CC0 | `ui_*`, `title_start_*` |
| Digital Audio | Kenney | https://kenney.nl/assets/digital-audio | CC0 | `heart_lost_*` (lowDown) |
| Swishes Sound Pack | qubodup | https://opengameart.org/content/swishes-sound-pack | CC0 | `jump_*`, `doublejump_*`, `walljump_*`, `dash_*` |
| Boar | fvcalderan | https://opengameart.org/content/boar-0 | CC0 | `boar_snort_*` |
| Crow caw | Snabisch | https://opengameart.org/content/crow-caw | CC0 | `crow_caw_*` |
| Frog Croaks | ezduzziteh | https://opengameart.org/content/frog-croaks | CC0 | `toad_jump_*` |
| Crickets Ambient Noise - loopable | 2DPIXX | https://opengameart.org/content/crickets-ambient-noise-loopable | CC0 | `Ambience/crickets_loop` |
| windy ambient noise | some-weirdo | https://opengameart.org/content/windy-ambient-noise | CC0 | `Ambience/wind_loop` (first 90 s, mono, 32 kHz) |
| Hot Springs Town | Kistol (OGA user caesura) | https://opengameart.org/content/hot-springs-town | CC0 | `Music/hot_spring_town` (menu and level music) |

## Generated in this project

`Sfx/wall_slide_loop.wav` (filtered pink noise) and `Sfx/saw_loop.wav` (harmonics with a tremolo) were synthesised with
ffmpeg (`anoisesrc` / `aevalsrc`), so they carry no third-party licence. Some clips are pitch-shifted copies of the sources above
(`player_death_0`, `checkpoint_0`).
