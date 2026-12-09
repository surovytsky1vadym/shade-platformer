# Animation States & Reactions (тиждень 2)

Гілка `feature/animation-states`. Ролі: Framework Architect, Movement Animation Dev, Action & Feedback Animation Dev.

## Що додано

**Геймплей (нічого не залежить від анімації):**
- `Player/States/PlayerReactionStates.cs`: `PlayerHurtState` ("Hurt"), `PlayerDeathState` ("Death"), `PlayerAttackState` ("Attack").
- `PlayerController`: `HurtState/DeathState/AttackState`, `TryHurt(from)`, `Die()`, `IsInvulnerable`, `IsDead`, `InvulnerableUntil`, `AttackRequested`, події `Hurt`, `Died`, `ActionPerformed(string)`.
- `PlayerMovementConfig`: секція "Hurt / death / attack" (тривалості, хітбокс удару).
- `PlayerReactions` (замість `PlayerBumpReaction`, той самий .meta/GUID): контакт з ворогом -> Hurt, небезпека -> Death, клавіші H / N.
- `PlayerCombat`: `OnActionEvent("Katana Slash")` - єдине місце, де відбувається удар (лог `[Action] Katana Slash` один раз за змах + 1 влучання по ворогах у боксі перед гравцем).
- Вороги: `BaseEnemy.Hurt(from)`, `Kill()`, `TakeHit(from)` (2 удари = смерть, `hitsToKill`), `IsDead`; стани `EnemyHurtState` (0.3 с) і `EnemyDeathState` (стоп, безпечний, деактивація через 1.5 с). `PlayerContactSensor` ігнорує мертвих ворогів.
- `EnemyDebugKeys` (U / I) - висить на гравці, не в ядрі.

**Шар анімації (`Scripts/Animation`):** `AnimatorParams.cs` (назви параметрів), `PlayerAnimationDriver`, `EnemyAnimationDriver`, `AnimationEventRelay`, `IActionEventReceiver`. Драйвери лише читають геймплей і пишуть параметри Аніматора.

**Editor:** `Editor/Animation/AnimatorBuilder.cs` - генерує кліпи й контролери в `Assets/Shade/Animations/<Character>/`, реєструється в `PrefabFactory.PrefabHooks` ([InitializeOnLoad]) і викликається з `BatchTools.BuildEverything` перед збіркою префабів. Меню: `Shade > Build Animations`. Ассети оновлюються на місці, тож GUID не змінюються.

## Керування для перевірки

| Клавіша | Дія |
|---|---|
| J | Удар катаною (на землі й у повітрі) |
| H | Тест Hurt гравця |
| N | Тест Death гравця (респавн через ~1.1 с) |
| U | Hurt найближчого ворога |
| I | Kill найближчого ворога |

## Параметри Аніматора

**Player:**

| Параметр | Тип | Джерело |
|---|---|---|
| Speed | float | abs(vx) відносно землі |
| VerticalSpeed | float | vy |
| Grounded | bool | `Sensor.Grounded` |
| Dashing | bool | стан "Dash" |
| WallSliding | bool | стан "WallSlide" |
| Hurt | trigger | подія `Hurt` |
| Dead | bool | стан "Death" |
| Attack | trigger | перехід у стан "Attack" |
| DoubleJump | trigger | `Jumped(JumpKind.Double)` |

**Вороги (усі):** `Mode` (int, `EnemyMode`: Idle 0, Move 1, Windup 2, Attack 3, Rise 4, Fall 5, Land 6, Recover 7, Hurt 8), `Speed` (float), `Hurt` (trigger), `Dead` (bool).

Відповідність `BaseEnemy.StateName` -> Mode: Idle=0; Patrol, Fly=1; ChargeWindup, JumpWindup, SwoopWindup=2; Charge, Swoop=3; Jump=4; Fall=5; Land=6; Recover=7; Hurt=8. Невідомі імена -> Idle; власні додаються через `EnemyAnimationDriver.Map(name, mode)`.

## Стани -> кліпи

Player (fps): idle 6, run 16, jump 10, fall 10, land 12 (час, вихід у idle/run), dash 24, wallslide 8, doublejump 20 (потім fall), hurt 12 (час), death 11 (hold), attack 32 (час). Кліп `attack` має AnimationEvent на кадрі `attack_2` (t = 2/32 с) -> `OnActionEvent("Katana Slash")`.

Вороги: контролер на кожного, вузол на кліп, `Any State -> вузол` за `Mode` (+ `Dead == false`). Mode без кліпа використовує вузол idle. Ashigaru: idle, walk. Boar: walk (Idle і Move), windup, charge, recover. Toad: idle, walk, crouch (Windup), jump, fall, land. Crow: fly (Idle і Move), windup, swoop. Усі мають hurt і death. Переходи: `hasExitTime = false`, duration 0 (піксель-арт), крім attack/hurt/land/doublejump, які виходять за часом.

## Як додати нового анімованого персонажа

1. Кадри `Assets/Shade/Art/Characters/<Name>/<anim>_<i>.png` (з Tools/generate_art.py).
2. Додати `<Name>` у `AnimatorBuilder.Characters` (і за потреби fps у `ClipSettings`).
3. Префаб має дочірній об'єкт "Visual" зі SpriteRenderer; ворог - нащадок `BaseEnemy`. Builder сам додасть Animator, `AnimationEventRelay` і `EnemyAnimationDriver` (код не потрібен). Якщо потрібна нова анімаційна поведінка - нові назви кліпів у таблиці `modeClips` або `EnemyAnimationDriver.Map`.
4. `Shade > Build Everything`.

## Як перевірено

- `Tools/unity.sh BuildEverything`: без помилок і попереджень від Shade-коду.
- `Tools/run_tests.sh`: 19/19 (11 старих + 8 нових у `ReactionTests.cs`): hurt повертає керування й рух; death респавнить у точці респавну; удар логує рівно один раз і б'є ворога попереду (не позаду), 2 удари вбивають; удар у повітрі; мертвий ворог не тригерить контакт і деактивується; живий ворог ранить; інтеграційний тест на реальному префабі: AnimationEvent справді викликає лог один раз, Аніматор переходить Idle -> Attack -> Idle -> Hurt -> Death.
- Візуально в Play Mode вручну не дивився (headless середовище): клавіші H/N/U/I і J варто перевірити очима.

## Проблеми й рішення

- `Kill()` до `Start()` ворога перезаписувався `DefaultState` -> у `Start` додано перевірку `Machine.Current == null`.
- Шар Default фізично колайдиться з гравцем, тому "вимкнення контакту" зроблено не зміною шару, а фільтром `IsDead` у `PlayerContactSensor` і в хітбоксі удару.
- Анімаційна подія приходить лише на об'єкт з Animator ("Visual"), а логіка на корені -> `AnimationEventRelay` пересилає виклик через `IActionEventReceiver`.
- Щоб кліпи й контролери не міняли GUID при перебудові, `AnimatorBuilder` оновлює ассети на місці (очищає стани/параметри контролера, перезаписує криві кліпа).
- Після респавну "застряглі" тригери (Hurt/Attack/DoubleJump) скидаються в `PlayerAnimationDriver`.
- Контролери гравця: усі переходи з Any State мають умову `Dead == false`, щоб Death не переривалась.
