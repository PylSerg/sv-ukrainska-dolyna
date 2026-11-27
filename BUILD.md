# Збирання рушіїв / Engine builds

## Поточний стан

Опублікована версія: Hyphenation 0.1.0-alpha.22 і Language Bridge 0.1.0-alpha.3 (RC8). Вихідний код поки доступний у [релізному архіві](https://github.com/PylSerg/sv-ukrainska-dolyna/releases/download/v1.0.0-rc.8/Ukrainska_Dolyna_Engines_alpha22_alpha3_source.zip). Перенесення файлів до основної гілки ще не завершено. Цей документ описує безпечну підготовку до перенесення; точну команду компіляції буде задокументовано після перевірки скриптів архіву.

### Перевірка початкового архіву

Завантажте архів за посиланням вище. У Linux виконайте в теці завантажень:

```sh
sha256sum Ukrainska_Dolyna_Engines_alpha22_alpha3_source.zip
unzip -t Ukrainska_Dolyna_Engines_alpha22_alpha3_source.zip
unzip -l Ukrainska_Dolyna_Engines_alpha22_alpha3_source.zip
```

SHA-256, надана GitHub для опублікованого файлу:

```text
e4b833c7b816a2fa166a566fc061dd81106a5942985d5c6bf8c90a951b75c185
```

Розпаковуйте початковий архів поза робочою копією репозиторію. Перед імпортом перевірте всі шляхи, вміст і ліцензії. Збережіть відносну структуру вихідного коду та скриптів, потрібну для збирання. Не змінюйте версії або функціональність під час перенесення. Реліз RC8 і його тег залишаються незмінними.

## Залежності та межі ліцензії

- Власний код рушіїв, власні скрипти та тести: MIT у межах прав автора.
- Словник, переклад, шрифти, графіка, сторонній код і залежності: не підпадають автоматично під MIT; див. [LICENSE_SCOPE.md](LICENSE_SCOPE.md). Не переносити словник без окремого з'ясування прав та умов поширення.
- Для компіляції використовувати локальні сумісні бібліотеки гри й SMAPI; не додавати їх до Git. Не додавати готові DLL у дерево вихідного коду.
- Після імпорту перевірити скрипти збірки для ПК і Android, задокументувати точні залежності, аргументи та запуск тестів. Лише після цього підтверджувати відтворюваність збірки.

## English

The verified RC8 engine source is published as a separate release ZIP. Source-tree migration is pending. Use the published SHA-256 above, inspect the archive outside the working tree and preserve its relative build paths. Do not commit game assemblies, SMAPI binaries, generated binaries or materials with unverified redistribution rights. The original code is MIT subject to the repository's license scope. Exact build and test commands must be derived from the inspected source scripts; this document does not claim a reproducible build has been verified.
