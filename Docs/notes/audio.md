# Звук

Звук підписується на події геймплею так само, як VFX (рішення 9 і 19): код гравця, ворогів і рівня нічого не знає про аудіо.

## Шари

| Файл (`Scripts/Audio/`) | Роль |
|---|---|
| `SoundId` | enum усіх звуків (значення явні й лише додаються) |
| `SoundBank` (SO, `Audio/Resources/SoundBank.asset`) | на кожен звук: кліпи (випадковий вибір без повтору), volume, pitch, pitchVariance, spatial, loop, cooldown |
| `AudioService` | `DontDestroyOnLoad`, створюється сам. Пул із 20 джерел, канал музики з crossfade, шари ambience, гучності master/sfx/music (`PlayerPrefs`) |
| `PlayerAudio` | кроки за дистанцією, стрибки, dash, приземлення за силою удару, wall slide (loop), удар катаною на Animation Event, hurt, death |
| `EnemyAudio` | hurt/death; хрюк кабана на `ChargeWindup`, каркання ворони на `SwoopWindup`, жаба на `Jump`/`Land` |
| `CheckpointAudio`, `TrapAudio`, `CrumbleAudio`, `AudioLoop` (пила) | події рівня; пила — позиційний loop |
| `SceneAudio` + `SceneAudioWatcher` | музика й ambience за сценою (Title, Level*, End), звуки паузи, воріт, старту з титулки |

Позиційні звуки не використовують 3D-аудіо (камера на z = -10): гучність падає лінійно-квадратично між 7 і 22 одиницями від камери, панорама за різницею x.

## Підключити звук

- **Новий звук:** додати значення в `SoundId`, кліпи `Audio/Sfx/<prefix>_N.wav`, рядок у таблиці `AudioBankBuilder`, запустити `Shade/Build Sound Bank` (або Build Everything).
- **Викликати з коду:** `AudioService.Play(SoundId.Block, transform.position);` (позиційний) або `AudioService.Play(SoundId.HeartLost);`.
- Підключені підпискою на події в `PlayerAudio`: `Block`, `EnemyKill`, `HeartLost`. Ще не використано: `UiBack`.
- **Налаштування:** гучності — `AudioService.MasterVolume/SfxVolume/MusicVolume` (0..1).

## Підключення до префабів

`AudioHooks` (`PrefabFactory.PrefabHooks`) додає компоненти до префабів гравця, ворогів, чекпоінта, пастки, хиткої платформи й пили. Сцени не змінюються: музику, ambience й UI-звуки створює `AudioService` під час завантаження сцени.

## Джерела

CC0-пакети Kenney і OpenGameArt, повний список — `Assets/Shade/Audio/CREDITS.md`. Два loop-и (ковзання по стіні, пила) синтезовані ffmpeg. Загальний розмір аудіо близько 14 МБ (ambience і музика стискаються Vorbis при імпорті).

## Перевірка

`AudioTests`: подія `Jumped` дає запит `SoundId.Jump`/`DoubleJump`, hurt ворога дає `EnemyHit`, кожен `SoundId` має кліпи в банку.
