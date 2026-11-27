# Hyphenation 0.1.0-alpha.20 (test build)

- Android inventory (GameMenu), MeleeWeapon only, including scythes: postfix on Item.getDescriptionWidth. Native Android 1.6.15.3 calculates weapon frame width from six localized stat labels using 9999 and 92px padding. Measure those same labels, reserve 48px inside the calculated frame, cap experimental description width at 512px, never reduce native width. Cache by font; clear on return to title. This aligns the width used by getDescription, height calculation and drawTooltip without modifying their other logic.
- Ordinary tools, catalogue paths, shops, desktop wrapping, RC8 localization and Language Bridge alpha.3 unchanged.
- Automatic diagnostics now [UV20], including WIDTH old/new and estimated stat frame width; actual BOX measurements retained.
- Geometry policy unit tests and compilation do not prove device rendering. Test sword/scythe and normal tools, check width/height and clipping on Android.
