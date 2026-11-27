# Українська долина / Ukrainska Dolyna

Незалежна українська локалізація базової Stardew Valley 1.6 з власними модулями типографіки та підтримки вибору мови.

Автор: **PylSerg**

> 🌻 [**1.0.0-rc.8 (Pre-release)**](https://github.com/PylSerg/sv-ukrainska-dolyna/releases/tag/v1.0.0-rc.8) з Hyphenation alpha.22 опубліковано на GitHub 28.11.2026 (за київським часом). Автор підтвердив візуальні тести на Linux/Steam та Android/SMAPI. Перший публічний реліз RC6 опубліковано 26.11.2026.

## Завантаження / Downloads

- [Nexus Mods — універсальна збірка](https://www.nexusmods.com/stardewvalley/mods/56073)
- [GitHub Release RC8 — універсальна збірка, окремі компоненти та вихідний код рушіїв](https://github.com/PylSerg/sv-ukrainska-dolyna/releases/tag/v1.0.0-rc.8)

Для звичайного встановлення достатньо одного універсального архіву та необхідних залежностей SMAPI і Content Patcher.

## Компоненти RC8

| Компонент | Версія | Призначення |
| --- | --- | --- |
| Localization | 1.0.0-rc.8 | Український текст та графічні ресурси |
| Hyphenation | 0.1.0-alpha.22 | Адаптивні переноси слів та типографіка (необов’язковий) |
| Language Bridge | 0.1.0-alpha.3 | Вибір української мови на Android |

Українська додається як окрема мова `uk`, без заміни штатних мов. За аудитом пакета: 13 370 текстових записів та 162 графічні патчі. Сторонні моди не перекладаються. Рушій переносів використовує словник із 19 421 слова.

## Сумісність

| Платформа | RC6 | RC8 + alpha.22 |
| --- | --- | --- |
| Windows / Steam | Пройдено | Окремо не перевірено |
| Linux / Steam | Пройдено | Візуальний тест пройдено |
| Android / SMAPI | Пройдено | Візуальний тест пройдено |
| R36H V21 / ArkOS / PortMaster | Пройдено | Окремо не перевірено |

Це практичні результати автора, не вичерпна перевірка всіх версій гри, SMAPI, сюжетних гілок або інших модів. macOS та мультиплеєр повністю не перевірені.

## Що нового в RC8

- Звірено 591 назву меблів; оновлено 149 назв, усі вкладаються в 30 символів.
- Покращено описи шпалер і назву підлогового покриття, оформлення дев’яти підписів спеціальних замовлень.
- Усунено повторне форматування описів каталогів та зайві переноси в підказках предметів.
- Узгоджено ширину описів зброї та кіс із рамками підказок на ПК та Android.
- Удосконалено `uvhi`; автоматична детальна Android-діагностика вимкнена за замовчуванням.

## Встановлення

[Українськомовний посібник у Steam Community](https://steamcommunity.com/sharedfiles/filedetails/?id=3846611737) — покрокові інструкції для Windows, Linux, Android та R36H / PortMaster, знімки екрана та зворотний зв’язок.

1. Встановіть сумісні [SMAPI](https://smapi.io/) та [Content Patcher](https://www.nexusmods.com/stardewvalley/mods/1915) 2.8.0 або новіший. Рушії розраховані на гру від 1.6.15.
2. Закрийте гру, зробіть резервну копію збережень, приберіть попередні копії модів і CLF/CLBF при переході на власний місток.
3. Розпакуйте потрібні теки модулів безпосередньо в Mods. Залиште структуру platform/ незмінною.
4. Запустіть гру через SMAPI та виберіть українську. На Android потрібен сумісний [Android SMAPI](https://github.com/NRTnarathip/SMAPI-Android-1.6) і Language Bridge. На ПК Language Bridge не потрібний.
5. На R36H використовуйте вже налаштований сумісний порт гри зі SMAPI; перевіряйте запас пам’яті.

Windows Smart App Control може блокувати непідписані DLL. Не вимикайте системний захист заради мода. На ПК можна використовувати Localization без обох DLL-модів.

## Авторство та ШІ

Stardew Valley та оригінальні ресурси: ConcernedApe. SMAPI та Content Patcher: Pathoschild і співавтори. Android SMAPI: NRTnarathip. Подяка ThatHunky та DID за CLF/CLBF. ChatGPT брав значну участь у створенні перекладу, коду, графічних правок, документації та промоматеріалів. PylSerg приймав редакційні й технічні рішення та тестував гру.

## Вихідний код рушіїв / Engine source

- [Вихідні матеріали Hyphenation та Language Bridge](src/engines): код, маніфести, словник, тести й скрипт збирання.
- [BUILD.md](BUILD.md): залежності та інструкція компіляції для ПК й Android.

The engine sources, dictionary data, tests and build tooling are tracked in `src/engines`; see [BUILD.md](BUILD.md). The MIT license applies only within the scope specified in [LICENSE_SCOPE.md](LICENSE_SCOPE.md).

## Реліз та права

Див. [docs/RELEASE.md](docs/RELEASE.md). Власний код рушіїв пропонується під [MIT](LICENSE-MIT.txt), у межах прав автора. [Межі ліцензії](LICENSE_SCOPE.md) виключають переклад, словник, ігрові ресурси та сторонні матеріали. Проєкт безкоштовний і неофіційний. Автор залишає наявні шрифти й графіку для сумісності; явний дозвіл на їх поширення не підтверджено. Автор готовий замінити чи вилучити відповідні ресурси на вимогу правовласника.

---

## English

Ukrainska Dolyna is an independent Ukrainian localization for vanilla Stardew Valley 1.6, with optional Ukrainian hyphenation and an Android language selector bridge. It adds a separate Ukrainian language rather than replacing an existing language.

[RC8 was published on GitHub](https://github.com/PylSerg/sv-ukrainska-dolyna/releases/tag/v1.0.0-rc.8) on November 27, 2026 (UTC; November 28 in Kyiv): Localization 1.0.0-rc.8, Hyphenation 0.1.0-alpha.22, Language Bridge 0.1.0-alpha.3. The author confirms visual testing on Linux/Steam and Android/SMAPI. The update reviews 591 furniture names (149 revised), improves special-order signatures and tooltip wrapping, and aligns melee weapon and scythe descriptions with tooltip width on both platforms. The first public release candidate RC6 was published on November 26, 2026. The author reports successful RC6 testing on Windows/Steam, Linux/Steam, Android/SMAPI and R36H V21/ArkOS/PortMaster. This does not constitute exhaustive compatibility certification; macOS and multiplayer are not fully tested.

Install compatible SMAPI and Content Patcher 2.8.0+, place the required module folders in Mods, launch through SMAPI and select Ukrainian. Android requires Language Bridge; desktop does not. Hyphenation is optional. Do not disable Windows security protections solely to load a mod.

See the [Steam Community installation guide](https://steamcommunity.com/sharedfiles/filedetails/?id=3846611737) (in Ukrainian) for step-by-step instructions and screenshots.

Author: PylSerg. Substantial generative AI involvement (ChatGPT): translation, code, graphical edits, documentation and promotional media. The author made editorial and technical decisions and performed runtime testing. Original game and assets belong to their respective rights holders. Published release archives and engine source are available on [GitHub](https://github.com/PylSerg/sv-ukrainska-dolyna/releases); the universal package is also available on [Nexus Mods](https://www.nexusmods.com/stardewvalley/mods/56073). Original engine code is offered under MIT, subject to the [license scope](LICENSE_SCOPE.md). The author has elected to retain existing fonts and graphics; explicit redistribution permission has not been established.
