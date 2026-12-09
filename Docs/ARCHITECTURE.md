# Архітектура Shade

## 1. Загальна схема

```
                    ┌───────────────────────────── Gameplay ─────────────────────────────┐
 KeyboardInputSource│  PlayerController ── StateMachine<PlayerController>                │
 (PlayerInputSource)│   │  Config: PlayerMovementConfig (SO)   Grounded · Air · Dash ·      │
        ───────────►│   │  BodySensor (ground/wall/ceiling)    WallSlide · Hurt · Death ·   │
                    │   │                                      Attack                       │
                    │   ├─ PlayerContactSensor ──► PlayerReactions (enemy→Hurt, hazard→Death)│
                    │   └─ PlayerCombat  ◄── "Katana Slash" event ──┐                       │
                    │                                               │                       │
                    │  BaseEnemy ── StateMachine<BaseEnemy>          │                       │
                    │   Patrol/Charge/JumpEnemy/Flyer: Patrol · Charge · JumpToPlayer ·     │
                    │   FlyRoute · Swoop · Hurt · Death       (home-platform bounds)        │
                    │  Level: PathMover/MovingPlatform · Saw · TimedSpikeTrap ·             │
                    │         CrumblingPlatform · Checkpoint · RespawnSystem · LevelGoal    │
                    └──────────────┬──────────────────────────────┬──────────────────────────┘
                     events / read-only state                     │ AnimationEventRelay
                    ┌──────────────▼──────────────┐   ┌───────────┴──────────────┐
                    │ Animation layer              │   │ Presentation (VFX)        │
                    │ PlayerAnimationDriver        │   │ PlayerDust · PlayerDashFx │
                    │ EnemyAnimationDriver         │   │ PlayerSquash · HurtDeathFx│
                    │ → Animator params/triggers   │   │ CameraShake · GlowPulse · │
                    │ (controllers from            │   │ LanternSway · Checkpoint- │
                    │  AnimatorBuilder)            │   │ Lantern · FogBand         │
                    └──────────────────────────────┘   └──────────────────────────┘
                    ┌───────────────────────────── Flow / UI ─────────────────────────────┐
                    │ GameSession (DontDestroyOnLoad) · LevelFlow · SceneTransition ·       │
                    │ TitleScreen · EndScreen · LevelHud · TitleCard · PauseMenu            │
                    └──────────────────────────────────────────────────────────────────────┘
```

**Головне правило:** gameplay нічого не знає про анімацію та ефекти. Анімаційний шар і VFX тільки читають стан (`StateName`, швидкість, `Grounded`) або підписуються на події (`Jumped`, `Landed`, `Dashed`, `StateChanged`, `Hurt`, `Died`, `ActionPerformed`). Єдиний зворотний канал — Animation Event удару катаною. Він іде через `AnimationEventRelay` → `IActionEventReceiver` (`PlayerCombat`), бо саме анімація визначає момент удару.

## 2. Налаштування сцени та префабів

Усе збирається кодом: `Shade ▸ Build Everything` (або `Tools/unity.sh BuildEverything`).

| Об'єкт | Компоненти | Що призначається в Inspector |
|---|---|---|
| **Player** (шар Player, тег Player) | Rigidbody2D, CapsuleCollider2D (NoFriction), KeyboardInputSource, PlayerController, PlayerContactSensor, PlayerReactions, PlayerCombat, PlayerVisual, PlayerAnimationDriver, VFX-компоненти | `PlayerController.config` → `Config/PlayerMovementConfig.asset`; `solidMask` = Solid |
| └ Squash → **Visual** | SpriteRenderer, Animator (`Animations/Player/Player.controller`), AnimationEventRelay | — |
| **Ворог** (шар Enemy) | Rigidbody2D, Collider2D, PatrolEnemy / ChargerEnemy / JumperEnemy / FlyerEnemy, EnemyVisual, EnemyAnimationDriver | `config` → `Config/EnemyConfig_<Тип>.asset`; для Crow `route` |
| **Рівень** | `Level/Solid` (Rigidbody2D Static + CompositeCollider2D з BoxCollider2D-рядами, шар Solid), тайли, `RespawnSystem`, `LevelFlow`, камера з `CameraFollow` (bounds = розмір рівня) + `CameraShake` | `RespawnSystem.killY` |

**Підключити нового персонажа або юніта:** клас-нащадок `BaseEnemy`, кадри в `Art/Characters/<Name>/`, запис у `AnimatorBuilder` (таблиця кліпів), метод у `PrefabFactory`, літера в `LevelBuilder`.

**Підключити нову анімацію:** кадри `anim_i.png` → рядок у таблиці `AnimatorBuilder` (fps, loop) → стан і перехід за параметром.

## 3. Ключові компоненти

### PlayerController + стани
- **Відповідальність:** фізика гравця й API руху для станів. Ввід не читає напряму, а бере його з `PlayerInputSource`.
- **Цикл:** `Update` → `Machine.Tick`; `FixedUpdate` → `Sensor.Refresh()`, оновлення coyote/wall-coyote міток → `Machine.FixedTick`.
- **Рух:** через `Rigidbody2D.linearVelocity`. Горизонталь — `ApplyHorizontal` з окремими accel / decel / turn. Вертикаль — `ApplyJumpGravity` змінює `gravityScale`: падіння ×1.65, обрізаний стрибок ×2.4, зависання біля вершини ×0.55.
- **Переходи:**

