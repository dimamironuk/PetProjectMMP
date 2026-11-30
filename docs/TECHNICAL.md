# Circus Rebels — технічна документація

## 1. Середовище та стек

| Компонент | Використання |
|---|---|
| Unity `2022.3.62f1` | Основний рушій |
| C# | Gameplay, UI та сервіси |
| URP `14.0.12` | Рендеринг |
| Unity UI / TextMeshPro `3.0.7` | Інтерфейс і текст |
| Unity Localization `1.5.13` | Локалізація |
| Photon Fusion | Мережеві сесії, мережеві об'єкти та RPC |
| PlayFab Client SDK | Автентифікація, display name і статистика трофеїв |
| Zenject | Dependency Injection та scene/project installers |
| DOTween | Анімації UI та бойового зворотного зв'язку |
| ParrelSync | Локальне тестування двох клієнтів у Unity Editor |

У `Packages/manifest.json` також використовуються Unity Authentication, Cloud Save, Unity Test Framework, UGUI, Timeline та Recorder. Наявність пакета Cloud Save у залежностях не означає, що поточний `PlayerDataService` зберігає через нього інвентар: у перевіреному коді інвентар записується локально в `PlayerPrefs`.

Photon Fusion, PlayFab Client SDK, Zenject і DOTween використовуються безпосередньо в C#-коді. Їхні точні версії та спосіб встановлення залежать від SDK, що входять до репозиторію.

## 2. Архітектура

```text
Unity UI
  ├─ Menu / Deck Builder / Settings / Matchmaking
  ├─ Card UI / Hand UI / Token UI
  └─ Battle UI / Turn Timer / Match Result
          │
          ▼
Gameplay Services
  ├─ DeckBuildingService
  ├─ CardInventoryService
  ├─ CardPlayService
  ├─ AbilityService
  ├─ DeckManager / HandManager
  ├─ TokenPool
  └─ ActiveCharacterController
          │
     ┌────┴─────┐
     ▼          ▼
Data         Networking
  ├─ CardData   ├─ NetworkLauncher
  ├─ AbilityData├─ NetworkPlayerState
  ├─ CardEffect ├─ MatchNetworkController
  ├─ ElementData└─ ArenaNetworkBinder
  └─ Save DTOs
          │
          ▼
Infrastructure
  ├─ PlayerDataService / PlayerPrefs
  ├─ PlayFabAuthService
  ├─ Zenject Installers
  └─ Unity / third-party SDKs
```

Схема відображає логічні зони відповідальності основних класів, а не кожен runtime-виклик.

## 3. Основні модулі коду

### Core / Installers

- `ProjectInstaller` реєструє глобальні сервіси: `IPlayerDataService`, `IAuthService`, `SettingsService`, `CardCatalog`, `CardInventoryService`, `DeckBuildingService` та опційний `AudioMixer`.
- `GameInstaller` реєструє залежності бойової сцени: мережевий контролер, `TokenSettings`, дошки гравців, `DeckManager`, `HandManager`, `TokenPool`, обробники карт і `AbilityService`.

### Cards / Data

- `CardData` — базові дані картки, ID, назва, Sprite, вартість, рідкість, стартове розблокування й опис.
- `CharacterCardData` — стихія, базове HP та одне посилання `AbilityData`. Прихований legacy-список зберігається для сумісності старих assets.
- `AbilityData` — назва, опис, вартість, тип цілі та список `CardEffectData`.
- `ActionCardData` — тип цілі та список спільних ефектів.
- `CardCatalog` — каталог карт і пошук за ID.
- `DeckSaveData` — структури збереження інвентарю, колод і стихійних ресурсів.

### Cards / Logic та Cards / Play

- `DeckBuildingService` керує чотирма колодами, трьома слотами персонажів і п'ятьма слотами карт дій.
- `CardInventoryService` керує станом володіння картками та рівнями.
- `CardPlayService` перевіряє можливість розіграшу, ціль, хід і оплату токенами.
- `AbilityService` перевіряє оплату здібності та застосовує список ефектів.
- `DeckManager` керує колодою добору та скидом.
- `HandManager` створює UI карт у руці й обмежує розмір руки.
- `CharacterSkillController` та `ActiveCharacterController` керують вибором здібності, активного персонажа й цілі.

### Elements / Effects та Units

`CardEffectData` — спільна базова модель ефектів для здібностей і карт дій. Від неї походять ефекти шкоди, періодичної шкоди, лікування, щита, бонусу шкоди, енергії, добору карт і токенів. `CardEffectContext` передає джерело, ціль, рівень і залежності, потрібні для застосування ефекту.

