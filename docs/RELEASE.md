# Підготовка першого публічного релізу RC6

Тег: `v1.0.0-rc.6`. Тип GitHub Release: Pre-release. Автор: PylSerg.

## Архіви

- Ukrainska_Dolyna_RC6_Universal_alpha15_alpha3.zip
- Ukrainska_Dolyna_Localization_1.0.0-rc.6_Universal.zip
- Ukrainska_Dolyna_Hyphenation_0.1.0-alpha.15_Universal.zip
- Ukrainska_Dolyna_Language_Bridge_0.1.0-alpha.3_Universal.zip
- Ukrainska_Dolyna_Engines_alpha15_alpha3_source.zip
- SHA256SUMS.txt

Поточний скрипт scripts/package_release.py розрахований на майбутнє підвищення версії до стабільної 1.0.0; для RC6 його не запускайте. Використовуйте підготовлені RC6-архіви після перевірки прав, актуалізації документації та контрольних сум.

## Перед публікацією

- [x] Автор підтвердив тестування RC6 на Windows/Steam, Linux/Steam, Android/SMAPI та R36H V21/ArkOS/PortMaster.
- [ ] Підтвердити права на поширення перекладу, двох XNB-шрифтів та графічних ресурсів; за потреби перейти до локального формування ресурсів із легально встановленої гри.
- [ ] Перевірити походження сторонніх матеріалів та обрати ліцензію лише для власного коду; не поширювати її на ресурси гри.
- [ ] Вказати на Nexus Mods AI-Generated Content і AI Media, пояснити використання ChatGPT, заповнити дозволи на повторне використання і форки. Рекомендоване значення до окремого рішення автора: Ask Me. [Правила Nexus](https://help.nexusmods.com/article/180-ai-policy-changes-2026).
- [ ] Після перевірки прав створити GitHub Pre-release та завантажити дозволені архіви; на Nexus окремо опублікувати сторінку мода.
- [ ] Перевірити опубліковані завантаження та SHA-256.

Не вважати тестування доказом сумісності всіх функцій, версій або модів. Не вимикати захист Windows заради непідписаних DLL.
