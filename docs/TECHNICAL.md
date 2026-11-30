# Технічна документація — French Circus

## 1. Технологічний стек

### Підтверджено конфігурацією репозиторію

Версія редактора: **Unity 2022.3.62f1** (`ProjectSettings/ProjectVersion.txt`).

Основні залежності з `Packages/manifest.json`:

| Пакет | Версія | Призначення |
|---|---:|---|
| `com.unity.render-pipelines.universal` | 14.0.12 | Universal Render Pipeline |
| `com.unity.textmeshpro` | 3.0.7 | Текст UI |
| `com.unity.localization` | 1.5.13 | Локалізація |
| `com.unity.services.authentication` | 3.6.1 | Unity Authentication package |
| `com.unity.services.cloudsave` | 3.4.2 | Unity Cloud Save package |
| `com.unity.test-framework` | 1.1.33 | Unity Test Framework |
| `com.unity.ugui` | 1.0.0 | Unity UI |
| `com.unity.timeline` | 1.7.7 | Timeline |
| `com.unity.recorder` | 4.0.3 | Запис відео/зображень у редакторі |
| `com.veriorpies.parrelsync` | Git URL | Копії редактора для локального multiplayer-тестування |

### Залежності, на які посилається код

У C#-коді використовуються API таких сторонніх бібліотек:

- **Photon Fusion** — `Fusion`, `NetworkBehaviour`, `NetworkRunner`, `Networked`, RPC;
- **PlayFab Client SDK** — реєстрація, вхід і статистика гравця;
- **Zenject** — `MonoInstaller`, `Container`, `[Inject]`;
- **DOTween** — `DG.Tweening` для UI та бойових анімацій.

Ці бібліотеки не мають окремих записів у перевіреному `Packages/manifest.json`. Перед запуском із чистого клону перевірте, що SDK фізично включені в репозиторій або доступні через окрему інструкцію імпорту. Не додавайте приватні ключі, PlayFab Title Secret або інші секрети до Git.

## 2. Архітектура верхнього рівня

```text
Presentation / UI
  ├── Menu (deck builder, settings, matchmaking, wheel)
  ├── Cards/UI
  ├── Tokens/UI
  └── Fight UI (turn timer, result, intro)
          │
          ▼
Application / Gameplay Services
  ├── DeckBuildingService
  ├── CardInventoryService
  ├── CardPlayService
  ├── AbilityService
  ├── DeckManager / HandManager
  ├── TokenPool
  └── ActiveCharacterController
          │
          ├───────────────┐
          ▼               ▼
Domain / Data       Networking
  ├── CardData       ├── NetworkLauncher
  ├── AbilityData    ├── MatchNetworkController
  ├── EffectData     ├── NetworkPlayerState
  ├── ElementData    └── ArenaNetworkBinder
  └── Save DTOs
          │
          ▼
Infrastructure
  ├── PlayerDataService / PlayerPrefs
  ├── PlayFabAuthService
  ├── Zenject Installers
  └── Unity packages / third-party SDKs
```

Схема показує логічні шари за наданими скриптами. Це не UML-діаграма всіх runtime-залежностей.

## 3. Основні модулі

### Core / Installers

- `ProjectInstaller` реєструє глобальні сервіси: `IPlayerDataService`, `IAuthService`, `SettingsService`, `CardCatalog`, `CardInventoryService`, `DeckBuildingService`, а також опційний `AudioMixer`.
- `GameInstaller` реєструє об'єкти конкретної бойової сцени: мережевий контролер, token settings, deck/hand manager, board-и, `TokenPool`, `AbilityService` та обробники карт.

### Cards / Data

- `CardData` — базові дані картки, ID, назва, іконка, вартість, рідкість, ознака стартового розблокування й опис.
- `CharacterCardData` — стихія, базове HP та одне основне поле `Ability`. У коді залишено прихований legacy-список для сумісності зі старими активами.
- `AbilityData` — назва, опис, вартість, тип цілі та список `CardEffectData`.
- `ActionCardData` — тип цілі та список ефектів дії.
- `CardCatalog` — централізований каталог та пошук карток за ID.
- `DeckSaveData` — структури збереження стану карт, колод і ресурсів.

### Cards / Logic та Cards / Play

- `DeckBuildingService` керує чотирма слотами колод, трьома персонажами й п'ятьма картами підтримки.
- `CardInventoryService` зіставляє картки каталогу зі станом володіння та рівнями.
- `DeckManager` керує стопкою добору й скиданням.
- `HandManager` створює UI-картки руки та обмежує розмір руки.
- `CardPlayService` перевіряє можливість розіграшу, тип цілі, ресурси та активний хід.
- `AbilityService` перевіряє ціну здібності й запускає ефекти.
- `CharacterSkillController` керує вибором здібності та цілі.

### Elements / Effects

Уніфікована базова модель `CardEffectData` дає змогу використовувати ефекти у здібностях персонажів і картах дій.

Основні ефекти, які є в переглянутому коді:

- `DamageEffect`;
- `DamageOverTimeEffect`;
- `HealEffect`;
- `ShieldEffect`;
- `DamageBonusEffect`;
- `EnergyGainEffect`;
- `DrawCardsEffect`;
- `TokenGainEffect`;
- `ApplySourceElementEffect`.

Кожен ефект отримує `CardEffectContext`, у якому передаються джерело, ціль, рівень здібності, бойова колода/рука та інші потрібні залежності.

### Fight / Units

- `PlayerBoard` містить слоти команди та перераховує живих персонажів.
- `CharacterSlot` створює/видаляє `CharacterUnit` у слоті.
- `CharacterUnit` відповідає за HP, щит, отримання шкоди, лікування, періодичні ефекти та пасивки.
- `CharacterUnitView` оновлює вигляд персонажа та UI-відгук на шкоду, лікування й щит.

## 4. Мережевий сценарій

Код використовує Photon Fusion API. `NetworkLauncher` створює `NetworkRunner`, запускає сесію з `GameMode.AutoHostOrClient` і лімітом `PlayerCount = 2`, а після підключення двох гравців завантажує сцену арени.

`NetworkPlayerState` синхронізує через мережу:

- нікнейм;
- кількість трофеїв;
- три індекси персонажів та їхні рівні;
- готовність гравця;
- підтвердження набору енергії;
- активний слот персонажа.

`MatchNetworkController` містить мережеві стани `Preparation`, `MatchIntro`, `EnergyRoll`, `PlayerTurn`, `RoundEnd`, `GameOver`. Авторитетний стан матчу обробляє State Authority; запити гравців передаються RPC.

Перемога визначається, коли на одній зі сторін не залишається живих персонажів.

## 5. Збереження даних

У переглянутій реалізації `PlayerDataService` використовує `PlayerPrefs`:

| Дані | Місце збереження в коді |
|---|---|
| Інвентар, рівні карт, колоди, вибрана колода, стихійні ресурси | JSON у `PlayerPrefs` під ключем `player_inventory_data` |
| Монети | `PlayerPrefs` ключ `player.coins` |
| Квитки | `PlayerPrefs` ключ `player.tickets` |
| Налаштування | JSON-файл `game_settings.json` у `Application.persistentDataPath` |
| Device ID для відновлення сесії PlayFab | `PlayerPrefs` |
| Трофеї | PlayFab Player Statistics (`Trophies`) після успішної авторизації |

**Обмеження:** локальні `PlayerPrefs` не синхронізують прогрес між різними пристроями/акаунтами. Наявність Unity Cloud Save у manifest не означає, що поточний `PlayerDataService` уже використовує Cloud Save.

## 6. Дані ScriptableObject

Контент і налаштування відокремлені від runtime-логіки через ScriptableObject:

- `CardCatalog` — картки;
- `CharacterCardData` — персонажі;
- `AbilityData` — здібності;
- `ActionCardData` та `PassiveCardData` — інші типи карт;
- `ElementData` — стихії;
- `TokenSettings` — параметри генерації токенів;
- `CardEffectData`-похідні — ефекти.

У переданому `TokenSettings.asset`: 4 токени на раунд, максимум 7, перенос невитрачених токенів увімкнений.

## 7. Ключові технічні рішення та компроміси

| Рішення | Перевага | Компроміс / ризик |
|---|---|---|
| ScriptableObject для карт і ефектів | Баланс та контент можна міняти в Inspector без зміни коду | Потрібно стежити за посиланнями, ID і міграцією assets |
| Zenject для реєстрації сервісів | Явні залежності між системами | Неправильні bindings дають помилки під час запуску сцени |
| Photon Fusion для мережевого матчу | Networked state та RPC для двох гравців | Потрібні тести з двома клієнтами та перевірка State Authority |
| PlayerPrefs для локального прогресу | Просте локальне збереження прототипу | Немає надійної серверної синхронізації та захисту від підміни |
| Окремий `CardEffectData` для здібностей і карт | Спільна реалізація ефектів | Потрібно тестувати контекст цілей і джерела для кожного ефекту |

## 8. Як тестували

Фактичний статус тестів ведеться в [TESTING.md](TESTING.md). Unity Test Framework присутній у залежностях, однак окремі файли автоматичних тестів у переглянутому архіві `Assets/Script` не виявлені. До здачі необхідно зафіксувати фактичні результати чистого запуску та двоклієнтного матчу.

## 9. Зовнішні SDK та передумови чистого клону

Код посилається на Photon Fusion, PlayFab, Zenject та DOTween, але в перевіреному `Packages/manifest.json` для них немає окремих UPM-записів. Перед передачею іншій команді:

1. Переконайтеся, що SDK присутні в репозиторії або доступні за задокументованим способом інсталяції.
2. Запишіть точні версії SDK та джерела інсталяції: **[заповнити]**.
3. Перевірте, що чистий клон компілюється без ручного копіювання файлів із локальної машини.
4. Приховайте секрети й тестові облікові дані; надайте окремі інструкції для налаштування тестового середовища.
