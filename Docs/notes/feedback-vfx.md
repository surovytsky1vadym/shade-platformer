# Feedback & Environment animation (тиждень 2)

Усе це лише презентація: компоненти слухають події `PlayerController` / `BaseEnemy` / `Checkpoint` і ніколи не змінюють рух.
Код: `Assets/Shade/Scripts/Presentation`, збірка префабів і сцен: `Assets/Shade/Editor/Presentation`
(`PresentationHooks` реєструється в `PrefabFactory.PrefabHooks` і `LevelBuilder.SceneHooks`, тож `Build Everything` відтворює все з коду).

## Ефекти і що їх запускає

| Ефект | Тригер | Компонент |
|---|---|---|
| Пил при бігу | на землі, \|vx\| > 4, кожні 0.09 с | `PlayerDust` |
| Занос (burst) | на землі, швидкий розворот проти руху | `PlayerDust` |
| Пух при стрибку / кільце при double jump / пух біля стіни при wall jump | `Jumped(JumpKind)` | `PlayerDust` |
| Пил при приземленні (розмір від швидкості), легкий shake при > 14 | `Landed(speed)` | `PlayerDust` |
| Цівка пилу на стіні | стан `WallSlide` | `PlayerDust` |
| Післяобрази (червоно-індиго) + смуга швидкості | стан `Dash`, `Dashed` | `PlayerDashFx` |
| Squash & stretch | `Jumped`, `Landed`, стан `Dash` | `PlayerSquash` |
| Спалах спрайта, shake, частинки (темні + колір шарфа) | стани `Hurt` / `Death` (гравець і вороги) | `HurtDeathFx` + `SpriteFlash` |
| Тряска камери | `CameraShake.Shake(amp, dur)` | `CameraShake` |
| Гойдання + пульс світла | завжди | `LanternSway` + `GlowPulse` (PaperLantern) |
| Ліхтар чекпоінта: темний → мерехтіння lantern_1..3 + світло + іскри | `Checkpoint.Activated` | `CheckpointLantern` |
| Світіння torii + вогняні іскри вгору | завжди | `GlowPulse` + ParticleSystem `Fx_Embers` |
| Світлячки, пелюстки, туман | на кожному рівні, прив'язані до камери (`Ambient`) | ParticleSystem + `FogBand` |

Якщо стани `Hurt`/`Death` ніколи не спрацюють, `HurtDeathFx` просто нічого не робить.

## Структура Player-префабу

```
Player
 ├─ Squash          <- сюди застосовується squash & stretch (pivot біля ніг)
 │   └─ Visual      <- PlayerVisual міняє знак scale.x (фейсинг); сюди ж інший агент додає Animator
 │        └─ Flash  <- накладка для спалаху (копіює sprite Visual)
 ├─ Fx_Dust, Fx_Streak, Fx_Burst  (ParticleSystem, world space)
```

Увага: `Visual` тепер НЕ прямий дитина кореня (`transform.Find("Visual")` у префаб-хуках нічого не знайде, використовуйте
`PlayerVisual.visual` або `Find("Squash/Visual")`). Публічні поля `PlayerVisual` не змінені.

## Сортування

фон <= -70, туман -60, світлячки/пелюстки -20, світіння props -4..-1, тайли 0..2, вороги 5, гравець 10,
післяобрази 9, спалах/смуга 11, пил 12, burst 14. Ember-и біля воріт 12.

## Як налаштувати / додати ефект

- Параметри (пороги, кольори, інтервали, амплітуди) — публічні поля компонентів у Inspector (префаб Player, Checkpoint тощо).
  Але префаби перегенеровуються `Build Everything`, тому стале значення міняйте в `PlayerFxBuilder` / `EnvironmentFxBuilder`.
- Новий ефект частинок: `FxUtil.CreateSystem(name, parent, FxMaterials.Alpha("FX/soft_dot"), order)` у білдері,
  у коді гри викликати `FxUtil.Emit / Puff / Ring` на цій системі (без алокацій, одна система на тип ефекту).
- Новий ефект для префаба: додати гілку в `PresentationHooks.OnPrefab`.
- Матеріали створюються автоматично в `Assets/Shade/Art/FX/Materials` (`Sprites/Default`, для світіння `Legacy Shaders/Particles/Additive`);
  оскільки на них посилаються рендерери, шейдери потрапляють у білд macOS. Нових спрайтів не знадобилось (`Art/FX2` не створювався).

## Як перевірено

- `Tools/unity.sh BuildEverything` без помилок і попереджень від коду Shade.
- `Tools/run_tests.sh`: 11/11 існуючих тестів проходять.
- Тимчасовий PlayMode-тест (не закомічений): інстанціював Player.prefab, скриптований ввід — біг дав частинки пилу (до 12),
  стрибок дав stretch (scale.y до 1.28), приземлення squash (до 0.72), dash створив післяобрази, штучні `Hurt`/`Death`
  дали burst (30 частинок) без помилок.
- Тимчасовий editor-скрипт зробив скріншоти Level1 з промодельованими частинками: світлячки, пелюстки, лантерна чекпоінта (світло),
  torii (світло), PaperLantern, пил/burst біля гравця. Рівень лишається читабельним: усе фонове позаду тайлів, низька щільність.

## Проблеми й рішення

- Силует майже чорний, тому tint спрайта не помітний: спалах зроблено накладкою-копією спрайта.
- `CameraFollow` згладжує від `transform.position`: тряска знімається в `Update` і додається в `LateUpdate` з `DefaultExecutionOrder(1000)`,
  тому слідкування її не бачить.
- Конфлікт `localScale` Visual (фейсинг, Animator) і squash вирішено проміжним `Squash` батьком.
- Імена станів беруться з події `StateChanged` (без `StateName` у `Update`, бо це алокація рядка).
- Не зроблено (опціонально): гойдання трави.
