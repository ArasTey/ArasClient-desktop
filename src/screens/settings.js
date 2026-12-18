import { esc, formatDate, formatDateTime } from "../lib/dom.js";
import { icon } from "../lib/icons.js";
import { iconTile, switchControl, segmented, infoNote, emptyState } from "../lib/components.js";
import { state, selectedServer, activeDns } from "../store.js";
import { APP_VERSION, PROTOCOLS, PROTOCOL_SCHEMES, createDefaultSettings } from "../data.js";
import { runtime } from "../runtime.js";
import { hwid, ensureStateShape } from "../ops.js";
import { topBar } from "./shared.js";

export const XRAY_VERSION = "25.10.15";

function subScreen(title, body, opts = {}) {
  return `<div class="sub-screen">${topBar(title, opts)}${body}</div>`;
}

export function toggleRow({ iconName, tone = "cyan", title, desc = "", checked, change, disabled = false, badge = "", note = "" }) {
  return `<div class="setting-row ${disabled ? "is-muted" : ""}">
    <span class="row-ico tile-${esc(tone)}">${icon(iconName, 17)}</span>
    <div class="setting-copy">
      <div class="setting-title">${esc(title)} ${badge ? `<span class="chip chip-type">${esc(badge)}</span>` : ""}</div>
      ${desc ? `<p class="setting-desc">${esc(desc)}</p>` : ""}
      ${note ? `<p class="field-foot">${icon("info", 13)} ${esc(note)}</p>` : ""}
    </div>
    ${switchControl({ checked, change, label: title, disabled })}
  </div>`;
}

export function navRow({ iconName, tone = "cyan", title, subtitle = "", screen = "", action = "", target = "", trailing = "", danger = false }) {
  const attrs = action ? `data-action="${esc(action)}"${target ? ` data-target="${esc(target)}"` : ""}` : `data-action="nav-open" data-screen="${esc(screen)}"`;
  return `<button type="button" class="nav-row ${danger ? "is-danger" : ""}" ${attrs}>
    ${iconTile(iconName, tone, 17)}
    <span class="nav-row-copy">
      <span class="nav-row-title">${esc(title)}</span>
      ${subtitle ? `<span class="nav-row-sub">${esc(subtitle)}</span>` : ""}
    </span>
    <span class="nav-row-trail">${trailing}<span class="row-chevron">${icon("chevronRight", 17)}</span></span>
  </button>`;
}

function cardList(inner) {
  return `<div class="card list-card">${inner}</div>`;
}

function groupLabel(text) {
  return `<h2 class="group-label">${esc(text)}</h2>`;
}

function versionRow(label, value) {
  return `<div class="kv-row"><span>${esc(label)}</span><span class="kv-value">${esc(value)}</span></div>`;
}

export function activeIconSrc() {
  return state.prefs.appIcon === "pro" ? "/assets/icon-pro.png" : "/assets/icon-v2box.png";
}

/* ---------------------------------- root ---------------------------------- */

export function renderSettings() {
  return `
    <div class="settings-screen">
      <header class="tab-head">
        <div>
          <h1 class="page-title">Settings</h1>
          <p class="page-sub">V2BOX ${esc(APP_VERSION)} · UI-only build</p>
        </div>
        <button type="button" class="icon-btn surface" data-action="open-about" aria-label="About">${icon("info", 19)}</button>
      </header>

      <button type="button" class="device-card" data-action="nav-open" data-screen="device">
        <img src="${activeIconSrc()}" width="58" height="58" alt="" class="device-icon">
        <span class="device-copy">
          <span class="device-name">V2Box</span>
          <span class="device-tag">Premium network utility and client proxy</span>
          <span class="device-meta">${icon("id", 12)} ${esc(hwid())}</span>
        </span>
        <span class="row-chevron">${icon("chevronRight", 18)}</span>
      </button>

      ${groupLabel("General")}
      ${cardList([
        navRow({ iconName: "palette", tone: "cyan", title: "Appearance", subtitle: "Theme, navigation style, app icon", screen: "appearance" }),
        navRow({ iconName: "id", tone: "indigo", title: "Device", subtitle: "Device ID (HWID), User-Agent, public key", screen: "device" }),
        navRow({ iconName: "bell", tone: "amber", title: "Subscription Settings", subtitle: "Announcements and HWID header", screen: "subscription" }),
        navRow({ iconName: "shield", tone: "green", title: "Tunnel Settings", subtitle: "Routing, Kill Switch, TUN, connection features", screen: "tunnel" }),
        navRow({ iconName: "clockFast", tone: "purple", title: "On Demand", subtitle: "Configure automatic connection rules", screen: "ondemand", trailing: `<span class="chip chip-type">${state.settings.onDemand ? "On" : "Off"}</span>` }),
        navRow({ iconName: "gauge", tone: "pink", title: "Speed Test Settings", subtitle: "Timeout, endpoint, method", screen: "speedtest" }),
        navRow({ iconName: "router", tone: "cyan", title: "Proxy Share Settings", subtitle: "Select interface and share proxy on LAN", screen: "proxyshare" }),
        navRow({ iconName: "cloudUp", tone: "indigo", title: "iCloud Backup", subtitle: "Backup and restore app configurations", screen: "icloud", trailing: `<span class="chip chip-type">${state.backups.length}</span>` }),
      ].join(""))}

      ${groupLabel("Network & Core")}
      ${cardList([
        navRow({ iconName: "dns", tone: "cyan", title: "DNS Settings", subtitle: `Default DNS: ${activeDns().name} · FakeDNS ${state.settings.dns.fakeDns ? "on" : "off"}`, screen: "dns" }),
        navRow({ iconName: "route", tone: "green", title: "Routing", subtitle: `${state.settings.routing.rules.length} rules · ${state.settings.routing.enabled ? "Enabled" : "Disabled"}`, screen: "routing" }),
        navRow({ iconName: "terminal", tone: "amber", title: "Logs", subtitle: `Log level: ${state.settings.logLevel}`, screen: "logs" }),
        navRow({ iconName: "chart", tone: "purple", title: "Diagnostics", subtitle: "Network, DNS, proxy, routing table, crash logs", screen: "diagnostics" }),
      ].join(""))}

      ${groupLabel("Advanced")}
      ${cardList([
        navRow({ iconName: "sliders", tone: "indigo", title: "Advanced Settings", subtitle: "Mux, XUDP, XHTTP, memory, links", screen: "advanced" }),
        navRow({ iconName: "link", tone: "cyan", title: "URL Schemes", subtitle: "Protocol schemes, query parameters, integrations", screen: "urlschemes" }),
        navRow({ iconName: "refresh", tone: "amber", title: "Reset", subtitle: "Tunnel configuration, settings, app data", screen: "reset" }),
        navRow({ iconName: "info", tone: "pink", title: "About", subtitle: "App Version, Xray Version, legal links", screen: "about" }),
      ].join(""))}

      <p class="settings-footnote">All state is stored locally on this device. This build contains no VPN engine, tunnel, or network logic.</p>
    </div>
  `;
}

