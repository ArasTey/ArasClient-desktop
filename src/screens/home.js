import { esc, formatBytes } from "../lib/dom.js";
import { icon } from "../lib/icons.js";
import { switchControl, infoNote } from "../lib/components.js";
import { state, serversInGroup } from "../store.js";
import { APP_VERSION, PROTOCOLS } from "../data.js";
import { runtime } from "../runtime.js";
import { allGroupSections } from "./shared.js";

export function selectedServerInfo() {
  return state.servers.find((s) => s.selected) || null;
}

function heroOrb() {
  const cls = runtime.connected ? "is-connected" : runtime.connecting ? "is-connecting" : "";
  const size = state.prefs.fabSize || "medium";
  if (!state.prefs.fabFixed && state.prefs.navStyle === "glassy") {
    return `<button type="button" class="fab inline-fab size-${size} ${cls}" data-action="toggle-connect" aria-label="${runtime.connected ? "Disconnect" : runtime.connecting ? "Connecting" : "Connect"}">
      <span class="fab-ring"></span><span class="fab-core">${icon("power", size === "big" ? 40 : size === "small" ? 28 : 34)}</span>
    </button>`;
  }
  return `<div class="hero-orb ${cls}" aria-hidden="true">
    <span class="orb-ring"></span>
    <span class="orb-core">${runtime.connecting ? icon("spinner", 34, "spin") : icon("power", 34)}</span>
  </div>`;
}

function liveStats() {
  const selected = selectedServerInfo();
  const memMb = runtime.connected ? 38 + (Number(state.settings.memoryLimit) || 256) * 0.035 + Math.sin(Date.now() / 4000) * 2 : 0;
  const status = runtime.connected ? "Tunneled" : runtime.connecting ? "Connecting…" : "Disconnected";
  const stat = (ic, label, value, extra = "", live = "") => `<div class="stat-tile ${extra}">
    <span class="stat-label">${icon(ic, 14)} ${esc(label)}</span>
    <span class="stat-value" ${live ? `data-live="${live}"` : ""}>${esc(value)}</span>
  </div>`;
  return `<section class="card live-card" aria-label="Live connection status">
    <div class="card-head">
      <h2 class="card-title">${icon("activity", 17)} Live Status</h2>
      <span class="live-pill ${runtime.connected ? "is-on" : ""}"><span class="live-dot"></span>${runtime.connected ? "LIVE" : "IDLE"}</span>
    </div>
    <div class="stats-grid">
      ${stat("shield", "Status:", status, runtime.connected ? "stat-good" : "")}
      ${stat("arrowUp", "Upload:", formatBytes(runtime.session.upMb), "", "up")}
      ${stat("arrowDown", "Download:", formatBytes(runtime.session.downMb), "", "down")}
      ${stat("memory", "Memory Usage:", runtime.connected ? `${memMb.toFixed(1)} MB` : "0 MB", "", "mem")}
    </div>
    <div class="ip-row">
      <span class="ip-label">${icon("globe", 15)} Resolved IP</span>
      <span class="ip-value">${runtime.connected && runtime.resolvedIp ? `<span class="ip-flag">${esc(runtime.resolvedFlag || "🌐")}</span> ${esc(runtime.resolvedIp)}` : runtime.connecting ? "Resolving…" : "—"}</span>
    </div>
    ${runtime.connected && selected ? `<div class="live-foot"><span>${esc(selected.flag)} ${esc(selected.remark)}</span><span>${esc(PROTOCOLS[selected.protocol]?.label || selected.protocol)} · ${esc(selected.address)}:${esc(selected.port)}</span></div>` : ""}
  </section>`;
}

function togglesCard() {
  return `<section class="card toggle-card">
    <div class="setting-row">
      <span class="row-ico tile-cyan">${icon("bolt", 17)}</span>
      <div class="setting-copy">
        <div class="setting-title">Smart Connect</div>
        <p class="setting-desc">Uses up to 10 of your fastest configs and automatically switches to the one with the lowest ping.</p>
      </div>
      ${switchControl({ checked: state.settings.smartConnect, change: "settings.smartConnect", label: "Smart Connect" })}
    </div>
    <div class="setting-sub-row">
      <button type="button" class="pill-btn" data-action="open-auto-select">${icon("gauge", 15)} Auto Select!</button>
      <span class="mini-hint">${state.settings.smartConnect ? "Auto-picks the fastest eligible config on connect." : "Enable Smart Connect to use the fastest config automatically."}</span>
    </div>
    <div class="divider"></div>
    <div class="setting-row">
      <span class="row-ico tile-indigo">${icon("moon", 17)}</span>
      <div class="setting-copy">
        <div class="setting-title">Stop on sleep</div>
        <p class="setting-desc">improves battery usage</p>
      </div>
      ${switchControl({ checked: state.settings.stopOnSleep, change: "settings.stopOnSleep", label: "Stop on sleep" })}
    </div>
  </section>`;
}

