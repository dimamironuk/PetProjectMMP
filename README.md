<p align="center">
  <img src="https://img.shields.io/badge/Unity-2022.3.62f1-222222?logo=unity" alt="Unity 2022.3.62f1">
  <img src="https://img.shields.io/badge/C%23-Gameplay-239120?logo=csharp" alt="C sharp">
  <img src="https://img.shields.io/badge/URP-14.0.12-5C6BC0" alt="Universal Render Pipeline">
  <img src="https://img.shields.io/badge/Android-Target-3DDC84?logo=android&logoColor=white" alt="Android target">
  <img src="https://img.shields.io/badge/itch.io-HTML5%20page-FA5C5C?logo=itchdotio&logoColor=white" alt="itch.io HTML5 page">
  <img src="https://img.shields.io/badge/Project-Prototype-D97706" alt="Prototype">
</p>

<h1 align="center">CIRCUS REBELS</h1>

<p align="center">
  <strong>Тактична мережева карткова дуель 1 на 1 у стилі темного французького цирку</strong><br>
  Збери команду з трьох артистів. Керуй стихійними токенами. Переграй суперника.
</p>

<p align="center">
  <a href="https://lunatic-dm.itch.io/circus-rebels"><strong>Сторінка гри на itch.io</strong></a>
  ·
  <a href="https://lunatic-dm.itch.io/circus-rebels"><strong>Вебверсія (HTML5)</strong></a>
  ·
  <a href="https://github.com/dimamironuk/PetProjectMMP">GitHub-репозиторій</a>
  ·
  <a href="docs/PRODUCT.md">Опис гри</a>
</p>


<p align="center">
  <img src="docs/media/MainPanel.png" alt="Головне меню Circus Rebels" width="250">
</p>

## Gameplay Demo

<p align="center">
  <a href="ВСТАВ_ПОСИЛАННЯ_НА_ВІДЕО">
    <strong>▶ Watch Circus Rebels Gameplay</strong>
  </a>
</p>

---


---

## Про гру

**Circus Rebels** — тактична PvP-карткова гра для двох гравців у стилі театрального, темного французького цирку. Перед матчем кожен гравець збирає команду з **трьох персонажів** і налаштовує набір із **0–5 карт дій**. Карти дій не є обов'язковою умовою запуску матчу: важливо, щоб усі три слоти персонажів були заповнені.

Під час бою гравці використовують унікальні здібності персонажів і карти дій, оплачуючи їх токенами п'яти стихій: Circus, Joker, Magicians, Marionettes і Theater. Перемагає той, хто зуміє зберегти свою команду та усунути всіх персонажів суперника.

> **Статус проєкту:** гра перебуває на стадії прототипу/розробки. Скріншоти нижче показують поточний інтерфейс проєкту. Вони не є доказом проходження всіх сценаріїв у релізній збірці.

## Де спробувати гру