/* -------------------------------- appearance ------------------------------- */

export function renderAppearance() {
  const prefs = state.prefs;
  const themeOptions = [["system", "System Default"], ["light", "Light Mode"], ["dark", "Dark Mode"]];
  const sizeOptions = [["small", "Small"], ["medium", "Medium"], ["big", "Large"]];
  const body = `
    ${groupLabel("Theme")}
    <div class="card pad-card">
      ${segmented({ name: "theme", options: themeOptions, value: prefs.theme, change: "prefs.theme", label: "Theme" })}
      <p class="field-hint">System Default follows the appearance of your device.</p>
    </div>

    ${groupLabel("Navigation Style")}
    <div class="style-grid">
      ${["legacy", "glassy"].map((style) => `<button type="button" class="style-card ${prefs.navStyle === style ? "is-selected" : ""}" data-action="set-pref" data-key="navStyle" data-value="${style}" aria-pressed="${prefs.navStyle === style}">
        <span class="style-art"><img src="/assets/layout-${style}.png" width="1314" height="700" alt="${style === "legacy" ? "Legacy" : "Glassy"} navigation layout preview" loading="lazy"></span>
        <span class="style-copy"><span class="style-name">${style === "legacy" ? "Legacy" : "Glassy"} ${prefs.navStyle === style ? `<span class="style-check">${icon("check", 13)}</span>` : ""}</span><span class="style-desc">${style === "legacy" ? "Connection slider and a classic three-tab bar." : "Floating power button and a compact glass tab bar."}</span></span>
      </button>`).join("")}
    </div>

    ${groupLabel("Legacy")}
    ${cardList(toggleRow({ iconName: "sliders", tone: "green", title: "Legacy Connection Slider", desc: "Tab Bar & Connection", checked: prefs.legacySlider, change: "prefs.legacySlider" }))}

    ${groupLabel("App Icon")}
    <div class="icon-grid">
      <button type="button" class="icon-choice ${prefs.appIcon !== "pro" ? "is-selected" : ""}" data-action="set-app-icon" data-icon="v2box" aria-pressed="${prefs.appIcon !== "pro"}">
        <img src="/assets/icon-v2box.png" width="62" height="62" alt="V2Box icon">
        <span>V2Box</span>${prefs.appIcon !== "pro" ? `<span class="icon-check">${icon("check", 12)}</span>` : ""}
      </button>
      <button type="button" class="icon-choice ${prefs.appIcon === "pro" ? "is-selected" : ""}" data-action="set-app-icon" data-icon="pro" aria-pressed="${prefs.appIcon === "pro"}">
        <img src="/assets/icon-pro.png" width="62" height="62" alt="V2Box Pro icon">
        <span>V2Box Pro</span>${prefs.appIcon === "pro" ? `<span class="icon-check">${icon("check", 12)}</span>` : ""}
      </button>
    </div>

    ${groupLabel("Connection Button")}
    <div class="card pad-card">
      <label class="field-label">Connection Button Size</label>
      ${segmented({ name: "fabSize", options: sizeOptions, value: prefs.fabSize, change: "prefs.fabSize", label: "Connection Button Size" })}
      <p class="field-hint">Used by the floating Glassy power button.</p>
    </div>
    ${cardList([
      toggleRow({ iconName: "pin", tone: "cyan", title: "Fixed Button Position", desc: "Keep the connect button floating above the tab bar instead of inside the Home hero.", checked: prefs.fabFixed, change: "prefs.fabFixed" }),
      `<div class="divider"></div>`,
      toggleRow({ iconName: "home", tone: "indigo", title: "Show only in Home Tab", desc: "Hide the floating connection button on Configs and Settings.", checked: prefs.fabOnlyHome, change: "prefs.fabOnlyHome", disabled: !prefs.fabFixed }),
    ].join(""))}

    <button type="button" class="btn btn-secondary btn-block btn-danger-soft" data-action="reset-appearance">${icon("refresh", 16)} Reset Appearance Settings</button>
    ${infoNote("Every change applies immediately and is saved locally.", "info")}
  `;
  return subScreen("Appearance", body);
}

/* --------------------------------- advanced -------------------------------- */

