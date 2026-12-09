# Shade

2D-платформер про ніндзя-тінь, який пробирається нічним лісом під повним місяцем.
Проєкт курсу Unity Product Lab (KSE). Unity **6000.3.28f1**, Built-in Render Pipeline, Physics 2D.

**Референси:** Ninja Arashi (тіньова стилістика, пастки, ворог-самурай), Celeste (coyote time, jump buffer, wall jump, dash), N++ (точність руху, миттєвий рестарт), LIMBO (силуетна графіка).
Нічого не скопійовано буквально: персонаж, вороги, графіка й рівні власні.

## Керування

| Дія | Клавіші |
|---|---|
| Біг | A / D або ← / → |
| Стрибок (утримуй — вище) | Space / W / ↑ / K |
| Подвійний стрибок | стрибок у повітрі |
| Ривок — він же удар (dash-slash: рубає всіх ворогів на шляху) | Shift / L |
| Стрибок від стіни | притиснись до стіни в повітрі → стрибок |
| Удар катаною на місці (альтернатива ривку-удару) | J |
| Пауза / рестарт рівня | Esc / R |
| Меню (пауза, екран смерті, фінал) | W/S або ↑/↓ — вибір, Space / Enter / J або клік — ок |
| Debug-оверлей руху | F1 |
| Тест реакцій: зняти серце / вбити гравця | H / N |
| Тест реакцій: поранити / вбити найближчого ворога | U / I |

## Як запустити

1. Відкрити папку проєкту в Unity Hub (6000.3.28f1).
2. Відкрити `Assets/Shade/Scenes/Title.unity` → Play. Будь-який рівень можна запускати напряму.
3. Готовий білд: `Builds/macOS/Shade.app` (збирається `Tools/unity.sh BuildMac`).

Усі сцени й префаби відтворювані з коду:

- `Shade ▸ Build Everything` — шари, префаби, рівні та Build Settings.
- з терміналу: `Tools/unity.sh BuildEverything`, `Tools/unity.sh BuildMac` (білд у `Builds/macOS/Shade.app`).
- тести: `Tools/run_tests.sh` (48 PlayMode-тестів, headless).
- smoke-test білду: `Builds/macOS/Shade.app/Contents/MacOS/Shade -shade-smoketest <папка>`.

## Архітектура руху

```
PlayerController (MonoBehaviour)              BaseEnemy (abstract MonoBehaviour)
 ├─ PlayerMovementConfig (ScriptableObject)    ├─ EnemyConfig (ScriptableObject)
 ├─ PlayerInputSource ← KeyboardInputSource    ├─ BodySensor (ground / walls / ceiling)
 ├─ BodySensor                                 ├─ home platform bounds (скан при старті)
 └─ StateMachine<PlayerController>             └─ StateMachine<BaseEnemy>
     ├─ Grounded (Idle/Run)                         ├─ EnemyPatrolState  (+ Reaction hook)
     ├─ Air (Jump/Fall, double jump)                ├─ EnemyChargeState  windup → charge → recover
     ├─ Dash                                        ├─ EnemyJumpToPlayerState windup → air → land
     └─ WallSlide (→ wall jump)                     ├─ EnemyFlyRouteState
                                                    └─ EnemySwoopState   windup → dive → return
```

- **`State<T>` / `StateMachine<T>`** (`Scripts/Core`) — спільні для гравця й ворогів. Життєвий цикл стану: `Enter → Tick / FixedTick → Exit`. Переходи вирішує сам стан через `ChangeState`.
- **`PlayerController`** містить тільки рух. Він дає станам API: `ApplyHorizontal`, `ApplyJumpGravity`, `Jump(kind)`, `Knockback`, `Teleport`, а також події `Jumped / Landed / Dashed / StateChanged`. Анімації та ефекти підписуються на ці події й ніколи не керують рухом.
- **`PlayerMovementConfig`**: дизайнер задає висоту стрибка й час до вершини, а гравітація та швидкість відриву обчислюються з них. Тому траєкторія стрибка лишається узгодженою за будь-якого тюнінгу.
- **Ввід** — абстрактний `PlayerInputSource`. Натискання зберігаються як мітки часу, тому стан у `FixedUpdate` не пропустить жодного натискання й підтримує jump buffer. У тестах ввід замінено на `ScriptedInput`.
- **Вороги** — це комбінація поведінок. Новий тип ворога — це новий клас-нащадок `BaseEnemy` із перевизначеним `CreateStates()`. Ядро редагувати не треба.
- **Безпека позицій ворогів:** при старті `BaseEnemy` сканує свою платформу (`HomeMinX..HomeMaxX`) і всі наземні рухи затискає в ці межі. Навіть стрибок до гравця приземляється тільки в межах своєї платформи.

### Як додати механіку гравця

