# Публічний реліз RC8

Тег: `v1.0.0-rc.8`. Тип GitHub Release: Pre-release. Автор: PylSerg. [Опубліковано](https://github.com/PylSerg/sv-ukrainska-dolyna/releases/tag/v1.0.0-rc.8) 28.11.2026 за київським часом (27.11.2026 22:10:47 UTC).

## Архіви RC8

- Ukrainska_Dolyna_RC8_alpha22_alpha3_Universal.zip
- Ukrainska_Dolyna_Localization_1.0.0-rc.8_Universal.zip
- Ukrainska_Dolyna_Hyphenation_0.1.0-alpha.22_Universal.zip
- Ukrainska_Dolyna_Language_Bridge_0.1.0-alpha.3_Universal.zip
- Ukrainska_Dolyna_Engines_alpha22_alpha3_source.zip

П’ять ZIP наявні в GitHub Release. GitHub повертає SHA-256 для кожного; окремого SHA256SUMS.txt у релізі немає. Незалежне звірення з локальними архівами ще не проведено. Скрипт scripts/package_release.py призначений для старого переходу RC6 до 1.0.0; не використовувати для RC8.

## Контрольний список RC8

- [x] Автор підтвердив візуальне тестування alpha.22 на Linux/Steam та Android/SMAPI.
- [x] За журналом збірки пройдено 230 автоматизованих тестів.
- [x] Звірено 591 назву меблів і ліміт 30 символів.
- [x] Автоматична детальна діагностика вимкнена за замовчуванням.
- [ ] Окремі фінальні журнали SMAPI alpha.22 (не надано).
- [x] GitHub Pre-release з тегом v1.0.0-rc.8 опубліковано; наявні п’ять ZIP.
- [ ] Звірити SHA-256 опублікованих архівів.
- [ ] Оновити Nexus Mods.
- [x] Зафіксовано факт публікації у README.

Межі ліцензії та авторство залишаються незмінними: див. [LICENSE_SCOPE.md](../LICENSE_SCOPE.md). Не включати бібліотеки гри, SMAPI або Content Patcher до релізних архівів. Windows та R36H для RC8 окремо не перевірені.

---

# Перший публічний реліз RC6

Тег: `v1.0.0-rc.6`. Тип GitHub Release: Pre-release. Автор: PylSerg.

Опубліковано 26.11.2026: [GitHub Release](https://github.com/PylSerg/sv-ukrainska-dolyna/releases/tag/v1.0.0-rc.6) та [Nexus Mods](https://www.nexusmods.com/stardewvalley/mods/56073).

## Архіви

- Ukrainska_Dolyna_RC6_Universal_alpha15_alpha3.zip
- Ukrainska_Dolyna_Localization_1.0.0-rc.6_Universal.zip
- Ukrainska_Dolyna_Hyphenation_0.1.0-alpha.15_Universal.zip
- Ukrainska_Dolyna_Language_Bridge_0.1.0-alpha.3_Universal.zip
- Ukrainska_Dolyna_Engines_alpha15_alpha3_source.zip
- SHA256SUMS.txt

Поточний скрипт scripts/package_release.py розрахований на майбутнє підвищення версії до стабільної 1.0.0; для RC6 його не запускайте. Використовуйте остаточні RC6-архіви з актуальними повідомленнями про ліцензію та контрольними сумами.

## Контрольний список релізу

- [x] Автор підтвердив тестування RC6 на Windows/Steam, Linux/Steam, Android/SMAPI та R36H V21/ArkOS/PortMaster.
- [x] Автор вирішив залишити наявні ресурси для сумісності. Явний дозвіл на поширення ігрових ресурсів не підтверджено; див. [межі ліцензії](../LICENSE_SCOPE.md).
- [x] Автор обрав MIT лише для власного коду рушіїв; сторонні матеріали виключені.
- [x] На Nexus Mods зазначено AI-Generated Content, AI Media, опис використання ChatGPT, авторство та власні умови поширення. [Правила Nexus](https://help.nexusmods.com/article/180-ai-policy-changes-2026).
- [x] GitHub Pre-release опубліковано з п’ятьма ZIP і SHA256SUMS.txt; на Nexus Mods опубліковано універсальну збірку.
- [ ] Окремо звірити SHA-256 завантажених архівів з опублікованими контрольними сумами.

Не вважати тестування доказом сумісності всіх функцій, версій або модів. Не вимикати захист Windows заради непідписаних DLL.