export function renderAdvanced() {
  const s = state.settings;
  const xhttpOptions = [["none", "None"], ["normal", "Normal"], ["aggressive", "Aggressive"]];
  const body = `
    <div class="hero-mini">
      <img src="${activeIconSrc()}" width="52" height="52" alt="" class="mini-icon">
      <div>
        <h2 class="hero-mini-title">Premium network utility and client proxy</h2>
        <p class="hero-mini-sub">V2BOX ${esc(APP_VERSION)} · Xray Core ${esc(XRAY_VERSION)}</p>
      </div>
    </div>

    ${groupLabel("Core Options")}
    ${cardList([
      toggleRow({ iconName: "layers", tone: "cyan", title: "Mux TCP Connections", desc: "When multiplexing (Mux) is enabled, Xray uses less memory.", checked: s.mux, change: "settings.mux" }),
      `<div class="divider"></div>`,
      toggleRow({ iconName: "bolt", tone: "amber", title: "XUDP TCP Connections", desc: "For better stability, it is recommended to enable this on iOS 15 and lower.", checked: s.xudp, change: "settings.xudp" }),
    ].join(""))}

    <div class="card pad-card">
      <label class="field-label">XHTTP Optimization</label>
      ${segmented({ name: "xhttpOptimization", options: xhttpOptions, value: s.xhttpOptimization, change: "settings.xhttpOptimization", label: "XHTTP Optimization" })}
      <p class="field-hint">${state.settings.xhttpOptimization === "none" ? "No XHTTP optimization is applied." : "This option may cause network instability but improves memory usage."}</p>
    </div>

    ${cardList(toggleRow({ iconName: "globe", tone: "green", title: "Prefer IPv6", desc: "Prefer IPv6 routes when both IPv4 and IPv6 are available for a destination.", checked: s.preferIpv6, change: "settings.preferIpv6" }))}

    <div class="card pad-card">
      <div class="field-head-row">
        <label class="field-label" for="memory-limit">Memory Limit</label>
        <span class="value-badge" id="memory-limit-value">current value : ${esc(s.memoryLimit)} MB</span>
      </div>
      <input id="memory-limit" class="range" type="range" min="64" max="1024" step="64" value="${esc(s.memoryLimit)}" data-change="settings.memoryLimit" data-type="number" data-range-display="memory-limit-value" data-range-prefix="current value : " data-range-suffix=" MB" aria-label="Memory Limit">
      <div class="range-scale"><span>64 MB</span><span>512 MB</span><span>1024 MB</span></div>
      <p class="field-hint">If V2Box stops frequently, set the memory limit to a lower value.</p>
    </div>

    ${infoNote("Above options may cause a slower connection speed. Reconnect the VPN to apply changes.", "warning", "warn")}

    ${groupLabel("Shortcuts")}
    ${cardList([
      navRow({ iconName: "dns", tone: "cyan", title: "DNS Settings", screen: "dns" }),
      navRow({ iconName: "route", tone: "green", title: "Routing", screen: "routing" }),
      navRow({ iconName: "gauge", tone: "pink", title: "Speed Test Settings", screen: "speedtest" }),
      navRow({ iconName: "bell", tone: "amber", title: "Subscription Settings", screen: "subscription" }),
      navRow({ iconName: "router", tone: "cyan", title: "Proxy Share Settings", screen: "proxyshare" }),
      navRow({ iconName: "clockFast", tone: "purple", title: "On Demand", screen: "ondemand" }),
      navRow({ iconName: "shield", tone: "green", title: "Tunnel Settings", screen: "tunnel" }),
      navRow({ iconName: "chart", tone: "purple", title: "Diagnostics", screen: "diagnostics" }),
      navRow({ iconName: "cloudUp", tone: "indigo", title: "iCloud Backup", screen: "icloud" }),
      navRow({ iconName: "palette", tone: "cyan", title: "Appearance", screen: "appearance" }),
      navRow({ iconName: "refresh", tone: "amber", title: "Reset VPN Config", action: "reset-tunnel" }),
    ].join(""))}

    ${groupLabel("Version & Links")}
    ${cardList([
      versionRow("Xray Core Version", XRAY_VERSION),
      versionRow("App Version", APP_VERSION),
    ].join(""))}
    ${cardList([
      navRow({ iconName: "success", tone: "amber", title: "Rate V2Box", action: "open-doc", target: "rate" }),
      navRow({ iconName: "lock", tone: "green", title: "Privacy Policy", action: "open-doc", target: "privacy" }),
      navRow({ iconName: "fileImport", tone: "cyan", title: "Terms of Use", action: "open-doc", target: "terms" }),
      navRow({ iconName: "external", tone: "indigo", title: "Telegram Community", action: "open-doc", target: "telegram" }),
    ].join(""))}
  `;
  return subScreen("Advanced Settings", body);
}

/* ---------------------------------- device --------------------------------- */