```csharp
public class PlayerGlideState : PlayerState
{
    public PlayerGlideState(PlayerController p) : base(p) { }
    public override void FixedTick(float dt) { /* ... */ }
}
// у своєму компоненті: player.ChangeState(new PlayerGlideState(player));
```

### Як додати ворога

```csharp
public class SentryEnemy : BaseEnemy
{
    protected override void CreateStates()
    {
        var charge = new EnemyChargeState(this);
        DefaultState = new EnemyPatrolState(this) { Reaction = () => CanSeeTarget(5f, 1f) ? charge : null };
    }
}
```

## Game feel: цільові значення (перевіряються тестами)

| Параметр | Значення |
|---|---|
| Макс. швидкість бігу | 8.5 од/с, 90% швидкості за ~0.10 с, гальмівний шлях ~0.26 од |
| Повний стрибок | 3.3 од за 0.38 с, падіння ×1.65 гравітації, зависання біля вершини |
| Короткий стрибок (відпустити рано) | ~1.6 од |
| Подвійний стрибок | +2.4 од (разом ~5.3 од) |
| Coyote time / jump buffer | 0.10 с / 0.12 с |
| Dash | 23 од/с × 0.15 с ≈ 3.8 од, без гравітації, 1 раз у повітрі |
| Wall slide / wall jump | 3.2 од/с; відскок (10.5, 15.5), повернення контролю за 0.16 с |

## Здоров'я і бій

- Гравець має **3 серця** (HUD під таймером). Дотик ворога знімає 1 серце (відкидання + невразливість), на 0 — смерть і респавн на чекпоінті з повними серцями. Шипи, пили й ями вбивають одразу.
- **Ривок (Shift / L) — це удар:** катана виходить із піхов і рубає кожного ворога на шляху ривка (також у повітрі). Удар на місці (J) лишається як альтернатива. Будь-який удар вбиває ворога **одним влучанням**. **Ashigaru (щит) і Boar (броня на голові)** захищені спереду: влучання в лоб не шкодить ворогові, а гравець втрачає 1 серце (відкидання, невразливість, клацання броні). Ривок чи удар ззаду вбиває їх. Жаба і ворон гинуть з будь-якого боку. Під час ривка контактної шкоди від убитого ворога немає.
- Здоров'я — окремий компонент `Health` (рішення 17 у `Docs/DECISIONS.md`).

## Рівні

Рівні описані текстом у `Assets/Shade/Levels/*.txt` (генеруються з `Tools/build_levels.py`) і збираються в сцени через `LevelBuilder`.

- **Title → Рівень 1 → Рівень 2 → End.** Ворота-торії ведуть на наступний рівень. Смерть повертає на останній чекпоінт. Фінальний екран показує час і кількість смертей.
- **Level 1 — Control:** біг і стрибок → яма → стіна, яку бере лише подвійний стрибок → широкий проліт → шахта для стрибків від стін → коридор із низькою стелею, де ями долаються тільки ривком → арена з чотирма поведінками ворогів → ворота-торії.

- **Level 2 — Бамбукова гонитва:** усі п'ять категорій перешкод:
  - навігаційні: рухомі й хиткі платформи, вежа;
  - статичні: шипи, ями;
  - рухомі: пили;
  - таймінгові: шипи-пастки;
  - NPC: усі 4 вороги.

  Опис секцій — у `Docs/notes/level-design.md`.

## Документація

- `Docs/DECISIONS.md` — архітектурні рішення по спрінтах: що обрано, альтернативи, чому.
- `Docs/ARCHITECTURE.md` — схема архітектури, налаштування сцени/префабів, стани й переходи.
- `Docs/KNOWN_ISSUES.md` — поточні проблеми й план v2.
- `Docs/AI_NOTES.md` — як використовувався AI і що перевірялось.
- `Docs/CHANGELOG.md` — зміст кожного релізу.
- `Docs/notes/` — детальні нотатки кожної підсистеми: анімації, VFX, звук (`audio.md`), рівні, ігровий цикл.
- `Assets/Shade/Audio/CREDITS.md` — джерела й ліцензії звуків (усі CC0: Kenney, OpenGameArt).

## Команда та відповідальність

Проєкт виконано соло: Вадим Суровицький. Ролі Player/Enemy Movement, Animation та Level Design покрито однією людиною з AI-асистентом (див. `Docs/AI_NOTES.md`).

| Зона | Відповідальний |
|---|---|
| Рух гравця, вороги, анімації, VFX | Вадим Суровицький (+ AI-агенти, перевірка й інтеграція — автор) |
| Камера, рівні, перешкоди | Вадим Суровицький |
| Очищення проєкту, тести, білд | Вадим Суровицький |

Git: робота у feature-гілках з окремими PR для кожного етапу; релізи позначені тегами `v1-movement`, `v2-animation`, `v3-prototype`, `v4-final`.
