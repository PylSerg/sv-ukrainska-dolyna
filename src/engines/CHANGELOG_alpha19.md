# Hyphenation 0.1.0-alpha.19 (diagnostic build)

- Android: automatic INFO records tagged `[UV19]` in SMAPI-latest.txt. No command or persistent console access required.
- PARSE records: original parser input, native result, final result, parse width, scale, measured width of each line, item ID when available. DRAW records: item ID/title, text submitted to tooltip, geometry overrides and font metrics at scale 1. BOX records: actual outer frame draw arguments (width, height, source rectangle, scale when supplied). CATALOGUE records: single-pass output and line metrics.
- Diagnostics are observational; do not change description text or rendering geometry. Exact usable inner box width is not directly exposed by every path; BOX is outer geometry, not a claim about padding or screen pixels. PARSE widths and font metrics are in game/font coordinates. Some calls happen before an item can be identified.
- Duplicate messages suppressed for the process lifetime; maximum 512 unique messages. Metric calculations are separately deduplicated. Desktop behavior unchanged from alpha.18.
- Existing alpha.18 wrapping, catalogue hooks, special order formatting and manual diagnostic command retained. RC8 localization and Language Bridge alpha.3 unchanged in combined package.
- Validation: both platform DLLs compiled against supplied references, 212 typography tests and 9 language preference tests passed. Harmony runtime hook execution and actual drawing remain to be tested on device. Existing unused-field warning remains.

## Android test
Install full package in Mods after removing the three old component folders. Launch with Ukrainian selected, open inventory and tap Rusty Sword, Hoe, Scythe and both catalogues if available. Quit and send SMAPI-latest.txt. Search for `[UV19]` if desired; no `uvhi` command needed. Restart the process for a fresh diagnostic session.