export function renderDevice() {
  const dev = state.device || {};
  const body = `
    ${groupLabel("Device ID (HWID)")}
    <div class="card pad-card">
      <div class="mono-box">${esc(dev.hwid || hwid())}</div>
      <div class="btn-row">
        <button type="button" class="btn btn-secondary btn-small" data-action="copy-text" data-value="${esc(dev.hwid || hwid())}" data-toast="Copied!">${icon("copy", 15)} Copy</button>
        <span class="field-hint inline">Sent as <code>X-HWID</code> when requesting subscriptions.</span>
      </div>
    </div>

    ${groupLabel("User-Agent")}
    <div class="card pad-card">
      <label class="field-label" for="ua-input">User Agent to update the subscriptions.</label>
      <input id="ua-input" class="input mono" type="text" value="${esc(dev.userAgent || "")}" data-change="device.userAgent" placeholder="V2Box/10.2.2" autocomplete="off" spellcheck="false">
      <div class="btn-row">
        <button type="button" class="btn btn-secondary btn-small" data-action="reset-user-agent">${icon("refresh", 15)} Reset User-Agent</button>
      </div>
      ${infoNote("User Agent to update the subscriptions.", "info")}
    </div>

    ${groupLabel("Public key")}
    <div class="card pad-card">
      <div class="mono-box mono-break">${esc(dev.publicKey || "")}</div>
      <div class="btn-row">
        <button type="button" class="btn btn-secondary btn-small" data-action="copy-text" data-value="${esc(dev.publicKey || "")}" data-toast="Copied!">${icon("copy", 15)} Copy</button>
        <button type="button" class="btn btn-soft btn-small" data-action="open-doc" data-target="publickey">${icon("fileImport", 15)} Docs</button>
      </div>
      ${infoNote("Sellers use this key to make files only this device can open.", "key")}
    </div>
  `;
  return subScreen("Device", body);
}

/* ---------------------------------- tunnel --------------------------------- */

export function renderTunnel() {
  const s = state.settings;
  const ks = Boolean(s.killSwitch);
  const body = `
    ${groupLabel("Tunnel")}
    ${cardList([
      toggleRow({ iconName: "route", tone: "cyan", title: "Enforce Routes", desc: "If YES, route rules for this tunnel will take precedence over any locally-defined routes. The default is NO.", checked: s.enforceRoutes, change: "settings.enforceRoutes", note: ks ? "iOS ignores this while the Kill Switch is on." : "" }),
      `<div class="divider"></div>`,
      toggleRow({ iconName: "globe", tone: "indigo", title: "Include All Networks", desc: "If YES, all network traffic is routed through the tunnel, with some exclusions.", checked: ks ? true : s.includeAllNetworks, change: "settings.includeAllNetworks", disabled: ks, note: ks ? "Always on while the Kill Switch is on." : "" }),
      `<div class="divider"></div>`,
      toggleRow({ iconName: "home", tone: "green", title: "Include Local Networks", desc: "If YES, all traffic destined for local networks will be included from the tunnel.", checked: s.includeLocalNetworks, change: "settings.includeLocalNetworks" }),
      `<div class="divider"></div>`,
      toggleRow({ iconName: "bell", tone: "amber", title: "Include APNs", desc: "If YES, the network traffic for the Apple Push Notification service (APNs) will be included from the tunnel.", checked: s.includeAPNs, change: "settings.includeAPNs" }),
      `<div class="divider"></div>`,
      toggleRow({ iconName: "wifi", tone: "cyan", title: "Include Cellular Services", desc: "If YES, The internet-routable network traffic for cellular services (VoLTE, Wi-Fi Calling, IMS, MMS, Visual Voicemail, etc.) will be included from the tunnel.", checked: s.includeCellularServices, change: "settings.includeCellularServices" }),
    ].join(""))}

    ${groupLabel("Kill Switch")}
    ${cardList(toggleRow({ iconName: "shield", tone: "green", title: "Kill Switch", desc: "Blocks internet traffic if the VPN drops unexpectedly, and reconnects it automatically. Disconnecting in the app or in iOS Settings turns the protection off. Reconnect the VPN to apply changes.", checked: s.killSwitch, change: "settings.killSwitch" }))}
    ${ks ? infoNote("Some Apple services may still bypass the VPN. Direct TCP and ICMP speed tests, WiFi + Cellular and LAN Sharing may not work as expected. On Demand rules that disconnect or ignore a network still apply on that network. If you have no internet after updating the app, turn the VPN off in iOS Settings. Unless Prefer IPv6 is on, IPv6 traffic is blocked, so IPv6-only sites may not load.", "warning", "warn") : ""}
    ${ks ? infoNote("On this iOS version, MMS, Wi-Fi Calling and push notifications may stop working while the Kill Switch is on. iOS 16.4 or later is recommended.", "warning", "warn") : ""}

    ${groupLabel("Connection Features")}
    ${cardList([
      toggleRow({ iconName: "cpu", tone: "cyan", title: "Use Xray TUN", desc: "When enabled, Xray will handle the TUN interface.", checked: s.useXrayTun, change: "settings.useXrayTun" }),
      `<div class="divider"></div>`,
      toggleRow({ iconName: "refresh", tone: "green", title: "Persist Tunnel", desc: "Reload configuration in-place when switching configs without resetting the VPN connection", checked: s.persistTunnel, change: "settings.persistTunnel" }),
      `<div class="divider"></div>`,
      toggleRow({ iconName: "moon", tone: "indigo", title: "Stop on sleep", desc: "Stops traffic when Device goes to sleep. Reactivate automatically", checked: s.stopOnSleep, change: "settings.stopOnSleep" }),
      `<div class="divider"></div>`,
      toggleRow({ iconName: "clockFast", tone: "purple", title: "On Demand", desc: "If Enabled, VPN stops only from app (On Demand)", checked: s.onDemand, change: "settings.onDemand" }),
      `<div class="divider"></div>`,
      toggleRow({ iconName: "bolt", tone: "amber", title: "Smart Connect", desc: "Uses up to 10 of your fastest configs and automatically switches to the one with the lowest ping.", checked: s.smartConnect, change: "settings.smartConnect" }),
      `<div class="divider"></div>`,
      toggleRow({ iconName: "globe", tone: "pink", title: "Prefer IPv6", desc: "Prefer IPv6 routes when both IPv4 and IPv6 are available for a destination.", checked: s.preferIpv6, change: "settings.preferIpv6" }),
    ].join(""))}
    ${infoNote("Reconnect the VPN to apply changes to tunnel options.", "info")}
  `;
  return subScreen("Tunnel Settings", body);
}

