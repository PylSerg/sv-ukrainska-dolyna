# Verification status for alpha.29 TEST
Built successfully using Roslyn 4.3.1 and the complete .NET 6.0.32 runtime from the supplied PC game archive without Content. Desktop and Android DLLs and the universal loader compiled; SMAPI reference floor normalization succeeded.
350/350 typography and policy checks (342 previous + 8 new), 9/9 bridge persistence policy checks passed. The bridge build was not included in the test mod ZIP; retain the released alpha.3.
The Android shadow audit is static IL evidence, not runtime execution. Other metadata and smoke files retained from alpha.28 are historical, not new verification of alpha.29.
Actual Harmony installation and visual rendering on both platforms remain untested. Full coverage of hard-coded or other text shadows is not established.

## RC10 packaging update (2026-12-05)
Author visually confirmed shadow removal on the special orders board in the desktop UI. The RC10 bundle uses the same DLLs as the alpha.29 test ZIP. No new tests were run during packaging. Android runtime and full coverage remain unverified.
