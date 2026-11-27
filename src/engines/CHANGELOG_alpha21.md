# Hyphenation 0.1.0-alpha.21 — public release candidate

- Preserves alpha.20 text layout and Android melee inventory width alignment.
- Automatic Android diagnostics are disabled by default (`AutomaticAndroidDiagnostics: false`). Enable with `uv_hyphen diagnostics-on` or edit config.json with the game closed; disable with `uv_hyphen diagnostics-off`. `uvhi` remains available.
- Detailed Android metric collection and UV20 item logs are gated by this setting; startup and error messages remain available. Diagnostic hooks stay installed for opt-in use.
- Desktop and Android compilation and existing regression tests passed. Alpha.20 was visually accepted on Android by the author; alpha.21 needs a final in-game smoke test. No final alpha.20 SMAPI log was provided.