/* --------------------------------- on demand -------------------------------- */

export function renderOnDemand() {
  const s = state.settings;
  const rules = s.onDemandRules || [];
  const actionLabel = { connect: "Connect", disconnect: "Disconnect", ignore: "Ignore" };
  const networkLabel = { any: "Any", wifi: "Wi-Fi", cellular: "Cellular" };
  const actionTone = { connect: "good", disconnect: "bad", ignore: "neutral" };
  const body = `
    ${cardList(toggleRow({ iconName: "clockFast", tone: "purple", title: "On Demand", desc: "Automatically start, stop, or ignore the VPN tunnel based on the active network.", checked: s.onDemand, change: "settings.onDemand" }))}

    <div class="section-head">
      <div><h2 class="section-title">Rules</h2><p class="section-sub">${rules.length ? `${rules.length} configured · evaluated top to bottom` : "No rules configured"}</p></div>
      <div class="section-action"><button type="button" class="btn btn-primary btn-small" data-action="ondemand-add">${icon("plus", 15)} Add Rule</button></div>
    </div>

    ${rules.length
      ? `<div class="rule-list">${rules.map((rule, index) => `<div class="rule-card">
          <div class="rule-order">${index + 1}</div>
          <div class="rule-main">
            <div class="rule-title"><span class="chip chip-${actionTone[rule.action]}">${esc(actionLabel[rule.action] || rule.action)}</span><span class="rule-net">${esc(networkLabel[rule.network] || rule.network)}</span></div>
            <div class="rule-sub">${rule.network === "wifi" ? (rule.ssids?.length ? `SSIDs: ${esc(rule.ssids.join(", "))}` : "Any Wi-Fi network") : "Matches any active network of this type"}</div>
          </div>
          <div class="rule-actions">
            <button type="button" class="icon-btn tiny subtle" data-action="ondemand-move-up" data-id="${esc(rule.id)}" ${index === 0 ? "disabled" : ""} aria-label="Move rule up">${icon("chevronUp", 16)}</button>
            <button type="button" class="icon-btn tiny subtle" data-action="ondemand-move-down" data-id="${esc(rule.id)}" ${index === rules.length - 1 ? "disabled" : ""} aria-label="Move rule down">${icon("chevronDown", 16)}</button>
            <button type="button" class="icon-btn tiny subtle" data-action="ondemand-edit" data-id="${esc(rule.id)}" aria-label="Edit rule">${icon("pencil", 15)}</button>
            <button type="button" class="icon-btn tiny subtle danger" data-action="ondemand-delete" data-id="${esc(rule.id)}" aria-label="Delete rule">${icon("trash", 15)}</button>
          </div>
        </div>`).join("")}</div>`
      : `<div class="card">${emptyState({ iconName: "clockFast", title: "No rules yet", text: "No rules configured. VPN will connect on any network by default.", action: `<button type="button" class="btn btn-primary btn-small" data-action="ondemand-add">${icon("plus", 15)} Add Rule</button>` })}</div>`}

    <div class="card pad-card explainer">
      <h3>${icon("info", 16)} How On-Demand Works</h3>
      <p>On-Demand allows iOS to automatically start, stop, or ignore the VPN tunnel based on the active network connection.</p>
      <ul class="explain-list">
        <li><strong>Connect</strong>: Triggers the VPN to connect automatically.</li>
        <li><strong>Disconnect</strong>: Automatically stops the VPN.</li>
        <li><strong>Ignore</strong>: Keeps the current VPN state unchanged.</li>
      </ul>
      <p class="field-hint">Rules are evaluated sequentially from top to bottom. The first rule matching the active network (Wi-Fi/Cellular/Any) will be applied. Drag to reorder them.</p>
    </div>
  `;
  return subScreen("On Demand Settings", body);
}

/* ------------------------------- subscription ------------------------------- */

export function renderSubscription() {
  const s = state.settings;
  const subGroups = state.groups.filter((g) => g.type === "subscription");
  const body = `
    ${cardList([
      toggleRow({ iconName: "bell", tone: "amber", title: "Show Announcements", desc: "Display the announcement message provided by subscription providers at the top of config groups.", checked: s.showAnnouncements, change: "settings.showAnnouncements" }),
    ].join(""))}
    ${cardList([
      toggleRow({ iconName: "id", tone: "cyan", title: "Send HWID", desc: "If enabled, V2Box will send X-HWID when requesting subscriptions.", checked: s.sendHwid, change: "settings.sendHwid" }),
    ].join(""))}
    ${infoNote("Subscription providers can show announcements and bind subscriptions to your device using X-HWID. Locked subscriptions cannot be edited or shared.", "info")}

    ${groupLabel("Your Subscriptions")}
    ${subGroups.length
      ? cardList(subGroups.map((g) => navRow({
          iconName: g.locked ? "lock" : "cloud",
          tone: g.locked ? "amber" : "cyan",
          title: g.name,
          subtitle: `${g.locked ? "Locked subscription" : g.autoUpdate ? "Auto Update on" : "Manual update"} · ${state.servers.filter((x) => x.groupId === g.id).length} configs`,
          action: "open-sub-edit",
          target: g.id,
        })).join(""))
      : emptyState({ iconName: "cloud", title: "No subscriptions", text: "Add a Clash or v2rayN subscription link from the Configs tab.", action: `<button type="button" class="btn btn-primary btn-small" data-action="open-subscription">${icon("plus", 15)} Add Subscription</button>` })}
  `;
  return subScreen("Subscription Settings", body);
}

/* --------------------------------- speedtest -------------------------------- */

