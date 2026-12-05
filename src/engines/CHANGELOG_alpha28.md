# Hyphenation 0.1.0-alpha.28 — universal TEST

- Indexed SpriteText offsets: six exact native consumers, both platforms. Single interior ASCII spaces receive -2 native pixels on each edge, after runtime width verification. Leading, trailing, repeated and control-adjacent spaces stay native. No string mutation.
- Extra -1 native pixel on the entering edge of comma or period immediately following a verified і, І, ї, Ї. No extra correction on punctuation's exiting edge, or before other punctuation. Native glyph policy unchanged.
- Separate runtime checks for interior spacing and each punctuation glyph mask. Width verification is not a raster overlap test. No claim of measured in-game bitmap safety.
- Independent CompactPunctuationPairs option, punctuation-on/off commands. Existing spacing-on/off, glyphs-on/off retained. If indexed installation fails, alpha.27 fallback. If a metric probe fails, that correction is disabled. Contextual hyphenation retained.
- 342 autonomous tests, 9 bridge policy tests, 22 static metadata checks per game assembly, desktop loader/payload load and construction. Roslyn 4.3.1, game .NET 6 runtime, Android game references and PC SMAPI/Harmony reference; SMAPI reference floor normalized for Android and loader.
- Actual Harmony transpiler installation, runtime measurements and visual rendering are not verified in game. No changes to RC9 Localization or Language Bridge alpha.3. Other font paths unchanged.
