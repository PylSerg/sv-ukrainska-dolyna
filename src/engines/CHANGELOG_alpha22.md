# Hyphenation 0.1.0-alpha.22 — test

- Extend the tested Android melee inventory description-width alignment to desktop, after inspecting the desktop 1.6.15 game assembly: both allocate the maximum of six stat-label measurements plus 92 pixels.
- Use the same conservative 48px reserved padding and 512px cap; never reduce native width. Scope: Ukrainian locale, enabled mod, GameMenu, MeleeWeapon (including scythes).
- Desktop uvhi history includes WIDTH records. Android automatic diagnostics remain opt-in and off by default.
- Localization RC8 and Language Bridge alpha.3 are unchanged.
- Both platform DLLs compiled; 221 typography tests and 9 language preference tests passed. Actual game rendering on desktop still requires a smoke test; Android alpha.21 was previously tested, alpha.22 requires recheck.