export function renderSpeedTest() {
  const st = state.settings.speedTest;
  const methods = [["connection", "Connection"], ["tcp", "TCP"], ["icmp", "ICMP"]];
  const descriptions = {
    connection: "Tests the full HTTP roundtrip latency through the proxy core to the selected endpoint.",
    tcp: "Performs a direct, non-proxied TCP handshake to the remote server port.",
    icmp: "Performs a direct, non-proxied ICMP echo request (ping) to the remote server address.",
  };
  const body = `
    ${groupLabel("Test Parameters")}
    <div class="card pad-card form-stack">
      <div class="field">
        <label class="field-label" for="st-timeout">Timeout</label>
        <div class="input-with-suffix">
          <input id="st-timeout" class="input" type="number" min="1" max="120" step="1" value="${esc(st.timeout)}" data-change="settings.speedTest.timeout" data-type="number" inputmode="numeric">
          <span class="input-suffix">Seconds</span>
        </div>
      </div>
      <div class="field">
        <label class="field-label" for="st-endpoint">Endpoint</label>
        <input id="st-endpoint" class="input mono" type="text" value="${esc(st.endpoint)}" data-change="settings.speedTest.endpoint" placeholder="speed.cloudflare.com" autocomplete="off" spellcheck="false">
        <p class="field-hint">Hostname or URL used for connection latency tests.</p>
      </div>
      <div class="field">
        <label class="field-label" for="st-concurrency">Concurrent Connections</label>
        <select id="st-concurrency" class="input select" data-change="settings.speedTest.concurrency" data-type="number">
          ${[1, 2, 4, 8, 16].map((n) => `<option value="${n}" ${Number(st.concurrency) === n ? "selected" : ""}>${n} ${n === 1 ? "connection" : "connections"}</option>`).join("")}
        </select>
      </div>
    </div>

    ${groupLabel("Test Method")}
    <div class="card pad-card">
      ${segmented({ name: "speedMethod", options: methods, value: st.method, change: "settings.speedTest.method", label: "Test Method" })}
      <p class="field-hint method-desc">${icon(st.method === "connection" ? "shield" : st.method === "tcp" ? "server" : "activity", 14)} ${esc(descriptions[st.method] || descriptions.connection)}</p>
    </div>

    <div class="card list-card">
      ${[["connection", "Connection"], ["tcp", "TCP"], ["icmp", "ICMP"]].map(([key, label]) => `<div class="method-row ${st.method === key ? "is-active" : ""}">
        <span class="method-check">${st.method === key ? icon("check", 12) : ""}</span>
        <div><div class="method-name">${label}</div><p class="method-desc">${esc(descriptions[key])}</p></div>
      </div>`).join("")}
    </div>
    ${infoNote("Direct TCP and ICMP tests bypass the proxy and can be affected by the Kill Switch.", "info")}
  `;
  return subScreen("Speed Test Settings", body);
}

/* -------------------------------- proxyshare -------------------------------- */

export function renderProxyShare() {
  const s = state.settings;
  const auto = s.combineMode === "auto";
  const wifi = Number(s.wifiRatio) || 60;
  const cell = 100 - wifi;
  const interfaces = [["en0", "Wi-Fi (en0)"], ["en1", "Ethernet (en1)"], ["pdp_ip0", "Cellular (pdp_ip0)"], ["utun3", "Tunnel (utun3)"], ["awdl0", "Peer Link (awdl0)"]];
  const body = `
    ${groupLabel("LAN Proxy Sharing")}
    <div class="card pad-card form-stack">
      <div class="field">
        <label class="field-label" for="proxy-iface">Select Interface</label>
        <select id="proxy-iface" class="input select" data-change="settings.proxyInterface">
          ${interfaces.map(([val, label]) => `<option value="${val}" ${s.proxyInterface === val ? "selected" : ""}>${esc(label)}</option>`).join("")}
        </select>
        <p class="field-hint">Select interface and share proxy on LAN.</p>
      </div>
    </div>
    ${cardList([
      toggleRow({ iconName: "wifi", tone: "cyan", title: "LAN Sharing", desc: "Allow other devices on the same local network to reach the sharing interface.", checked: s.lanSharing, change: "settings.lanSharing" }),
      `<div class="divider"></div>`,
      toggleRow({ iconName: "share", tone: "green", title: "Share SOCKS5 & HTTP Proxy", desc: "Expose local SOCKS5 and HTTP proxy listeners for other devices.", checked: s.shareProxy, change: "settings.shareProxy" }),
    ].join(""))}

    <div class="proxy-grid ${s.shareProxy || s.lanSharing ? "is-on" : ""}">
      <div class="proxy-card">
        <div class="proxy-head"><span class="tile tile-cyan">${icon("server", 17)}</span><span class="proxy-name">SOCKS5</span><span class="proxy-port-badge">${esc(s.socksPort)}</span></div>
        <p class="proxy-desc">Share VPN with other devices via SOCKS5 proxy protocol. Make sure the other device is connected to the same WiFi as the current device</p>
        <div class="mono-box small">${esc(s.proxyInterface)}:${esc(s.socksPort)}</div>
      </div>
      <div class="proxy-card">
        <div class="proxy-head"><span class="tile tile-indigo">${icon("globe", 17)}</span><span class="proxy-name">HTTP</span><span class="proxy-port-badge">${esc(s.httpPort)}</span></div>
        <p class="proxy-desc">Share VPN with other devices via HTTP proxy protocol. Make sure the other device is connected to the same WiFi as the current device</p>
        <div class="mono-box small">${esc(s.proxyInterface)}:${esc(s.httpPort)}</div>
      </div>
    </div>

    <div class="card pad-card form-stack">
      <div class="field">
        <label class="field-label" for="socks-port">SOCKS Port</label>
        <input id="socks-port" class="input" type="number" min="1024" max="65535" step="1" value="${esc(s.socksPort)}" data-change="settings.socksPort" data-type="number" inputmode="numeric">
        <p class="field-hint">SOCKS5 listener port. HTTP sharing uses port ${esc(s.httpPort)}.</p>
      </div>
    </div>

    ${groupLabel("WiFi + Cellular")}
    ${cardList(toggleRow({ iconName: "layers", tone: "purple", title: "WiFi + Cellular", desc: "Combine networks for better speed and stability. The ratio value determines how requests are shared over each network. (Does not work when auto-select is enabled)", checked: s.combineWifiCellular, change: "settings.combineWifiCellular" }))}
    ${s.combineWifiCellular ? `<div class="card pad-card">
      <div class="setting-row compact">
        <span class="row-ico tile-amber">${icon("gauge", 17)}</span>
        <div class="setting-copy"><div class="setting-title">Auto Ratio</div><p class="setting-desc">while starting a connection, the ratio of interfaces will be adjusted automatically to optimize performance. may ~15MB data each runtime (for speed test).</p></div>
        ${switchControl({ checked: auto, change: "settings.combineMode", label: "Auto Ratio", checkedValue: "auto", uncheckedValue: "fixed" })}
      </div>
      ${auto ? "" : `<div class="divider"></div>
        <label class="field-label" for="wifi-ratio">WiFi Ratio: <strong>${wifi}%</strong> · Cellular Ratio: <strong>${cell}%</strong></label>
        <input id="wifi-ratio" class="range" type="range" min="10" max="90" step="5" value="${wifi}" data-change="settings.wifiRatio" data-type="number" data-ratio-display="ratio-display" aria-label="WiFi Ratio">
        <div class="ratio-bar" aria-hidden="true"><span style="width:${wifi}%"></span></div>
        <div class="range-scale"><span>WiFi ${wifi}%</span><span>Cellular ${cell}%</span></div>`}
    </div>` : ""}
    ${infoNote("LAN proxy sharing and WiFi + Cellular combining are simulated in this UI-only build.", "info")}
  `;
  return subScreen("Proxy Share Settings", body);
}

