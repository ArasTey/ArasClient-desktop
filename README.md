# V2BOX — Rust / Tauri desktop UI

A desktop rebuild of the V2BOX 10.2.2 interface using **Rust + Tauri 2** for the shell and plain ES modules + CSS for the UI (no framework, no bundler runtime).

This is the UI layer only: screens, sheets, dialogs, state and the interaction model. It does not ship a proxy core.

## Stack

| Layer | Technology |
| --- | --- |
| Shell / window | Rust, Tauri 2 |
| Frontend | Vanilla ES modules (`src/`) |
| Styling | Hand-written CSS with light/dark tokens |
| Build | Vite 8 |
| Icons / QR | `qrcode-generator`, `jsqr` |

## Layout

```
index.html            app shell, dialogs, toast region, hidden file inputs
src/
  main.js             bootstrap and routing
  shell.js            titlebar, nav, page frame
  screens/            home, configs, settings, editors
  sheets/             bottom sheets and modals
  lib/                utilities (qr, files, formatting)
  state.js store.js   app state and persistence
  styles.css          design tokens + components
src-tauri/            Tauri 2 app (Rust)
public/assets/        app icons and images
```

## Development

```bash
npm install
npm run dev        # Vite on http://127.0.0.1:1420
npm run tauri dev  # desktop window
```

## Build

```bash
npm run build      # frontend -> dist/
npm run tauri build  # macOS bundle -> src-tauri/target/release/bundle/macos/V2BOX.app
```

## Requirements

- Node.js 20+
- Rust stable
- macOS (bundle target is `.app`; adjust `bundle.targets` in `src-tauri/tauri.conf.json` for other platforms)