| Варіант | Посилання | Примітка |
|---|---|---|
| **Сторінка гри та завантаження** | [Circus Rebels на itch.io](https://lunatic-dm.itch.io/circus-rebels) | Коли завантажуваний білд опубліковано, файл буде доступний на сторінці itch.io. |
| **Вебверсія** | [Відкрити Circus Rebels на itch.io](https://lunatic-dm.itch.io/circus-rebels) | Сторінка позначає платформу HTML5. На момент останньої перевірки itch.io також показував повідомлення, що файл гри ще не завантажено; браузерний білд потрібно опублікувати в налаштуваннях проєкту. |
| **Вихідний код** | [GitHub: PetProjectMMP](https://github.com/dimamironuk/PetProjectMMP) | Unity-проєкт і вихідні матеріали. |

**Важливо щодо itch.io:** посилання на сторінку вже активне, але на момент оновлення документації сторінка повідомляла, що розробник ще не завантажив файл гри. Тому не вважайте завантаження або запуск у браузері доступними, доки відповідні білди не з'являться на сторінці.

## Ключові особливості

- **Тактичні дуелі 1 на 1.** Матч розрахований на двох гравців.
- **П'ять персонажів.** Оберіть трьох із Pierrette, Margaux, Fantine, Colette та Gaspard.
- **П'ять стихій.** Випадкові токени формують обмеження та можливості кожного раунду.
- **Карти дій.** У колоді можна мати до п'яти карт; гра дозволяє почати матч і без них.
- **Колекція та прогрес.** Рівні персонажів, монети, квитки та запаси стихійних ресурсів.
- **Чотири набори колод.** Збереження різних конфігурацій персонажів і карт.

## Як проходить матч

1. **Збери команду.** Заповни всі три слоти персонажів. Без трьох персонажів запуск пошуку матчу має бути заблокований.
2. **Налаштуй карти.** Додай від нуля до п'яти карт дій. Це необов'язкова частина підготовки.
3. **Знайди суперника.** Система підключає другого гравця через Photon Fusion.
4. **Отримай токени.** На початку раунду формується набір стихійних ресурсів; невитрачені токени можуть переноситися відповідно до налаштувань.
5. **Плануй дії.** Використовуй здібності персонажів і розігруй карти, якщо маєш необхідні токени та правильну ціль.
6. **Заверши матч.** Перемагає команда, у якої залишилися живі персонажі.

## Персонажі

| Персонаж | Стихія | Роль | Ігрове призначення |
|---|---|---|---|
| **Pierrette** | Theater | Tank / Control | Виживання команди та захисні ефекти |
| **Margaux** | Magicians | Sub-DD / Battery | Додаткова шкода й підтримка ресурсів |
| **Fantine** | Marionettes | Healer / Puppeteer | Лікування та посилення союзника |
| **Colette** | Circus | Healer / Support | Командна підтримка, лікування та щит |
| **Gaspard** | Joker | Main DD | Основне джерело шкоди |

Кожен персонаж має власну картку та одну основну здібність. Склад і параметри персонажів налаштовуються через ScriptableObject.

## Стихії та ресурси

У грі є п'ять типів бойових токенів:

| Стихія | Ідентифікатор |
|---|---|
| Circus | `Circus` |
| Joker | `Joker` |
| Magicians | `Magicians` |
| Marionettes | `Marionettes` |
| Theater | `Theater` |

Токени використовуються для оплати здібностей персонажів і карт дій. Окремо в колекції є монети, квитки та накопичувані ресурси стихій — вони належать до позабойової економіки й не є тим самим, що бойові токени.

## Скріншоти гри

### Вхід і головне меню

<table>
  <tr>
    <td align="center"><img src="docs/media/SignIn.png" alt="Екран входу" width="210"><br><sub>Вхід</sub></td>
    <td align="center"><img src="docs/media/SignUp.png" alt="Реєстрація" width="210"><br><sub>Реєстрація</sub></td>
    <td align="center"><img src="docs/media/MainPanel.png" alt="Головне меню" width="210"><br><sub>Головне меню</sub></td>
  </tr>
</table>

### Пошук матчу та бій

<table>
  <tr>
    <td align="center"><img src="docs/media/SearchGame.png" alt="Пошук суперника" width="210"><br><sub>Пошук суперника</sub></td>
    <td align="center"><img src="docs/media/TokenRoll.png" alt="Кидок токенів" width="210"><br><sub>Фаза токенів</sub></td>
    <td align="center"><img src="docs/media/Fight.png" alt="Бойове поле" width="210"><br><sub>Бойове поле</sub></td>
  </tr>
</table>

### Колекція та підготовка колоди

<table>
  <tr>
    <td align="center"><img src="docs/media/DeckPanel.png" alt="Конструктор колоди" width="210"><br><sub>Deck Builder</sub></td>
    <td align="center"><img src="docs/media/InfoCard.png" alt="Детальна інформація про персонажа" width="210"><br><sub>Картка персонажа та покращення</sub></td>
    <td align="center"><img src="docs/media/ResourcesPanel.png" alt="Панель ресурсів" width="210"><br><sub>Ресурси</sub></td>
  </tr>
</table>

### Результат матчу

<table>
  <tr>
    <td align="center"><img src="docs/media/Victory.png" alt="Екран перемоги" width="210"><br><sub>Перемога</sub></td>
    <td align="center"><img src="docs/media/Lose.png" alt="Екран поразки" width="210"><br><sub>Поразка</sub></td>
  </tr>
</table>

## Технології

| Технологія | Призначення |
|---|---|
| Unity `2022.3.62f1` | Ігровий рушій |
| C# | Ігрова логіка та інтерфейс |
| Universal Render Pipeline `14.0.12` | Рендеринг |
| Unity UI / TextMeshPro | Інтерфейс і текст |
| Unity Localization `1.5.13` | Локалізація |
| Photon Fusion | Мережеві сесії, мережевий стан і RPC |
| PlayFab Client SDK | Авторизація та статистика трофеїв |
| Zenject | Впровадження залежностей |
| DOTween | Анімації інтерфейсу й бойових подій |
| ParrelSync | Локальне тестування двох клієнтів у Unity Editor |

## Запуск Unity-проєкту

### Вимоги

- Unity Hub;
- Unity Editor `2022.3.62f1`;
- Android Build Support, якщо збираєте Android-версію;
- Git;
- SDK/пакети, які використовує проєкт: Photon Fusion, PlayFab, Zenject і DOTween.

### Відкрити проєкт

```bash
git clone https://github.com/dimamironuk/PetProjectMMP.git
```

1. Додайте клон у Unity Hub через **Add project from disk**.
2. Відкрийте його у Unity `2022.3.62f1`.
3. Дочекайтеся імпорту `Packages` та `Assets`.
4. Переконайтеся, що зовнішні SDK доступні та немає помилок компіляції.
5. Відкрийте стартову сцену зі списку **File → Build Settings → Scenes In Build**.
6. Для мережевого тесту запустіть два клієнти, наприклад основний Editor і копію ParrelSync.

## Документація проєкту

| Документ | Зміст |
|---|---|
| [Опис продукту](docs/PRODUCT.md) | Ігровий цикл, персонажі, колоди, ефекти й ресурси |
| [Технічна документація](docs/TECHNICAL.md) | Архітектура, мережа, ScriptableObject і збереження |
| [Економіка](docs/ECONOMY.md) | Бойові токени, монети, квитки та модель монетизації |
| [План тестування](docs/TESTING.md) | Функціональні перевірки й відомі обмеження |
| [Передача проєкту](docs/HANDOVER.md) | Посилання, запуск і стан готовності |
| [Сценарій відеоогляду](docs/OVERVIEW_SCRIPT.md) | План презентації гри |

## Поточні обмеження та чесний статус

- itch.io-сторінка доступна, у її метаданих зазначено HTML5, але під час останньої перевірки сторінка повідомляла, що файл гри ще не завантажений. Публікацію браузерного та завантажуваного білда потрібно завершити на itch.io.
- Компіляцію чистого клону Unity, Android-збірку та повний мережевий матч потрібно перевірити перед релізом.
- Інвентар і колоди зберігаються локально через `PlayerPrefs`; повна серверна синхронізація всього прогресу не підтверджена.
- Повний перелік перевірок наведено в [TESTING.md](docs/TESTING.md).

## Посилання

- **Гра:** [Circus Rebels на itch.io](https://lunatic-dm.itch.io/circus-rebels)
- **Вебверсія (HTML5):** [Відкрити на itch.io](https://lunatic-dm.itch.io/circus-rebels)
- **Вихідний код:** [GitHub — PetProjectMMP](https://github.com/dimamironuk/PetProjectMMP)
- **Релізи GitHub:** [GitHub Releases](https://github.com/dimamironuk/PetProjectMMP/releases)

---

<p align="center"><strong>Circus Rebels</strong><br><sub>A tactical duel beneath the big top.</sub></p>