/* ---------------------------------- icloud --------------------------------- */

export function renderICloud() {
  const s = state.settings;
  const backups = state.backups || [];
  const body = `
    <div class="card status-card">
      <span class="tile tile-cyan">${icon("cloud", 20)}</span>
      <div>
        <div class="status-title">Local Storage (iCloud Unavailable)</div>
        <p class="status-desc">Backups are saved to local storage on this device. Cloud syncing is not available in this UI-only build.</p>
      </div>
    </div>

    ${cardList([
      toggleRow({ iconName: "refresh", tone: "cyan", title: "Auto Sync", desc: "Automatically back up settings to the cloud when the app enters the background.", checked: s.autoSync, change: "settings.autoSync" }),
      `<div class="divider"></div>`,
      toggleRow({ iconName: "server", tone: "green", title: "Sync Servers", desc: "Include subscriptions and configurations in every backup.", checked: s.syncServers, change: "settings.syncServers" }),
    ].join(""))}

    <div class="section-head">
      <div><h2 class="section-title">Backups</h2><p class="section-sub">${backups.length ? `${backups.length} saved ${backups.length === 1 ? "backup" : "backups"}` : "No backups found"}</p></div>
      <div class="section-action"><button type="button" class="btn btn-primary btn-small" data-action="backup-now">${icon("cloudUp", 15)} Back up Now</button></div>
    </div>

    ${backups.length
      ? `<div class="backup-list">${backups.map((b) => `<div class="card backup-card">
          <div class="backup-head">
            <span class="tile tile-indigo">${icon("cloud", 17)}</span>
            <div class="backup-copy">
              <div class="backup-name">${esc(b.label)}</div>
              <div class="backup-meta">${esc(formatDateTime(b.createdAt))} · ${b.servers?.length || 0} configs · ${b.groups?.length || 0} groups</div>
            </div>
          </div>
          <div class="backup-actions">
            <button type="button" class="btn btn-secondary btn-small" data-action="backup-restore" data-id="${esc(b.id)}">${icon("refresh", 14)} Restore</button>
            <button type="button" class="btn btn-danger-soft btn-small" data-action="backup-delete" data-id="${esc(b.id)}">${icon("trash", 14)} Delete</button>
          </div>
        </div>`).join("")}</div>`
      : `<div class="card">${emptyState({ iconName: "cloud", title: "No backups found", text: "Create a backup now to save your configs, subscriptions, and settings.", action: `<button type="button" class="btn btn-primary btn-small" data-action="backup-now">${icon("cloudUp", 15)} Back up Now</button>` })}</div>`}
  `;
  return subScreen("iCloud Backup", body);
}

/* ---------------------------------- reset ---------------------------------- */

export function renderReset() {
  const body = `
    ${groupLabel("Tunnel")}
    ${cardList(navRow({ iconName: "shield", tone: "amber", title: "Reset Tunnel Configuration", subtitle: "Reinstall the VPN profile. Do you want to continue?", action: "reset-tunnel" }))}

    ${groupLabel("App")}
    ${cardList([
      navRow({ iconName: "refresh", tone: "cyan", title: "Reset Settings", subtitle: "Reset Settings (reset settings only)", action: "reset-settings" }),
      navRow({ iconName: "database", tone: "purple", title: "Reset App Data", subtitle: "Reset App Data (reset all database)", action: "reset-app-data" }),
      navRow({ iconName: "trash", tone: "red", title: "Erase V2Box Data", subtitle: "Delete all local data and restart the first-run setup", action: "erase-data", danger: true }),
    ].join(""))}
    ${infoNote("Please disconnect VPN before resetting app data. Resetting app data deletes all configs, subscriptions, backups and settings.", "warning", "warn")}
  `;
  return subScreen("Reset", body);
}

