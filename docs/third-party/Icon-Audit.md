# Desktop icon audit

Scope: AXAML, C# generated desktop content, local resource dictionaries and
service-supplied text used by the desktop. Checked literal display symbols,
XAML Unicode entities, icon-font placeholders, settings chips, palette
selection, copy completion, proxy/routing selection, subscription actions,
status notifications, configuration contexts and application branding.

| Surface | Result |
|---|---|
| Material Settings / selected category / Confirm | Cached semantic Rounded check and category icons with inherited foreground. Explicit accessibility names preserve the text. |
| Material Color Studio | Vector Apply and selected swatch; the indicator's slot is reserved so selection does not move the label. Invalid input keeps Apply disabled. |
| Proxy mode and routing choices | Native radio state replaces the checkmark and four-space text prefixes. Proxy checks are projected from the connection snapshot, including after a rejected mode change. Routing names are shown without appended or stripped bytes. |
| Subscription menu and routing management | Semantic refresh, import, and settings vector assets; commands and labels unchanged. |
| App notice | Severity uses cached semantic information/success/warning/error shapes; no font glyph dependency. Existing color/close contrast, motion, spoken live status and dismissal are retained. |
| About/support copy | Copy and localized Copied text with a vector check; the clipboard action is unchanged. |
| Existing navigation, country vectors, configuration management, tray and application logo | Preserved; the original ArasClient assets are not replaced. |

Deliberately preserved: user-provided remarks and emoji, the country flag emoji
recognizer and exact source labels, grouping rules and translations, directional
marks used for traffic data, and protocol punctuation. A generic log message or
network string is not sanitized as though it were decorative application UI.
This pass changes desktop presentation only, not shared protocol or Windows UI.
