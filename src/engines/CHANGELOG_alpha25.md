# Hyphenation 0.1.0-alpha.25 — Universal TEST (2026-12-05)

- Preserve alpha.24 desktop behavior and enable its narrow portrait-name patch on Android.
- Inspected Android Stardew Valley 1.6.15.3: DialogueBox.drawPortrait(SpriteBatch) calls SpriteText.drawStringHorizontallyCenteredAt exactly once at IL_02b0. Arguments match desktop: full reveal 999999, width -1, height 999999, junimo false, maxWidth 99999. The helper measures width and then draws. The existing exact-name nested scope and fail-closed guard are retained.
- Only lowercase Cyrillic і is adjusted. Spaces in names, other glyphs, original name data, font assets, other UI and hyphenation logic unchanged. Both platforms use the same portrait diagnostics.
- Build: Roslyn 4.3.1 on game .NET 6 runtime; universal loader, desktop payload and Android payload all compiled. Android uses actual game/MonoGame references plus desktop SMAPI/Harmony references as in alpha.23. SMAPI reference version normalized to 4.0.0.0 for loader and Android payload.
- 243/243 typography checks and 9/9 bridge policy checks passed. Desktop loader and payload isolated load/construct passed. Six static metadata checks passed for each platform; four desktop synthetic transpiler checks passed. Actual isolated Harmony installation remains blocked by missing MonoMod.Common 22.6.3.1; Android runtime and visual results remain unverified.
- Replace only Hyphenation; keep Localization RC8 and Language Bridge alpha.3. Public releases unchanged.
