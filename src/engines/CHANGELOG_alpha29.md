# 0.1.0-alpha.29 — RC10 Universal

- Optional `DisableTextShadows` (default true) limited to `uk` and Enabled.
- `Utility.drawTextWithShadow` shadowIntensity -> zero; colored shadow argument -> transparent.
- Tooltip shadow parameter -> non-null transparent color.
- Guarded transpiler for exact Game1 text shadow color fields and SpriteText.shadowAlpha, in original game drawing methods only.
- No global color changes, no graphical object/character shadows, no layout changes.
- `uv_hyphen shadows-off` removes shadows, `shadows-on` restores them. `inspect` reports hooks.
- Android metadata audited. Desktop and Android compilation and 350 policy/regression checks passed. Author visually confirmed shadow removal on the special orders board in the desktop UI. Android runtime, other screens and hardcoded shadow coverage remain to be verified. The RC10 package reuses the tested alpha.29 binaries without recompilation.