| Зі стану | Умова | У стан |
|---|---|---|
| Grounded | немає землі | Air (стартує coyote) |
| Grounded | буферизований стрибок | Air (Jump Ground) |
| Grounded / Air / WallSlide | Shift + `CanDash` + cooldown | Dash (це й удар: `PlayerCombat` у кожному `FixedUpdate` рубає бокс ривка, ворог раз за ривок; Animation Event `Dash Slash` лише логує; броня спереду → `TryHurt` −1 серце → Hurt/Death перериває ривок) |
| Air | приземлився, vy ≤ 0 | Grounded |
| Air | падає й тисне в стіну | WallSlide |
| Air | стрибок і coyote → ground jump; стіна або wall-coyote → wall jump; `CanDoubleJump` → double | Air |
| Dash | 0.15 с + зависання 0.04 с або стіна | Air / Grounded (dash-jump скасовує в стрибок) |
| будь-який | ворог (не invulnerable): `Health` −1 серце, ще є серця | Hurt → через 0.35 с Air/Grounded |
| будь-який | серця закінчились (`Health.Died`) або небезпека (`Health.Kill`) | Death → через 1.1 с `RespawnSystem.RequestRespawn()` (екран смерті, див. нижче), повні серця |
| Grounded / Air | J (альтернатива) | Attack → через 0.38 с назад; після самого удару Shift скасовує в Dash |

### Health і бій
- **`Health`** (`Scripts/Core`) — лише число й події, жодних знань про стани. `PlayerController` (3 серця з `PlayerMovementConfig.maxHearts`) і `BaseEnemy` (`EnemyConfig.maxHealth`, за замовчуванням 1) підписуються: `Damaged` → Hurt (якщо живий), `Died` → Death. `LevelHud` і VFX читають ті самі події/значення.
- **Удар катаною:** `PlayerCombat` на Animation Event б'є боксом перед гравцем і викликає `BaseEnemy.TakeHit(from)` → `SlashResult { Ignored, Blocked, Damaged, Killed }`. `EnemyConfig.frontArmored` + гравець з того боку, куди дивиться ворог → `Blocked`: ворог не ушкоджений, гравець втрачає 1 серце (`PlayerController.TryHurt`; якщо невразливий — `PushBack`/`Knockback`). Ривок теж б'є: бокс `dashBoxCenter/Size`, `HashSet` ворогів на один ривок (`PlayerDashState.DashId`), під час ривка `PlayerReactions` ігнорує контактну шкоду (її замінює результат удару). Тест: Animation Event `Dash Slash` логує `[Action] Dash Slash` один раз за ривок (`ActionFired`). Події `EnemyKilled` / `SlashBlocked` слухає `CombatFx` (hit-stop, іскри, спалах, тряска).

### Екран смерті
- Death-стан після `deathDuration` викликає `RespawnSystem.RequestRespawn()`. Якщо `deathScreenEnabled` (його вмикає `LevelBuilder`), система один раз піднімає `DeathScreenRequested` і чекає вибору (`AwaitingConfirmation`), інакше респавнить одразу (так працюють тести). Падіння нижче `killY` теж іде через `Die()` → Death → екран.
- `LevelFlow` показує `DeathScreen` (панель, мазок, ханко, `MenuList`: «Спробувати знову» вибрано одразу, «Головне меню»), зупиняє таймер, ігнорує Esc/R. «Спробувати знову» → `RespawnSystem.ConfirmRespawn()` → `RespawnPlayer()` (+1 смерть, повні серця, чекпоінт); «Головне меню» → `QuitToMenu`. Гравець лишається мертвим (`IsDead`), тому подвійних смертей немає.
- Звуки меню слухає `SceneAudioWatcher` через події `MenuList` (`Moved/Confirmed/Opened/Closed`).

### BaseEnemy
- **При старті** сканує свою платформу (`HomeMinX..HomeMaxX`). `MoveHorizontal` і стрибки затискаються в ці межі, тому ворог фізично не може зійти з платформи.
- **Поведінки — стани з фазами:**
  - Charge: windup → charge → recover;
  - JumpToPlayer: windup → балістичний стрибок `v = (dx/T, g·T/2)` → land;
  - Swoop: windup → dive → return.
- **Реакція патруля** (`EnemyPatrolState.Reaction`) — делегат «що робити, коли помітив гравця». Так новий тип ворога збирається з готових станів без змін ядра.

### Анімаційний шар
- **PlayerAnimationDriver** пише параметри `Speed`, `VerticalSpeed`, `Grounded`, `Dashing`, `WallSliding`, `Dead` і тригери `DoubleJump`, `Hurt`, `Attack`. Повна таблиця — у `Docs/notes/animation-states.md`.
- **EnemyAnimationDriver** перетворює `StateName` ворога на int `Mode`, тому новому ворогу потрібен лише контролер.
- **Animation Event** стоїть на кадрі `attack_2`: `OnActionEvent("Katana Slash")`. `PlayerCombat` пише `Debug.Log` один раз за помах (прапорець `ActionFired`) і б'є ворогів у боксі перед гравцем.

### Рівні
- **ASCII-формат** (`Assets/Shade/Levels/*.txt`): сітка тайлів і спавнів плюс мета-рядки з параметрами (`platform`, `saw`, `trap`, `crumble`, `crow`, `sign` тощо).
- **`LevelBuilder`** збирає сцену. Розширюється через `MetaHandlers` і `SceneHooks`, а префаби — через `PrefabFactory.PrefabHooks` і `ExtraBuilders`. Так модулі анімації, VFX, перешкод і flow додані без редагування ядра білдера.

## 4. Перевірка

- **48 PlayMode-тестів** (`Tools/run_tests.sh`): рух, вороги, реакції, атака й Animation Event, перешкоди, ігровий цикл.
- **Smoke-test білду:** `Shade.app/Contents/MacOS/Shade -shade-smoketest <dir>` проходить усі сцени, зберігає скриншоти й лог помилок.