`CharacterUnit` відповідає за HP, щит, отримання шкоди, лікування, періодичні ефекти та пасивні модифікатори. `CharacterUnitView` показує бойовий стан і візуальний зворотний зв'язок.

## 4. Мережева модель

`NetworkLauncher` створює `NetworkRunner`, запускає сесію з `GameMode.AutoHostOrClient` і лімітом у два гравці, а після підключення завантажує арену.

`NetworkPlayerState` синхронізує нікнейм, трофеї, три індекси персонажів та їхні рівні, готовність, підтвердження енергії й активний слот.

`MatchNetworkController` керує станами:

- `Preparation` — підготовка гравців;
- `MatchIntro` — вступний екран матчу;
- `EnergyRoll` — формування та підтвердження токенів;
- `PlayerTurn` — хід активного гравця;
- `RoundEnd` — завершення раунду;
- `GameOver` — завершений матч.

Запити дій передаються через RPC до `State Authority`. Авторитетна сторона перевіряє стан матчу, активного гравця, цілі та оплату, після чого розсилає результат клієнтам.

## 5. Модель даних і ScriptableObject

Основний контент зберігається в ScriptableObject:

| Тип | Призначення |
|---|---|
| `CardCatalog` | Єдиний каталог карт |
| `CharacterCardData` | Персонаж, стихія, HP та здібність |
| `AbilityData` | Єдина здібність персонажа |
| `ActionCardData` | Карта дії та її ефекти |
| `PassiveCardData` | Пасивна карта |
| `ElementData` | Стихія та її ідентичність |
| `TokenSettings` | Набір стихій, кількість і ліміт токенів |
| `CardEffectData` | Повторно використовувані ігрові ефекти |

Параметри сили ефекту можуть масштабуватися з рівнем джерела. У базовому `CardEffectData` початкове зростання за рівень задано як 15%; конкретний asset може перевизначити це значення в Inspector.

## 6. Збереження

| Дані | Місце збереження |
|---|---|
| Інвентар, рівні карт, чотири колоди, вибрана колода, ресурси стихій і золото | JSON у `PlayerPrefs`, ключ `player_inventory_data` |
| Монети | `PlayerPrefs`, ключ `player.coins` |
| Квитки | `PlayerPrefs`, ключ `player.tickets` |
| Налаштування | `game_settings.json` у `Application.persistentDataPath` |
| Ідентифікатор пристрою для входу PlayFab | `PlayerPrefs` |
| Трофеї | PlayFab Player Statistics, статистика `Trophies` |
| Стан щоденного обертання колеса | `PlayerPrefs`, ключі `fortune_wheel.last_spin_utc_ticks` і `fortune_wheel.pending_reward_index` |

Локальний `PlayerPrefs` не забезпечує синхронізацію інвентарю між різними пристроями. У поточному коді PlayFab використовується для входу та статистики трофеїв; повне серверне збереження карт, колод і валют не підтверджено.

## 7. Технічні компроміси

| Рішення | Перевага | Компроміс |
|---|---|---|
| ScriptableObject для карт і ефектів | Баланс змінюється в Inspector без зміни коду | Потрібно зберігати коректні посилання й ID assets |
| Zenject | Залежності реєструються централізовано | Помилки bindings проявляються під час ініціалізації сцени |
| Photon Fusion | Стан матчу й дії двох гравців синхронізуються мережею | Потрібні тести з двома клієнтами та перевірка State Authority |
| PlayerPrefs | Просте локальне збереження прототипу | Немає серверної синхронізації та захисту від локальної підміни |
| Спільний `CardEffectData` | Одна модель ефектів для здібностей і карт | Потрібно перевіряти цілі та контекст кожного ефекту |

## 8. Відомі технічні обмеження

- Автоматичні test-класи не виявлені в наданій папці `Assets/Script`.
- Успішна компіляція чистого клону та повний Photon-матч не підтверджені результатом тестового запуску.
- Точні версії Photon Fusion, PlayFab Client SDK, Zenject і DOTween потрібно звіряти з SDK, що фактично включені в репозиторій.
- Для чистого клону необхідно перевірити всі зовнішні SDK, посилання ScriptableObject і налаштування сцен.


## 9. Публічне розміщення

Сторінка проєкту: [Circus Rebels на itch.io](https://lunatic-dm.itch.io/circus-rebels). У метаданих сторінки зазначена HTML5-платформа. На момент останньої перевірки сторінка повідомляла, що файл гри ще не завантажено; вебзбірка та окремий downloadable build мають бути додані в налаштуваннях itch.io.
