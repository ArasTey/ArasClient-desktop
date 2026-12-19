# Source provenance
- Customized native presentation: local ArasClient branch revision
  `4e4b273285669a985da18222ba0e5d232fea035c`.
- Backend snapshot: [PattN my-releases](https://github.com/patterniha/PattN)
  revision `64f9d389751387a19582c21d9488caf6f066bac1`.
- Global hotkeys: upstream submodule e507a76804b3500f84c14aae89447b3f9ea2a8ea.
- Upstream central Avalonia, Skia and ReactiveUI pins are preserved. Packaged
  official cores are selected by verified Linux x64 identities rather than
  from any upstream derivative release. Retained code continues to observe
  PattN's owned core lifecycle and database, not the old Aras backend.

The original sources remain available for byte-level and native verification.
The derivative uses one executable, one ServiceLib, one config and profile store
and one core lifecycle. The branch does not run upstream automated publication
or stock dependency replacement pathways.