export function renderHome() {
  const selected = selectedServerInfo();
  const groups = state.groups || [];
  const active = state.servers.find((s) => s.selected);
  const heroTitle = runtime.connected ? "Connected" : runtime.connecting ? "Connecting…" : "Disconnected!";
  const heroSub = active
    ? `${active.flag || "🌐"} ${active.remark} · ${PROTOCOLS[active.protocol]?.label || active.protocol}`
    : "No Config Selected!";
  const latency = active
    ? runtime.pinging[active.id]
      ? "Pinging…"
      : active.ping !== null && active.ping !== undefined
        ? `${active.ping} ms`
        : "Tap to ping!"
    : "No config";
  const announcementGroup = groups.find(
    (g) => g.type === "subscription" && g.announcement && !g.hiddenAnnouncement && state.settings.showAnnouncements && runtime.expandedGroups[g.id] === false
  );

  return `
    <div class="home-screen">
      <header class="home-head">
        <div class="brand">
          <img src="/assets/${state.prefs.appIcon === "pro" ? "icon-pro.png" : "icon-v2box.png"}" width="34" height="34" alt="" class="brand-icon">
          <div>
            <div class="brand-name">${esc("V2BOX")}</div>
            <div class="brand-sub">Premium network utility and client proxy</div>
          </div>
        </div>
        <button type="button" class="icon-btn surface" data-action="nav-tab" data-tab="configs" aria-label="Open configs">${icon("configs", 19)}</button>
      </header>

      ${announcementGroup ? `<div class="home-announce">${(() => {
        const g = announcementGroup;
        return `<div class="announce" role="note">
          <span class="announce-ico">${icon("bell", 17)}</span>
          <div class="announce-copy"><span class="announce-title">${esc(g.name)}</span><p>${esc(g.announcement)}</p></div>
          <button type="button" class="icon-btn tiny subtle" data-action="dismiss-announcement" data-id="${esc(g.id)}" aria-label="Hide announcement">${icon("x", 15)}</button>
        </div>`;
      })()}</div>` : ""}

      <section class="hero-card ${runtime.connected ? "is-connected" : ""} ${runtime.connecting ? "is-connecting" : ""}">
        <div class="hero-main">
          <div class="hero-copy">
            <span class="eyebrow">${icon("shield", 14)} ${runtime.connected ? "Secure tunnel active" : runtime.connecting ? "Negotiating tunnel" : "Tunnel idle"}</span>
            <h1 class="hero-title">${esc(heroTitle)}</h1>
            <p class="hero-sub">${esc(heroSub)}</p>
            <div class="hero-chips">
              <span class="hero-chip">${icon("activity", 13)} ${esc(latency)}</span>
              ${runtime.connected ? `<span class="hero-chip is-ip">${icon("globe", 13)} ${esc(runtime.resolvedIp)}</span>` : `<span class="hero-chip">${runtime.connectedAt ? "" : icon("clock", 13)} ${esc(active ? `${PROTOCOLS[active.protocol]?.label || ""} · ${active.port}` : "Select a config")}</span>`}
              ${runtime.connected && runtime.connectedAt ? `<span class="hero-chip">${icon("clock", 13)} <span id="hero-uptime" data-live="uptime">${formatUptime()}</span></span>` : ""}
            </div>
          </div>
          ${heroOrb()}
        </div>
        ${runtime.connecting ? `<div class="hero-progress"><span></span></div>` : ""}
      </section>

      ${liveStats()}
      ${togglesCard()}

      <div class="section-head home-servers-head">
        <div>
          <h2 class="section-title">Servers</h2>
          <p class="section-sub">Tap a server to select · tap its ping badge to test</p>
        </div>
        <div class="section-action">
          <button type="button" class="pill-btn" data-action="ping-all" ${runtime.pingAll ? "disabled" : ""}>${runtime.pingAll ? icon("spinner", 14, "spin") : icon("activity", 14)} ${runtime.pingAll ? "Pinging…" : "Ping All"}</button>
        </div>
      </div>

      ${state.servers.length
        ? allGroupSections({ context: "home" })
        : `<div class="card empty-card">
            <div class="empty-icon">${icon("server", 26)}</div>
            <h3>No configs yet</h3>
            <p>Import from clipboard, add a subscription, or build a manual config to start.</p>
            <div class="empty-actions">
              <button type="button" class="btn btn-primary btn-small" data-action="open-subscription">${icon("plus", 15)} Add Subscription</button>
              <button type="button" class="btn btn-secondary btn-small" data-action="open-manual">${icon("filePlus", 15)} Add manual config</button>
            </div>
          </div>`}

      ${infoNote("To reset a stuck connection: <strong>Settings → Reset → Reset Tunnel Configuration</strong>.", "info")}
    </div>
  `;
}

function formatUptime() {
  const sec = runtime.connectedAt ? Math.max(0, Math.floor((Date.now() - runtime.connectedAt) / 1000)) : 0;
  const h = Math.floor(sec / 3600);
  const m = Math.floor((sec % 3600) / 60);
  const s = sec % 60;
  return h > 0 ? `${h}:${String(m).padStart(2, "0")}:${String(s).padStart(2, "0")}` : `${String(m).padStart(2, "0")}:${String(s).padStart(2, "0")}`;
}
