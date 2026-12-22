# Circus Rebels · Технічна документація

## Середовище та сцени

Ми використовуємо Unity 2022.3.62f1, C#, Universal Render Pipeline, Unity UI та TextMeshPro. Вебверсія працює через Unity WebGL на [itch.io](https://lunatic-dm.itch.io/circus-rebels). Для локальної роботи відкрийте корінь проєкту в Unity Hub, дочекайтеся відновлення пакетів і почніть зі сцени `Assets/Scenes/Loby.unity`.

Порядок сцен у [налаштуваннях збірки](../ProjectSettings/EditorBuildSettings.asset) важливий для переходів за індексом. У сцені 0 (`Loby`) працюють вхід, меню, конструктор колод і пошук. Сцена 1 (`Arena`) містить поле бою та інтерфейс результатів.

## Архітектура

Залежності між компонентами налаштовуємо через Zenject. [ProjectInstaller](../Assets/Script/Core/Installers/ProjectInstaller.cs) реєструє сервіси авторизації, даних гравця й налаштувань, каталог карт, інвентар і конструктор колод. [GameInstaller](../Assets/Script/Core/Installers/GameInstaller.cs) пов’язує об’єкти арени з контролером матчу, колодою, рукою та параметрами токенів.

## Вхід і дані гравця

[PlayFabAuthService](../Assets/Script/Network/Auth/PlayFabAuthService.cs) реєструє користувача через RegisterPlayFabUser, задає ігрове ім’я й підтримує вхід через LoginWithEmailAddress. Для повторного входу сервіс підтримує LoginWithCustomID зі збереженим ідентифікатором.

| Дані | Як зберігаємо |
|---|---|
| Ім’я й трофеї | PlayFab повертає профіль і статистику. Для оновлення трофеїв використовуємо UpdatePlayerStatistics. |
| Інвентар, вибрана колода та її склад | [PlayerDataService](../Assets/Script/Core/Interfaces/IPlayerDataService.cs) серіалізує дані через JsonUtility і записує їх у PlayerPrefs. |
| Монети, квитки, ідентифікатор пристрою та час обертання колеса | Локальні ключі PlayerPrefs |
| Налаштування | [SettingsService](../Assets/Script/Settings/SettingsService.cs) записує game_settings.json у Application.persistentDataPath. |

У WebGL локальні дані залежать від сховища браузера. Очищення даних сайту може видалити колоди та інвентар. Обліковий запис PlayFab не забезпечує перенесення всього прогресу між пристроями.

## Від колоди до мережевого матчу

1. [DeckBuildingService](../Assets/Script/Cards/Logic/DeckBuildingService.cs) керує чотирма колодами, обмежує кількість персонажів до трьох і карт підтримки до п’яти. Повторно додати того самого персонажа не можна.
2. [NetworkLauncher](../Assets/Script/Network/NetworkLauncher.cs) перевіряє кількість персонажів в активній колоді. За наявності трьох запускає NetworkRunner із лімітом у два учасники.
3. Photon Fusion у режимі `AutoHostOrClient` приєднує клієнта до доступної сесії або створює сесію, де цей учасник стає хостом. Вручну обирати хоста не потрібно.
4. Коли обидва гравці підключилися, хост викликає LoadScene для арени. [NetworkPlayerState](../Assets/Script/Network/NetworkPlayerState.cs) представляє окремого учасника, а [MatchNetworkController](../Assets/Script/Network/MatchNetworkController.cs) керує спільним станом матчу.

## Синхронізація бою

Мережеві властивості Fusion містять фазу матчу, активного гравця, номер раунду, таймери та переможця. Клієнти передають запити на завершення ходу, застосування здібності й розіграш карти через RPC. Для карти запит містить ідентифікатор, рівень, сторону та позицію цілі. Контролер поширює виконані дії й окремо синхронізує здоров’я та щити за позиціями на полі.

Параметри карт і здібностей задаємо через ScriptableObject. Каталог CardCatalog пов’язує ідентифікатори з даними карт. [CardPlayService](../Assets/Script/Cards/Logic/CardPlayService.cs) обробляє розіграш карт, [AbilityService](../Assets/Script/Cards/Logic/AbilityService.cs) — здібності. [TokenSettings](../Assets/ScriptableObjects/Elements/TokenSettings.asset) визначає надходження токенів, ліміт і перенесення залишку.

Коли команда втрачає останнього живого персонажа, контролер визначає переможця. [MatchResultController](../Assets/Script/Fight/MatchResultController.cs) показує локальний результат і застосовує [нагороди](ECONOMY.md). Сесія залежить від з’єднання з хостом.

## Мови та ресурси

SettingsService змінює SelectedLocale в Unity Localization. У [групі Addressables](../Assets/AddressableAssetsData/AssetGroups/Localization-Locales.asset) налаштовано українську, англійську, польську, німецьку, іспанську, бразильську португальську та спрощену китайську локалі. Наявність локалі не гарантує перекладу кожного напису.

[Тестування](TESTING.md) · [Передача проєкту](HANDOVER.md)
