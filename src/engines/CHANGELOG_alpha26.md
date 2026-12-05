# Hyphenation 0.1.0-alpha.26 — Universal TEST (2026-12-05)

- Extend alpha.25 lowercase і spacing to ї and Ї; only zero native offsets are adjusted by -1 per edge.
- Each glyph has an independently verified mask, including single and consecutive glyph measurements. The diaeresis checks require a positive remaining advance, a Latin i width floor, and consistent pair advances. Failure of a single glyph does not disable other passing glyphs. Any probe exception disables all glyph adjustments for that probe.
- Preserve scoped dialogue/letter and portrait-name rendering. Cache keys and nested scope restoration now include the verified glyph mask. І, spaces and all unrelated glyphs keep their alpha.25 behavior.
- Build: Roslyn 4.3.1 with game .NET 6 runtime; loader, desktop and Android DLL compiled. Desktop warning CS0169 for mobileLetterWidth (existing). Android uses original Android game references and PC SMAPI/Harmony references; SMAPI reference floor normalized for loader and Android payload.
- 264 typography checks (21 added), 9 bridge policy checks, 6 static portrait checks per platform and desktop isolated loader/payload construction passed. Four synthetic portrait transpiler checks passed; actual isolated Harmony installation is still blocked by missing MonoMod.Common 22.6.3.1. Actual glyph visual spacing, dots and Android/desktop rendering must be checked in-game.
- Replace only Hyphenation. Localization RC8 and Language Bridge alpha.3 unchanged. No public release changes.
