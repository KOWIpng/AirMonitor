# 🌿 AirMonitor — система моніторингу якості повітря

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-Razor%20Pages-5C2D91)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-13%2B-4169E1?logo=postgresql&logoColor=white)
![Power BI](https://img.shields.io/badge/Power%20BI-Desktop-F2C811?logo=powerbi&logoColor=black)

Веб-застосунок на **ASP.NET Core (Razor Pages)** та **PostgreSQL** для перегляду даних станцій моніторингу повітря, формування звітів (PDF / CSV), візуалізації забруднення (PM2.5, PM10, SO₂, CO) та інтеграції з **Power BI**. Авторизація побудована на **реальних ролях PostgreSQL** (RBAC): права користувача визначає сама СУБД.

> Навчальний проєкт з курсу баз даних. Дані — вимірювання станцій у Києві та Дніпрі (джерела: KMDA, SaveEcoBot, MQTT), понад 3,4 млн записів за період 01.01.2025 — 08.02.2026.

## Зміст

- [Можливості](#можливості)
- [Скріншоти](#скріншоти)
- [Технології](#технології)
- [Структура проєкту](#структура-проєкту)
- [База даних](#база-даних)
- [Запуск проєкту](#запуск-проєкту)
- [Налаштування](#налаштування)
- [Імпорт даних](#імпорт-даних)
- [Power BI](#power-bi)
- [Типові проблеми](#типові-проблеми)
- [Безпека](#безпека)
- [Автор](#автор)

## Можливості

| Розділ | Що робить |
|---|---|
| **Вхід** | Логін і пароль **користувача PostgreSQL**; перевірка підключення виконує сама СУБД |
| **Дані** | Перегляд 11 таблиць БД (перші 50–1000 рядків), «білий список» таблиць, зрозумілі повідомлення про помилки прав доступу |
| **Станції** | Звіт «Підключені станції»: адреса, дата підключення (перше вимірювання), параметри повітря; експорт у **PDF**, **CSV**, друк |
| **Вимірювання** | Звіт за станцією й періодом: максимум, мінімум, середнє, кількість вимірювань; експорт у PDF / CSV |
| **Візуалізація** | 4 вкладки з таблицями й діаграмами Chart.js: максимуми PM2.5 / PM10 по областях; розподіл середньодобових значень PM2.5 (шкідливі рівні), SO₂ та CO за категоріями якості; збереження діаграм у PNG |
| **Power BI** | Відкриття звітів `.pbix` у Power BI Desktop прямо із застосунку або вбудовування опублікованих звітів |
| **Імпорт** *(лише адміністратор)* | Завантаження CSV у будь-яку з 11 таблиць з перетворенням типів, транзакційно (або все, або нічого) |

## Скріншоти

| Вхід | Перегляд даних |
|---|---|
| ![Вхід](docs/screenshots/login.png) | ![Перегляд даних](docs/screenshots/dataview.png) |

| Візуалізація (SO₂ за категоріями) | Імпорт CSV (адміністратор) |
|---|---|
| ![Візуалізація](docs/screenshots/analytics.png) | ![Імпорт CSV](docs/screenshots/import.png) |

## Технології

- **Backend:** C# / .NET 10, ASP.NET Core Razor Pages
- **Доступ до даних:** [Npgsql](https://www.npgsql.org/) — прямі SQL-запити (`NpgsqlCommand`), без Entity Framework
- **СУБД:** PostgreSQL — `ENUM`-типи, тип `POINT`, `LATERAL`-підзапити, `FILTER`, CTE, вікові вирази
- **Стан користувача:** `HttpContext.Session`
- **PDF:** [QuestPDF](https://www.questpdf.com/) (ліцензія Community)
- **Діаграми:** [Chart.js](https://www.chartjs.org/) + chartjs-plugin-datalabels
- **BI:** Microsoft Power BI Desktop (представлення `vw_*` у PostgreSQL → модель → звіти)
- **Інтерфейс:** власний CSS без фреймворків (шрифт Manrope, адаптивна верстка, стилі для друку)

## Структура проєкту

```
├── Pages/
│   ├── Index.cshtml(.cs)          # вхід (рядок підключення до БД)
│   ├── DataView.cshtml(.cs)       # перегляд таблиць
│   ├── Analytics.cshtml(.cs)      # візуалізація (4 вкладки)
│   ├── Import.cshtml(.cs)         # імпорт CSV (адміністратор)
│   ├── PowerBI.cshtml(.cs)        # Power BI
│   ├── Logout.cshtml(.cs)
│   ├── Reports/
│   │   ├── Stations.*             # звіт «Підключені станції»
│   │   └── Measurements.*         # звіт «Вимірювання за період»
│   └── Shared/_Layout.cshtml      # макет, навігація
├── Services/
│   ├── Db.cs                      # обгортка над Npgsql
│   ├── DbPageModel.cs             # базовий клас: сесія та перевірка входу
│   ├── ReportQueries.cs           # усі SQL-запити звітів
│   ├── ReportConfig.cs            # налаштування під дані (коди показників, пороги)
│   ├── ImportSpecs.cs             # опис CSV-імпорту для кожної таблиці
│   ├── PdfReports.cs              # генерація PDF
│   └── ReportModels.cs
├── sql/
│   ├── 01_indexes.sql             # індекси для швидких звітів
│   ├── 02_check_values.sql        # перевірка значень для ReportConfig
│   ├── 03_powerbi_views.sql       # представлення для Power BI
│   └── 04_grants.sql              # права admin_user / read_only_user
├── db/
│   └── schema.sql                 # схема БД (таблиці, enum-типи)
├── wwwroot/                       # CSS, JS
├── appsettings.json
└── Program.cs
```

## База даних

**Назва БД:** `AirMesure_clone`. Первинні ключі мають тип `CHAR(255)`, координати зберігаються як `POINT`, а категорії та статуси — як `ENUM`.

**Таблиці:** `station`, `station_address`, `measured_unit`, `station_measured_unit`, `measurement`, `breakpoint`, `kmda_station`, `saveecobot_station`, `mqtt_server`, `mqtt_server_message_unit`, `favorite_station`.

**ENUM-типи:** `source_type` (SaveEcoBot / KMDA / MQTT server), `status_type` (Active / Inactive), `category_type`, `time_period_type` (Current / 1 Hr / 8 Hr / 24 Hr), `calculation_type` (AQI(US) / CAQI(EU) / EAQI(EU)).

**Ролі (RBAC):**

| Користувач | Права |
|---|---|
| `admin_user` | повні права: перегляд, імпорт, зміна даних |
| `read_only_user` | лише `SELECT` на всі таблиці |

**Як визначається категорія якості.** Для середньодобового значення показника береться поріг із таблиці `breakpoint` з найбільшим `bottom`, що не перевищує значення (система `AQI(US)`; для PM2.5 — період `24 Hr`, для CO — `8 Hr`, для SO₂ — `1 Hr` та `24 Hr`).

## Запуск проєкту

### Вимоги

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- [PostgreSQL 13+](https://www.postgresql.org/download/) (з pgAdmin або `psql`)
- *(необов'язково)* Power BI Desktop — лише для розділу Power BI

### 1. Клонуйте репозиторій

```bash
git clone https://github.com/YOUR_USERNAME/AirMonitor.git
cd AirMonitor
```

### 2. Створіть базу даних і схему

У pgAdmin або `psql` під користувачем `postgres`:

```sql
CREATE DATABASE "AirMesure_clone";
```

Потім завантажте схему:

```bash
psql -U postgres -d AirMesure_clone -f db/schema.sql
```

### 3. Створіть користувачів і видайте права

```sql
CREATE ROLE admin_user     LOGIN PASSWORD 'змініть_пароль_адміна';
CREATE ROLE read_only_user LOGIN PASSWORD 'змініть_пароль_читача';
GRANT CONNECT ON DATABASE "AirMesure_clone" TO admin_user, read_only_user;
```

Підключіться до `AirMesure_clone` і виконайте `sql/04_grants.sql` (повні права для `admin_user`, `SELECT` для `read_only_user`).

### 4. Завантажте дані

Файли CSV з даними не зберігаються в репозиторії (таблиця `measurement` містить мільйони рядків). Є два способи:

- **Через застосунок:** увійдіть як `admin_user` → вкладка **Імпорт**. Завантажуйте таблиці по черзі: `station` → `measured_unit` → `station_address` → `kmda_station` / `saveecobot_station` / `mqtt_server` / `favorite_station` → `station_measured_unit` → `breakpoint` → `measurement`. Шаблони CSV можна завантажити на тій самій сторінці.
- **Через SQL:** `COPY ... FROM '...' CSV HEADER;` (потрібен доступ сервера до файлів).

### 5. (Рекомендовано) Індекси

```bash
psql -U postgres -d AirMesure_clone -f sql/01_indexes.sql
```

Без індексів звіти по таблиці `measurement` працюватимуть повільно.

### 6. Налаштуйте `ReportConfig.cs`

Відкрийте `Services/ReportConfig.cs` і перевірте, що коди показників (`pm2.5`, `pm10`, `so2`, `co`), періоди та назви «шкідливих» категорій збігаються з вашими даними. Допоможе `sql/02_check_values.sql`.

### 7. Запустіть застосунок

```bash
dotnet restore
dotnet run
```

Відкрийте адресу з консолі (зазвичай `https://localhost:7xxx`) і увійдіть як `admin_user` або `read_only_user`.

> У Visual Studio: відкрийте `.sln`, натисніть **F5**.

## Налаштування

| Що | Де |
|---|---|
| Хост і назва БД | `Pages/Index.cshtml.cs` — поля `Host`, `Database` (за потреби додайте `Port`) |
| Коди показників, періоди, шкідливі категорії, відповідність «місто → область» | `Services/ReportConfig.cs` |
| Звіти Power BI | `appsettings.json`, секція `PowerBI:Reports` |
| Шрифт для PDF | `Services/PdfReports.cs`, константа `Font` |

## Імпорт даних

Сторінка **Імпорт** доступна лише користувачам із правом `INSERT` (перевіряється при вході). Як це працює:

1. У транзакції створюється тимчасова таблиця (усі колонки `text`).
2. CSV потоково передається в неї через `COPY ... FROM STDIN` — серверу не потрібен доступ до файлів на диску.
3. `INSERT ... SELECT` переносить дані в цільову таблицю з перетворенням типів (`0/1/2` → `ENUM`, `lon/lat` → `POINT`, текст → `timestamptz`, `numeric`).
4. Будь-яка помилка скасовує всю транзакцію — у БД нічого не лишається.

Опція «Пропускати дублікати» використовує `ON CONFLICT DO NOTHING`.

## Power BI

`.pbix`-файли у репозиторій не входять (бінарні й великі). Щоб побудувати звіти:

1. Виконайте `sql/03_powerbi_views.sql` — створюються представлення `vw_station`, `vw_parameter`, `vw_station_parameter`, `vw_daily_stats`, `vw_daily_category`.
2. У Power BI Desktop: **Отримати дані → PostgreSQL** → `localhost` / `AirMesure_clone` → режим *Імпорт* → вибрати ці представлення.
3. Створіть зв'язки «факти → довідники» та міри DAX (`Max`, `Min`, `Avg = SUM(sum_value) / SUM(cnt)`).
4. Збережіть звіт як `.pbix`, укажіть шлях у `appsettings.json`:

```json
"PowerBI": {
  "Reports": [
    {
      "Title": "Візуалізація",
      "Description": "PM2.5 / PM10, SO2, CO",
      "FilePath": "C:/шлях/до/AirMonitor.pbix"
    }
  ]
}
```

На сторінці **Power BI** з'являться кнопки «Відкрити в Power BI Desktop» (працює, коли застосунок і браузер на одному комп'ютері з Windows) та «Завантажити .pbix». Для опублікованих звітів замість `FilePath` вкажіть `EmbedUrl`.

## Типові проблеми

| Симптом | Рішення |
|---|---|
| `42501: permission denied for table ...` | У користувача немає прав. Виконайте `sql/04_grants.sql` під власником таблиць у базі `AirMesure_clone` |
| Порожні діаграми | Значення в `Services/ReportConfig.cs` не збігаються з даними — запустіть `sql/02_check_values.sql` |
| `DocumentDrawingException: font 'Arial'` | У `Program.cs` має бути `QuestPDF.Settings.UseSystemFonts = true;`; на Linux змініть шрифт у `PdfReports.cs` |
| Windows блокує `.dll` (*Application Control policy has blocked this file*) | Smart App Control блокує непідписані збірки: вимкніть його в «Безпека Windows → Керування програмами та браузером» |
| Повільні звіти | Не виконано `sql/01_indexes.sql` |
| Кракозябри в CSV | Зберігайте файли в UTF-8; експортовані файли відкривайте в Excel (містять BOM) |

## Безпека

Проєкт навчальний, тому в ньому є спрощення, які варто врахувати перед будь-яким реальним використанням:

- рядок підключення з паролем користувача БД зберігається в серверній сесії (`HttpContext.Session`); для продакшну потрібні власна автентифікація та окремий сервісний акаунт;
- ім'я таблиці в `DataView` підставляється в SQL лише після перевірки за «білим списком»; усі інші значення передаються параметрами;
- права доступу не дублюються в коді — їх перевіряє PostgreSQL (`GRANT`/`REVOKE`);
- не публікуйте реальні паролі: файли `appsettings.Development.json`, `secrets.json` та `*.csv` виключені через `.gitignore`.

## Автор

**Гуцаленко Софія**
