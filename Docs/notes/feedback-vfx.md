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

## Візуальний полиш після плейтесту

- **Шрифт і UI:** `UiFactory` бере шрифт і спрайти з `Resources/UiTheme.asset` (генерує `UiThemeBuilder` у `Build Everything`). Шрифт Press Start 2P (OFL) із `Assets/Shade/Fonts`; `ArtImporter` ставить Hinted Raster, а `UiFactory.Font` вимикає білінійну фільтрацію атласу, тому текст різкий. Розміри тексту кратні 8 (16, 24, 32, 40...). Підписи на табличках (`TextMesh`) — той самий шрифт, 24 px при характерному розмірі 0.0865 (1 піксель шрифту = 1 піксель екрана на 1080p), плюс темна тінь (`SignHint.shadow`).
- **Орнаменти:** `Art/UI/*` (панель 9-slice, кепс клавіші 9-slice, мазок, ханко 影, стрілка, ліхтарик, маркер). Спрайти UI імпортуються з 33.33 PPU: 1 піксель = 3 одиниці канвасу. Ханко рисується з Noto Serif JP (OFL) один раз у `generate_art.py` (шлях до шрифту — змінна `SHADE_KANJI_FONT`), готовий PNG у репозиторії.
- **Хелпери `UiFactory`:** `CreatePanel`, `CreateBrush`, `CreateHanko`, `CreateKeyCap`, `CreateKeyRow` (мітки "<", ">", "^", "v" малюються стрілками, "/" — розділювач). Старі сигнатури не змінено.
- **`MenuList`** (`Scripts/UI/MenuList.cs`): вибірний список для паузи, фіналу, а згодом екрана смерті.

  ```csharp
  var list = MenuList.Create(parent, "Menu", new Vector2(0.5f, 0.5f), new Vector2(0f, -100f)); // центр першого рядка
  list.SetItems(("Спробувати знову", Retry), ("Головне меню", ToMenu));
  list.Open();   // показує список, вибір на першому пункті; Close() ховає
  ```

  Ввід (W/S, стрілки, Enter/Space, миша: наведення вибирає, клік підтверджує) читається в `Update` без масштабованого часу, тож працює при `Time.timeScale = 0`. Callback не викликається в кадр відкриття, щоб клавіша, що відкрила меню, не підтвердила пункт.
- **Гравець:** кадри в `generate_art.py` (`ninja_extras`): каса (нахиляється разом із головою), роба й пояс-обі, катана в саї на поясі, у кадрах атаки клинок у руці й подвійна дуга. Подія `Katana Slash` без змін на кадрі 2 клипу `attack`.
- **Читабельність:** `rim()` додає 1 px контур (холодний для гравця, червоний для ворогів) і світіння навколо очей; фон світліший за силуети й менш насичений; дочірній `Backdrop` (м'яке гало, sorting 3) у префабі гравця. Ашіґару: щит тате із залізною окантовкою і червоним мон; кабан: залізна накладка на лоб і морду, щічна пластина, червоний гребінь.
- **Чекпоінт-стрілка:** `CheckpointArrow` (створюється в `LevelFlow`). Показується для найближчого непройденого чекпоінта позаду гравця (`x` менший за гравця й більший за `RespawnSystem.RespawnPoint.x`), якщо він поза екраном і ближче за 25 одиниць; прозорість спадає від 14 до 25 одиниць і до нуля після активації. Зона активації префаба чекпоінта: 2.4 x 11.
- **Перевірка:** `Builds/macOS/Shade.app/Contents/MacOS/Shade -shade-smoketest <dir>` тепер дає ще `*_card.png` (картка рівня) і `1_Level1_pause.png` (меню паузи).
