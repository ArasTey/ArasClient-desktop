import { esc } from "./lib/dom.js";
import { icon } from "./lib/icons.js";
import { state, selectedServer } from "./store.js";
import { runtime } from "./runtime.js";
import { activeSpeedLabel } from "./screens/shared.js";

const TABS = [
  { id: "home", label: "Home", icon: "home" },
  { id: "configs", label: "Configs", icon: "configs" },
  { id: "settings", label: "Settings", icon: "settings" },
];

function currentTab() {
  return runtime.stack.length ? runtime.tab || "home" : runtime.tab || "home";
}

function tabsHtml() {
  const active = runtime.tab || "home";
  return `<div class="tabbar" role="tablist" aria-label="Main tabs">
    ${TABS.map(
      (t) => `<button type="button" class="tab ${active === t.id ? "is-active" : ""}" role="tab" aria-selected="${active === t.id}" data-action="nav-tab" data-tab="${t.id}">
        <span class="tab-ico">${icon(t.icon, 23)}</span>
        <span class="tab-label">${esc(t.label)}</span>
      </button>`
    ).join("")}
  </div>`;
}

function connectButtonState() {
  return runtime.connected ? "is-connected" : runtime.connecting ? "is-connecting" : "";
}

function legacyDock() {
  const prefs = state.prefs;
  const cls = connectButtonState();
  const label = runtime.connected ? "Tap To Disconnect" : runtime.connecting ? "Connecting…" : "Slide to Connect";
  const showSlider = prefs.legacySlider !== false;
  return `<footer class="dock dock-legacy ${showSlider ? "has-slider" : ""}">
    ${showSlider
      ? `<div class="legacy-connect-row">
          <button type="button" class="legacy-slider ${cls}" data-action="slider-connect" aria-pressed="${runtime.connected}" aria-label="${esc(label)}">
            <span class="slider-label">${esc(label)}</span>
            <span class="slider-knob" data-slider-knob aria-hidden="true">${runtime.connecting ? icon("spinner", 24, "spin") : icon("power", 24)}</span>
          </button>
          <span class="slider-latency" title="Active configuration latency">${esc(activeSpeedLabel())}</span>
        </div>`
      : ""}
    ${tabsHtml()}
  </footer>`;
}

function glassyDock() {
  const prefs = state.prefs;
  const tab = currentTab();
  const showFab = prefs.fabFixed !== false && (!prefs.fabOnlyHome || tab === "home");
  const cls = connectButtonState();
  const size = prefs.fabSize || "medium";
  const active = selectedServer();
  const activePinging = Boolean(active && runtime.pinging[active.id]);
  const fabLabel = runtime.connected ? "Disconnect" : runtime.connecting ? "Connecting" : "Connect";
  return `<footer class="dock dock-glassy ${showFab ? "has-fab" : ""}">
    ${showFab
      ? `<div class="glassy-float">
          <button type="button" class="fab size-${esc(size)} ${cls}" data-action="toggle-connect" aria-label="${esc(fabLabel)}" aria-pressed="${runtime.connected}">
            <span class="fab-ring"></span>
            <span class="fab-core">${runtime.connecting ? icon("spinner", size === "big" ? 48 : size === "small" ? 30 : 40, "spin") : icon("power", size === "big" ? 48 : size === "small" ? 30 : 40)}</span>
          </button>
          <button type="button" class="ping-pill ${activePinging ? "is-pinging" : ""}" data-action="ping-active" aria-label="Ping active configuration">
            ${activePinging ? icon("spinner", 16, "spin") : icon("pulse", 17)}
            <span>${activePinging ? "Pinging" : "Ping"}</span>
          </button>
        </div>`
      : ""}
    <div class="glass-tabbar">${tabsHtml()}</div>
  </footer>`;
}

export function renderDock() {
  return state.prefs.navStyle === "legacy" ? legacyDock() : glassyDock();
}

export function dockHeightClass() {
  const prefs = state.prefs;
  if (prefs.navStyle === "legacy") return prefs.legacySlider !== false ? "dock-tall" : "dock-short";
  const tab = currentTab();
  const showFab = prefs.fabFixed !== false && (!prefs.fabOnlyHome || tab === "home");
  return showFab ? "dock-tall" : "dock-short";
}
