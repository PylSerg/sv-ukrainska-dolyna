# Українська долина / Ukrainska Dolyna

Незалежна українська локалізація базової Stardew Valley 1.6 з власними модулями типографіки та підтримки вибору мови.

Автор: **PylSerg**

> 🌻 Перший публічний реліз **1.0.0-rc.6 (Pre-release)** опубліковано **26.11.2026** на GitHub та Nexus Mods. RC6 перевірено автором на чотирьох платформах.

## Завантаження / Downloads

- [Nexus Mods — універсальна збірка](https://www.nexusmods.com/stardewvalley/mods/56073)
- [GitHub Releases — універсальна збірка, окремі компоненти, вихідний код рушіїв і SHA-256](https://github.com/PylSerg/sv-ukrainska-dolyna/releases/tag/v1.0.0-rc.6)

Для звичайного встановлення достатньо одного універсального архіву та необхідних залежностей SMAPI і Content Patcher.

## Компоненти

| Компонент | Версія | Призначення |
| --- | --- | --- |
| Localization | 1.0.0-rc.6 | Український текст та графічні ресурси |
| Hyphenation | 0.1.0-alpha.15 | Адаптивні переноси слів та типографіка (необов’язковий) |
| Language Bridge | 0.1.0-alpha.3 | Вибір української мови на Android |

Українська додається як окрема мова `uk`, без заміни штатних мов. За аудитом пакета: 13 370 текстових записів та 162 графічні патчі. Сторонні моди не перекладаються. Рушій переносів використовує словник із 19 421 слова.

## Сумісність

| Платформа | Тестування RC6 автором |
| --- | --- |
| Windows / Steam | Пройдено |
| Linux / Steam | Пройдено |
| Android / SMAPI | Пройдено |
| R36H V21 / ArkOS / PortMaster | Пройдено |

Це практичні результати автора, не вичерпна перевірка всіх версій гри, SMAPI, сюжетних гілок або інших модів. macOS та мультиплеєр повністю не перевірені.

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

## Реліз та права

Див. [docs/RELEASE.md](docs/RELEASE.md). Власний код рушіїв пропонується під [MIT](LICENSE-MIT.txt), у межах прав автора. [Межі ліцензії](LICENSE_SCOPE.md) виключають переклад, словник, ігрові ресурси та сторонні матеріали. Проєкт безкоштовний і неофіційний. Автор залишає наявні шрифти й графіку для сумісності; явний дозвіл на їх поширення не підтверджено. Автор готовий замінити чи вилучити відповідні ресурси на вимогу правовласника.

---

## English

Ukrainska Dolyna is an independent Ukrainian localization for vanilla Stardew Valley 1.6, with optional Ukrainian hyphenation and an Android language selector bridge. It adds a separate Ukrainian language rather than replacing an existing language.

First public release candidate, published on November 26, 2026: Localization 1.0.0-rc.6, Hyphenation 0.1.0-alpha.15, Language Bridge 0.1.0-alpha.3. The author reports successful RC6 testing on Windows/Steam, Linux/Steam, Android/SMAPI and R36H V21/ArkOS/PortMaster. This does not constitute exhaustive compatibility certification; macOS and multiplayer are not fully tested.

Install compatible SMAPI and Content Patcher 2.8.0+, place the required module folders in Mods, launch through SMAPI and select Ukrainian. Android requires Language Bridge; desktop does not. Hyphenation is optional. Do not disable Windows security protections solely to load a mod.

See the [Steam Community installation guide](https://steamcommunity.com/sharedfiles/filedetails/?id=3846611737) (in Ukrainian) for step-by-step instructions and screenshots.

Author: PylSerg. Substantial generative AI involvement (ChatGPT): translation, code, graphical edits, documentation and promotional media. The author made editorial and technical decisions and performed runtime testing. Original game and assets belong to their respective rights holders. Release archives and engine source are available on [GitHub](https://github.com/PylSerg/sv-ukrainska-dolyna/releases/tag/v1.0.0-rc.6); the universal package is also available on [Nexus Mods](https://www.nexusmods.com/stardewvalley/mods/56073). Original engine code is offered under MIT, subject to the [license scope](LICENSE_SCOPE.md). The author has elected to retain existing fonts and graphics; explicit redistribution permission has not been established.
