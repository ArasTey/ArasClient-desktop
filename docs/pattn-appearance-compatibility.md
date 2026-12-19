# Aras appearance on the compatible PattN backend

The local source is the preserved Aras work tree at 4e4b273. Its ten existing registered appearances remain the selectable set. Persisted Aras keys are unchanged, case-insensitive when read, and canonical when written. PattN's unrelated enum no longer supplies Aras presentation identifiers. PattN remains the owner of the on-disk string field, not a second preferences file.

| Display name | Original key → integrated key | Role and integration |
|---|---|---|
| iOS Glass | CrystalGlass → CrystalGlass | Default dark, hairlines and sky-blue interaction; existing glass groups and connection treatment |
| OLED Black | OledBlack → OledBlack | True-black and silver-pewter, own low-glow connection palette |
| Midnight Violet | MidnightViolet → MidnightViolet | Ink-violet and orchid controls, dark glass with the original bloom |
| Obsidian Slate | ObsidianSlate → ObsidianSlate | Blue-graphite glass hierarchy and glacial accent |
| Emerald Noir | EmeraldNoir → EmeraldNoir | Blackened fern field and jade controls |
| Crimson Noir | CrimsonNoir → CrimsonNoir | Red-ink glass and restrained rose actions |
| Pearl White | PureWhite → PureWhite | Light frosted porcelain with sapphire accent and darker ink |
| Warm Cream | WarmCream → WarmCream | Light travertine colors, bronze interaction, original warm glass |
| Soft Vanilla | SoftVanilla → SoftVanilla | Buttercream layers and fig-ink controls |
| Material 3 Expressive | material-3-expressive → material-3-expressive | Flat tonal elevation, semantic colors, new optical font, scoped motion and non-glass rendering |

The previously shared home/navigation architectures, custom skins, orb palettes, type and motion remain available; see the Aras source for exact geometry and selection. Shared subscription and support surfaces use the existing Aras panels, typography, switch templates, and semantic foreground/action styles. They follow the active appearance live without installing/removing global styles. Layout avoids a 600-pixel minimum width in the compact shell, with scrollable form content, pinned actions and wrapped labels.

Compatibility applies only when an imported preference does not contain a canonical Aras identifier. Existing display names are recognized. PattN's Light selects Pearl White; Aquatic selects Emerald Noir; Desert selects Warm Cream; Dusk selects Midnight Violet; NightSky selects Obsidian Slate. Dark, FollowSystem, blank and unknown strings fall back to iOS Glass (FollowSystem does not create a new active theme).

## New feature surface and contract

- **Subscription Update Workflow**: exposed near subscription actions, not as a separate Home module. Uses PattN's existing subscription list, options, command, and operation lifecycle. It stays open during work but may close without cancelling a background workflow, matching actual backend behavior. Editable fields are locked while busy. Removing invalid results requires explicit confirmation in the app. PattN owns validation, persistence, and progress/diagnostic notices. Empty and busy states are rendered from real ViewModel values.
- **PattN support**: non-transactional display of the project's original public support destinations and author link. Address fields are readable and copyable; no action sends money, fetches wallet data, or opens the author link unless clicked.
- **Aether / preset / advanced editor fields**: behind separate per-feature migration and security gates. No visual or behavior pass can be inferred from this inventory.
- **Existing routing/DNS, profiles and settings**: their view and native bindings remain part of the parity matrix; backend ownership and behavior are verified separately.

The exact registered appearance descriptors and AXAML assets can be compared statically. Native captures, live switching, reopen/persistence and compact vs wide appearance checks remain separate runtime evidence. Missing runtime coverage is not a passed test.
