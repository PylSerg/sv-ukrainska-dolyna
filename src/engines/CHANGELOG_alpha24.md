# Hyphenation 0.1.0-alpha.24 — desktop test (2026-12-05)

- Preserve alpha.23 body/letter glyph and space behavior; no new glyph adjustments.
- Inspect desktop Stardew Valley 1.6.15.24356: DialogueBox.draw calls drawPortrait; drawPortrait contains exactly one SpriteText.drawStringHorizontallyCenteredAt call (IL_02bc). The centered helper calculates x - getWidthOfString(text,maxWidth)/2 before calling drawString.
- Desktop-only Harmony transpiler replaces that exact call with a same-signature wrapper, failing closed on unexpected call count. The wrapper activates existing verified lowercase Cyrillic і metrics for safe names, including the nested exact draw, and restores state in finally. No global font changes, no name changes, no wrapping or word-space compression in name scope. І/ї/Ї unchanged.
- `uv_hyphen glyphs-off/on` controls both body and portrait glyph spacing. `uv_hyphen inspect` includes `Portrait glyphs` (hook status and last eligible name widths/center/draw x).
- Tests: 243/243 typography, 9/9 bridge; desktop loader and payload compiled with Roslyn 4.3.1, isolated load/construct passed. Four portrait smoke checks passed (actual signatures, one call replacement, zero/two call rejection). Actual isolated Harmony installation blocked by MonoMod.Common reference 22.6.3.1 versus available 22.3.5.1. Actual in-game patch installation, drawing, and centering are not verified.
- Packaged Android payload is byte-identical to alpha.23; do not install this desktop test on Android. The loader and manifest identify alpha.24. Localization RC8 and Language Bridge alpha.3 unchanged; public releases untouched.
- Known compiler warning: desktop `mobileLetterWidth` unused, existing warning.
