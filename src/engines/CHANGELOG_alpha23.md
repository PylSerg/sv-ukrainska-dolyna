# Hyphenation 0.1.0-alpha.23 — experimental test build

- Independent `CompactUkrainianGlyphs` option, default true; `uv_hyphen glyphs-on` / `glyphs-off` clear caches and persist the option.
- Only lowercase Cyrillic і receives a candidate offset of -1 native pixel per edge, and only when the native offset is zero.
- Measured width probe must pass against Latin i and consecutive іі at current zoom before activation. Other letters (І, ї, Ї, Latin i) are measured or left unchanged; no global font edits.
- Existing Ukrainian body-render guards are retained. Space and glyph scopes are independent; letter/dialogue cache keys include both; scope restoration handles nested draws.
- `uv_hyphen inspect` reports native and corrected widths and verification outcome.
- Adds 12 pure policy regression assertions. 233 typography assertions and 9 unchanged bridge policy assertions passed; all three Hyphenation DLLs compiled. Desktop loader and payload constructed in an isolated CLR smoke test. Real in-game Harmony execution, glyph probes and visual rendering, and Android runtime loading remain unverified. Desktop compile retains the existing unused mobileLetterWidth field warning. No game or dependency libraries included.
