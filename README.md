# Українська долина / Ukrainska Dolyna

Українська локалізація оригінальної Stardew Valley 1.6 з власними модулями типографіки та підтримки вибору мови.

Автор: **PylSerg**

> Перший реліз 1.0.0 готується на основі RC6. Готові архіви та вихідний код ще не опубліковані в цьому репозиторії.

## Компоненти

| Компонент | Версія першого релізу | Призначення |
| --- | --- | --- |
| Localization | 1.0.0 | Український текст та графічні ресурси |
| Hyphenation | 0.1.0-alpha.15 | Адаптивні переноси слів та типографіка |
| Language Bridge | 0.1.0-alpha.3 | Вибір української мови на Android |

Рушій переносів використовує словник із 19 421 слова. На ПК Language Bridge залишає штатний вибір мови без змін.

## Сумісність

Попередні збірки практично перевірено на Windows, Linux, Android та R36H (ArkOS). Це не гарантія сумісності з усіма версіями гри, SMAPI або іншими модами. RC6 і фінальна збірка потребують окремої перевірки після пакування.

## Встановлення

1. Встановіть сумісні з вашою версією гри [SMAPI](https://smapi.io/) та [Content Patcher](https://www.nexusmods.com/stardewvalley/mods/1915).
2. Розпакуйте три теки модулів у теку Mods, не залишаючи дублікати попередніх версій.
3. Запустіть гру через SMAPI та виберіть українську мову.
4. На Android потрібен сумісний Android-порт SMAPI; Language Bridge забезпечує пункт вибору мови. На ПК модуль Language Bridge необов’язковий.
5. На R36H використовуйте вже налаштований сумісний порт гри зі SMAPI; перевіряйте запас пам’яті.

Windows Smart App Control може блокувати непідписані DLL. Не вимикайте захист системи лише заради мода: на ПК можна не встановлювати Language Bridge, якщо блокується саме він.

## Підготовка релізу

Інструкція: [docs/RELEASE.md](docs/RELEASE.md). Скрипт пакування використовує наявні локальні ZIP, не завантажує гру і не компілює рушії повторно.

## Права

Stardew Valley належить її правовласникам. Проєкт не є офіційним продуктом гри. Перед публікацією архівів необхідно перевірити права на поширення ігрових шрифтів та інших ресурсів, а також обрати ліцензію для власного коду. Цей README не надає дозволу на поширення сторонніх матеріалів.

---

## English

Ukrainska Dolyna is a Ukrainian localization for vanilla Stardew Valley 1.6, featuring adaptive Ukrainian hyphenation and an Android language selector bridge.

The initial release is planned as Localization 1.0.0, Hyphenation 0.1.0-alpha.15 and Language Bridge 0.1.0-alpha.3. Earlier builds have been practically tested on Windows, Linux, Android and R36H (ArkOS). The final package still requires validation.

Install compatible SMAPI and Content Patcher, then place the three module folders in Mods and select Ukrainian in the game. Language Bridge is optional on desktop. Do not disable Windows security protections solely to load a mod.

Release archives and engine source have not yet been published. Game-derived assets require a redistribution review; a license for original code must be chosen separately.
