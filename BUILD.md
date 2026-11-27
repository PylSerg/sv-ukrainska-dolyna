# Збирання рушіїв / Engine builds

## Версії та структура

Hyphenation 0.1.0-alpha.22 і Language Bridge 0.1.0-alpha.3 (RC8). Еталон: [опублікований вихідний архів](https://github.com/PylSerg/sv-ukrainska-dolyna/releases/download/v1.0.0-rc.8/Ukrainska_Dolyna_Engines_alpha22_alpha3_source.zip).

SHA-256 архіву за даними GitHub:

```text
e4b833c7b816a2fa166a566fc061dd81106a5942985d5c6bf8c90a951b75c185
```

Вихідні матеріали імпортовано до [`src/engines/`](src/engines) комітом [`300884f`](https://github.com/PylSerg/sv-ukrainska-dolyna/commit/300884f3c49e7efc1c454bafcfef4c33deefcd9a). Перевірено наявність усіх 30 файлів у початковій відносній структурі, зокрема 19 421 запису словника, відповідні версії маніфестів і наявність файлів, необхідних для локального скрипту збірки. Незалежне побайтове звірення з ZIP ще не проведено. Наявність дерева можна перевірити командою `git ls-files src/engines`.

## Залежності

- Bash, coreutils (realpath), awk; .NET SDK із компілятором Roslyn, сумісним із C# 10, та відповідний .NET runtime.
- Локальна тека ПК-версії Stardew Valley 1.6.15 зі встановленим SMAPI. Скрипту потрібні Stardew Valley.dll, StardewModdingAPI.dll, MonoGame.Framework.dll, 0Harmony.dll (у smapi-internal або корені), бібліотеки System.* і netstandard.dll.
- Локальна тека Android references: StardewValley.dll, MonoGame.Framework.dll, StardewValley.GameData.dll.
- Локальний Mono.Cecil.dll, сумісний із використовуваним runtime.

Не додавайте бібліотеки гри, SMAPI чи сторонні бінарні залежності до репозиторію.

## Компіляція та тести

Команда, визначена в оригінальному build.sh:

```bash
cd src/engines
bash build.sh "/path/to/PC game" "/path/to/android-references" "/path/to/Mono.Cecil.dll"
```

Якщо працюєте з окремим архівом, перейдіть до теки, де лежить build.sh. За потреби можна явно вказати Roslyn через змінну середовища `CSC_OVERRIDE` (шлях до csc.dll). Скрипт сам знаходить компілятор встановленого SDK, якщо змінна не задана.

Скрипт спочатку компілює й запускає обидва набори тестів, потім збирає універсальні завантажувачі та платформні DLL, нормалізує API-посилання і копіює маніфести, конфігурацію та README_UK.md. Результати:

- `build/test_results.txt` — тести типографіки.
- `build/bridge_test_results.txt` — тести мовних налаштувань.
- `dist/Ukrainska Dolyna - Hyphenation/` та `dist/Ukrainska Dolyna - Language Bridge/` — готові компоненти.

Теки build/ і dist/ є локальними результатами, не частиною вихідного коду. Для RC8 за попереднім журналом збірки пройдено 221 тест типографіки та 9 тестів Language Bridge. Повторна компіляція після імпорту ще не виконувалася.

## Межі ліцензії

Власний код, власні скрипти та тести: MIT у межах прав автора. `dictionary.tsv`, `manual_words.txt` та інші мовні дані зберігаються разом із вихідними матеріалами за рішенням автора для резервування й відтворення збірки, але не стають MIT-ліцензованими внаслідок імпорту. Публічне поширення потребує відповідних прав. Див. [LICENSE_SCOPE.md](LICENSE_SCOPE.md). Тег та архіви RC8 не змінюються.

## English

The RC8 engine source is now tracked in src/engines; all 30 paths are present, including dictionary data (outside the MIT license scope). Byte-for-byte comparison with the release archive has not yet been performed. Run bash build.sh with the PC game directory, Android reference directory and Mono.Cecil.dll path. The script runs both test suites and produces platform-specific and universal modules under dist/. Game assemblies and generated output must remain local. A fresh build from the imported Git tree has not yet been verified.