/* ---------------------------------- about ---------------------------------- */

export function renderAbout() {
  const body = `
    <div class="about-hero">
      <img src="/assets/icon-v2box.png" width="92" height="92" alt="V2Box app icon" class="about-icon">
      <h2 class="about-name">V2BOX</h2>
      <p class="about-tag">Premium network utility and client proxy</p>
      <div class="about-chips">
        <span class="chip chip-type">App Version ${esc(APP_VERSION)}</span>
        <span class="chip chip-type">Xray Core ${esc(XRAY_VERSION)}</span>
      </div>
    </div>
    ${cardList([
      versionRow("App Version:", APP_VERSION),
      versionRow("Xray Version:", XRAY_VERSION),
    ].join(""))}
    ${cardList([
      navRow({ iconName: "success", tone: "amber", title: "Rate V2Box", action: "open-doc", target: "rate" }),
      navRow({ iconName: "lock", tone: "green", title: "Privacy Policy", action: "open-doc", target: "privacy" }),
      navRow({ iconName: "fileImport", tone: "cyan", title: "Terms of Use", action: "open-doc", target: "terms" }),
      navRow({ iconName: "external", tone: "indigo", title: "Contact on Telegram", action: "open-doc", target: "telegram" }),
    ].join(""))}
    ${groupLabel("Updates & Migration")}
    ${cardList([
      navRow({ iconName: "bolt", tone: "pink", title: "What's New in 10.2.2", subtitle: "Preview the update screen and Legacy data migration", action: "open-update-flow" }),
    ].join(""))}
    ${infoNote("V2Box UI rebuilt with Rust and Tauri 2. This build is UI-only: it contains no VPN engine, proxy core, tunnel, backend, or real network logic. All configuration and connection states are local simulations.", "info")}
  `;
  return subScreen("About", body);
}

/* -------------------------------- URL schemes ------------------------------- */

export function renderUrlSchemes() {
  const body = `
    ${infoNote("V2Box supports URL schemes, allowing external apps, websites, or shortcuts to open the app and import configurations automatically.", "link")}

    ${groupLabel("Protocol Schemes")}
    <div class="card pad-card">
      <div class="scheme-grid">
        ${PROTOCOL_SCHEMES.map((s) => `<code class="scheme-chip">${esc(s)}</code>`).join("")}
      </div>
    </div>

    ${groupLabel("Subscription Response Headers")}
    <div class="card pad-card">
      <p class="setting-desc">Headers read from subscription responses to display plan info in Configs:</p>
      <pre class="code-block">subscription-userinfo: upload=42600000000; download=0; total=100000000000; expire=1798761600
profile-title: Aurora Network
profile-update-interval: 12
profile-web-page-url: https://example.com
support-url: https://t.me/example</pre>
    </div>

    ${groupLabel("Query Parameters")}
    <div class="card list-card">
      ${[
        ["url", "Share link or subscription URL to import (URL-encoded)."],
        ["name", "Optional display name for the imported configuration or subscription."],
        ["auto-update", "Set to <code>1</code> to enable Auto Update for subscriptions."],
      ].map(([k, d]) => `<div class="param-row"><code class="param-key">${k}</code><span>${d}</span></div>`).join("")}
    </div>

    ${groupLabel("System Integrations")}
    <div class="card list-card">
      ${["config", "sub"].map((kind) => {
        const link = kind === "config"
          ? "v2box://install-config?url=vless%3A%2F%2Fuuid%40example.com%3A443%23Tokyo&name=Tokyo"
          : "v2box://install-sub?url=https%3A%2F%2Fsub.example.com%2Flink&name=Aurora&auto-update=1";
        return `<div class="doc-card">
          <div class="doc-head"><span class="doc-title">${kind === "config" ? "Install Configuration" : "Install Subscription"}</span><span class="chip chip-type">${kind === "config" ? "v2box://install-config" : "v2box://install-sub"}</span></div>
          <p class="setting-desc">${kind === "config" ? "Opens the app and imports a single share link. Optionally provide a display name." : "Opens the app and adds a subscription link. Optionally provide a name and enable auto update."}</p>
          <pre class="code-block small">${esc(link)}</pre>
          <button type="button" class="btn btn-secondary btn-small" data-action="copy-text" data-value="${esc(link)}" data-toast="Copied!">${icon("copy", 14)} Copy URL</button>
        </div>`;
      }).join("")}
    </div>

    ${groupLabel("Core URL Schemes")}
    <div class="card pad-card">
      <div class="scheme-grid">
        ${["v2box://install-config", "v2box://install-sub", "v2box://open", "v2box://settings"].map((s) => `<code class="scheme-chip">${esc(s)}</code>`).join("")}
      </div>
    </div>
  `;
  return subScreen("URL Schemes", body);
}

/* -------------------------- screen router export -------------------------- */

export const SETTINGS_RENDERERS = {
  appearance: renderAppearance,
  advanced: renderAdvanced,
  device: renderDevice,
  tunnel: renderTunnel,
  ondemand: renderOnDemand,
  subscription: renderSubscription,
  speedtest: renderSpeedTest,
  proxyshare: renderProxyShare,
  icloud: renderICloud,
  reset: renderReset,
  about: renderAbout,
  urlschemes: renderUrlSchemes,
};
