# Changelog

## 1.0.0-rc.10 — 2026-12-05 (GitHub pre-release)

- Localization 1.0.0-rc.10; Hyphenation 0.1.0-alpha.29; Language Bridge 0.1.0-alpha.3.
- Глобальна корекція інтервалів літер і, І, ї, Ї, одиночних міжслівних пробілів і пар із комою/крапкою.
- Узгоджене вимірювання, центрування та перенесення тексту.
- Вимкнення тіней тексту для української локалі (`DisableTextShadows: true`); параметр дозволяє повернути штатне відображення.
- Оновлено три шаблони зачинених дверей з Ukrainska Dolyna Plus із гендерними підстановками; «кімнати» замість «спальні».
- Скорочено назву «Покинутий JojaMart» (два записи) та відновлено дворядковий напис «Назва ферми».
- За результатами збірки alpha.29: 350 автоматизованих перевірок типографіки та 9 перевірок мовного містка. Автор підтвердив візуальне вимкнення тіней на дошці спеціальних замовлень на ПК; alpha.28 перевірено на Android, встановлено 6/6 indexed spacing hooks без помилок у наданому журналі. Alpha.29 на Android і повне охоплення нестандартних тіней ще не підтверджено.
- Опубліковано [RC10 Pre-release](https://github.com/PylSerg/sv-ukrainska-dolyna/releases/tag/v1.0.0-rc.10); універсальний ZIP звірено за SHA-256. Вихідний код усіх 53 файлів alpha.29 + alpha.3 імпортовано до `src/engines/` із перевіркою Git-хешів.

English: Ukrainian glyph spacing, single interior spaces, comma/period kerning, consistent measurement and wrapping, configurable text-shadow suppression and six localization corrections. Author-confirmed desktop visual test of shadow suppression; Android runtime confirmed for alpha.28 only.

## 1.0.0-rc.8 — 2026-11-28 (GitHub pre-release)

- Localization 1.0.0-rc.8; Hyphenation 0.1.0-alpha.22; Language Bridge 0.1.0-alpha.3.
- Звірено 591 назву меблів за англійським оригіналом, оновлено 149; дотримано ліміт 30 символів.
- Уточнено назву підлогового покриття та опис шпалер.
- Дев'ять підписів спеціальних замовлень відокремлено порожнім рядком і захищено від розривів.
- Усунено повторне форматування описів звичайного й меблевого каталогів.
- Зайві переноси в підказках предметів відхиляються, якщо не скорочують кількість рядків.
- Узгоджено ширину описів зброї та кіс із рамкою підказки на ПК та Android.
- Команда `uvhi` зберігає історію підказок; автоматична детальна Android-діагностика вимкнена за замовчуванням.
- За збереженим журналом збірки: 230 успішних автоматизованих тестів. Автор підтвердив візуальні тести alpha.22 на Linux/Steam та Android/SMAPI; окремі фінальні журнали alpha.22 не надано. Windows і R36H для RC8 окремо не перевірені.
- Публічні архіви підготовлено без перекомпіляції та змін внутрішніх файлів протестованих збірок; п’ять ZIP опубліковано в [GitHub Release RC8](https://github.com/PylSerg/sv-ukrainska-dolyna/releases/tag/v1.0.0-rc.8).

English: furniture terminology review, improved special-order signatures, single-pass catalogue formatting, stricter tooltip hyphenation, desktop and Android melee tooltip width alignment, and opt-in Android diagnostics. Author-confirmed visual tests on Linux and Android.

## 1.0.0-rc.6 — 2026-11-26 (first public pre-release)

- Localization 1.0.0-rc.6; Hyphenation 0.1.0-alpha.15; Language Bridge 0.1.0-alpha.3.
- Виправлено початок динамічного опису особливого замовлення «Печерний патруль».
- Актуалізовано інструкції встановлення без CLF/CLBF.
- Автор у маніфестах: PylSerg; внутрішні ідентифікатори та DLL не змінено під час пакування.
- Автор підтвердив практичне тестування RC6 на Windows/Steam, Linux/Steam, Android/SMAPI та R36H V21/ArkOS/PortMaster.
- Автор обрав MIT для власного коду рушіїв та збереження наявних ігрових ресурсів; явний дозвіл на їх поширення не підтверджено. Перший реліз опубліковано на [GitHub](https://github.com/PylSerg/sv-ukrainska-dolyna/releases/tag/v1.0.0-rc.6) та [Nexus Mods](https://www.nexusmods.com/stardewvalley/mods/56073).

English: first public release candidate, published on November 26, 2026, tested by the author on the four listed platforms. No stable 1.0.0 release is claimed.
