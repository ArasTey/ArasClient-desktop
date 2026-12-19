# Material 3 Expressive

An optional native Avalonia appearance for ArasClient, not a platform migration.
The application's existing theme menu is the entry point. The default remains iOS
Glass; installing or upgrading does not opt users into Material. Connection, ports,
profile selection, throughput and settings still belong to their original controls
and data bindings.

## Design and implementation

* **State first.** The original A remains stationary inside an eight-lobed indigo
  cookie, yellow rounded diamond with progress arcs, or mint disc with confirmation
  badge. Shape, label and movement distinguish connection states without color
  alone. A request is never delayed to allow an animation to finish.
* **Containment.** The primary action gets the largest, state-colored surface.
  Downlink and uplink have individual tonal containers; related settings form one
  quieter group. A brighter bottom-navigation selection is distinct from the
  lower-contrast sliding pill substrate in settings; this lets light tab labels stay
  legible as that indicator travels behind them.
* **Reusable colors.** Material3Roles maps named roles to Aras and Semi token
  aliases only inside this variant's resource dictionary. Material-specific
  selectors are gated together, including popup styles. Knobs, error messages,
  disabled items, focus rings and chart series are separate roles, not scattered
  hardcoded foregrounds.
* **Typography.** Roboto Flex is packaged locally. At its default font instance
  each Latin digit has the same advance, so an updating timer does not wobble.
  Vazirmatn (already bundled) and system fallbacks handle Persian/Arabic and
  other unsupported scripts. Theme code neither selects a language nor changes
  display scale.
* **Native interaction.** A short bounded, contact-origin ink layer can be
  switched on for Material actions. It observes a pointer press without handling
  the input; the underlying control retains native clicks and keyboard behavior.
  When a gesture ends, a window is minimized, or this theme is switched off,
  there is no idle animation loop. Disabled/reduced-motion users still receive
  the native control's static pressed/focus state.

## Sources and licensing

* [Material 3 Expressive research](https://design.google/library/expressive-material-design-google-research):
  emphasis through color, shape, scale, motion and grouping.
* [Material 3 color roles](https://m3.material.io/styles/color/roles) and
  [native layout/typography guidance](https://developer.android.com/develop/ui/compose/designsystems/material3):
  use separate container, content and interactive roles.
* [Rounded shapes and morphing](https://developer.android.com/develop/ui/compose/graphics/draw/shapes):
  stable point correspondence, one evolving contour.
* [Material Symbols](https://developers.google.com/fonts/docs/material_symbols):
  consistent optical size and icon weight. Existing Aras brand assets remain the
  source of truth; the theme uses local vectors, not Google brand marks.
* [WCAG 2.2](https://www.w3.org/TR/WCAG22/): contrast, keyboard focus and interaction
  checks inform design, not a claim of WCAG certification.
* [Roboto Flex distribution](https://github.com/google/fonts/tree/main/ofl/robotoflex):
  SIL Open Font License 1.1, distributed alongside the unmodified font in
  `v2rayN.Desktop/Assets/Material3Fonts/OFL.txt`.

The reference image is design input, not a rendered app surface. Screenshots and
recordings for this feature must be taken from the actual app and labelled with
the platform and test conditions. Do not use real subscriptions or credentials in
captures. Native tray menus drawn by the operating system use its own styling.
