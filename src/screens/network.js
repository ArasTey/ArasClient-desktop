import { esc, formatDate, formatDateTime } from "../lib/dom.js";
import { icon } from "../lib/icons.js";
import { iconTile, switchControl, segmented, infoNote, emptyState } from "../lib/components.js";
import { state, selectedServer, activeDns, serversInGroup } from "../store.js";
import { ROUTING_PRESETS, GEO_ASSETS, PROTOCOL_SCHEMES } from "../data.js";
import { runtime } from "../runtime.js";
import { topBar, setPath } from "./shared.js";
import { toggleRow, navRow } from "./settings.js";

function subScreen(title, body, opts = {}) {
  return `<div class="sub-screen">${topBar(title, opts)}${body}</div>`;
}

function groupLabel(text, extra = "") {
  return `<div class="group-label-row"><h2 class="group-label">${esc(text)}</h2>${extra}</div>`;
}

function cardList(inner) {
  return `<div class="card list-card">${inner}</div>`;
}

/* ----------------------------------- DNS ----------------------------------- */

export function renderDns() {
  const dns = state.settings.dns;
  const active = activeDns();
  const strategies = [["UseIPv4", "UseIPv4"], ["UseIPv6", "UseIPv6"], ["UseIP", "UseIP"]];
  const body = `
    ${groupLabel("Default DNS", `<button type="button" class="text-btn small" data-action="dns-pick-default">${icon("refresh", 13)} Change</button>`)}
    <div class="card pad-card">
      <div class="dns-active">
        <span class="tile tile-cyan">${icon("dns", 19)}</span>
        <div class="dns-active-copy">
          <div class="dns-active-name">${esc(active.name || "System")} <span class="chip chip-type">${esc(active.scope === "domestic" ? "Domestic" : active.scope === "system" ? "System" : "Remote")}</span></div>
          <div class="dns-active-url">${esc(active.url || "System resolver")}</div>
          <div class="dns-active-ips">${esc(active.ips || "—")}${active.ipv6 ? " · IPv4 / IPv6" : " · IPv4"}</div>
        </div>
      </div>
    </div>

    ${groupLabel("DNS Options")}
    ${cardList([
      toggleRow({ iconName: "database", tone: "cyan", title: "Disable Cache", desc: "Disables DNS caching", checked: dns.disableCache, change: "settings.dns.disableCache" }),
      `<div class="divider"></div>`,
      toggleRow({ iconName: "refresh", tone: "amber", title: "Disable Fallback", desc: "Disables fallback DNS queries", checked: dns.disableFallback, change: "settings.dns.disableFallback" }),
      `<div class="divider"></div>`,
      toggleRow({ iconName: "route", tone: "indigo", title: "Disable Fallback If Match", desc: "Disables fallback DNS queries when the domain matches.", checked: dns.disableFallbackIfMatch, change: "settings.dns.disableFallbackIfMatch" }),
      `<div class="divider"></div>`,
      toggleRow({ iconName: "shield", tone: "green", title: "FakeDNS", desc: "Answers apps' DNS queries inside the tunnel with fake addresses and routes by domain name, so the queries never leave this device. While it's on, the selected DoH/DoT server isn't used. Turn it off if an app needs real IP addresses. It's kept separately with and without Xray TUN: on by default without it, off with it, where JSON configs keep their own DNS.", checked: dns.fakeDns, change: "settings.dns.fakeDns" }),
      `<div class="divider"></div>`,
      toggleRow({ iconName: "terminal", tone: "purple", title: "Show DNS records in logs", desc: "Write DNS lookups to the DNS log channel.", checked: dns.showInLogs, change: "settings.dns.showInLogs" }),
    ].join(""))}

    <div class="card pad-card">
      <label class="field-label">Query Strategy</label>
      ${segmented({ name: "dnsQueryStrategy", options: strategies, value: dns.queryStrategy, change: "settings.dns.queryStrategy", label: "Query Strategy" })}
      <p class="field-hint">UseIPv4: only queries A records<br>UseIPv6: only queries AAAA records.<br>UseIP: which queries both A and AAAA records.</p>
    </div>

    ${groupLabel("Remote/Domestic Servers", `<button type="button" class="text-btn small" data-action="dns-edit" data-id="">${icon("plus", 14)} Add</button>`)}
    ${dns.servers.length
      ? `<div class="dns-list">${dns.servers.map((srv) => `<button type="button" class="dns-row" data-action="dns-edit" data-id="${esc(srv.id)}">
          <span class="tile ${srv.scope === "domestic" ? "tile-green" : "tile-cyan"}">${icon("dns", 17)}</span>
          <span class="dns-row-copy">
            <span class="dns-row-name">${esc(srv.name)} ${String(srv.id) === String(dns.defaultDns) ? `<span class="chip chip-good">Default</span>` : ""} <span class="chip chip-type">${esc(srv.scope === "domestic" ? "Domestic" : "Remote")}</span></span>
            <span class="dns-row-url">${esc(srv.url)}</span>
            <span class="dns-row-ips">${esc(srv.ips || "No IP addresses")} · ${srv.ipv6 ? "IPv4/IPv6 supported" : "IPv4 only"}</span>
          </span>
          <span class="row-chevron">${icon("chevronRight", 17)}</span>
        </button>`).join("")}</div>`
      : `<div class="card">${emptyState({ iconName: "dns", title: "No DNS servers", text: "Add a DNS server to use a custom remote or domestic resolver.", action: `<button type="button" class="btn btn-primary btn-small" data-action="dns-edit" data-id="">${icon("plus", 15)} Add Dns Server</button>` })}</div>`}
    ${infoNote("Remote DNS is used for proxied connections, Domestic DNS for direct connections. Comma separated IP addresses are supported.", "info")}
    <div class="configs-foot-actions"><button type="button" class="btn btn-secondary" data-action="dns-add">${icon("plus", 16)} Add Dns Server</button></div>
  `;
  return subScreen("DNS Settings", body);
}

/* --------------------------------- routing --------------------------------- */

const TAG_TONE = { proxy: "selected", direct: "good", block: "bad" };
const TAG_LABEL = { proxy: "proxy", direct: "direct", block: "block" };

export function renderRouting() {
  const r = state.settings.routing;
  const strategies = [["AsIs", "AsIs"], ["IPIfNonMatch", "IPIfNonMatch"], ["IPOnDemand", "IPOnDemand"]];
  const rules = Array.isArray(r.rules) ? r.rules : [];
  const body = `
    ${cardList(toggleRow({ iconName: "route", tone: "green", title: "Enable Routing", desc: "Apply the ordered routing rules below to direct, proxy, or block matching traffic.", checked: r.enabled, change: "settings.routing.enabled" }))}

    ${groupLabel("Route Settings")}
    <div class="card pad-card">
      <label class="field-label">Domain Strategy</label>
      ${segmented({ name: "domainStrategy", options: strategies, value: r.domainStrategy, change: "settings.routing.domainStrategy", label: "Domain Strategy" })}
      <p class="field-hint"><strong>AsIs</strong>: Use only the domain name for routing selection (Default).<br><strong>IPIfNonMatch</strong>: If the domain name does not match any rule, resolve it to an IP address and match again.<br><strong>IPOnDemand</strong>: If any IP-based rules are encountered, immediately resolve the domain name to an IP address for matching.</p>
    </div>
    ${cardList([
      toggleRow({ iconName: "shield", tone: "cyan", title: "Route Only", desc: "If enabled, sniffing only maps the domain for routing decisions. If disabled, Xray overrides the destination IP with the resolved IP.", checked: r.routeOnly, change: "settings.routing.routeOnly" }),
      `<div class="divider"></div>`,
      toggleRow({ iconName: "bolt", tone: "amber", title: "Enable Fragmentation", desc: "Split the first TLS handshake packet into fragments. Works on direct behavior only!", checked: r.fragment, change: "settings.routing.fragment" }),
      `<div class="divider"></div>`,
      toggleRow({ iconName: "success", tone: "indigo", title: "Apple on direct", desc: "Sends Apple traffic directly: notifications, iCloud, Apple Pay...", checked: r.appleOnDirect, change: "settings.routing.appleOnDirect" }),
    ].join(""))}

    <div class="section-head">
      <div><h2 class="section-title">Rules</h2><p class="section-sub">${rules.length ? `${rules.length} rules · evaluated top to bottom` : "No rules configured"}</p></div>
      <div class="section-action"><button type="button" class="btn btn-primary btn-small" data-action="route-edit" data-id="">${icon("plus", 15)} Add Rule</button></div>
    </div>

    ${rules.length
      ? `<div class="rule-list">${rules.map((rule, index) => `<div class="route-card ${rule.enabled === false ? "is-disabled" : ""}">
          <div class="rule-order">${index + 1}</div>
          <div class="rule-main">
            <div class="rule-title">
              <span class="chip chip-type">${esc(rule.type === "ip" ? "IP" : "Domain")}</span>
              <span class="chip chip-${TAG_TONE[rule.tag] || "neutral"}">${esc(TAG_LABEL[rule.tag] || rule.tag)}</span>
            </div>
            <div class="rule-values">${(rule.values || []).map((v) => `<code>${esc(v)}</code>`).join("")}</div>
          </div>
          <div class="rule-actions">
            <button type="button" class="icon-btn tiny subtle" data-action="route-move-up" data-id="${esc(rule.id)}" ${index === 0 ? "disabled" : ""} aria-label="Move rule up">${icon("chevronUp", 16)}</button>
            <button type="button" class="icon-btn tiny subtle" data-action="route-move-down" data-id="${esc(rule.id)}" ${index === rules.length - 1 ? "disabled" : ""} aria-label="Move rule down">${icon("chevronDown", 16)}</button>
            <button type="button" class="icon-btn tiny subtle" data-action="route-edit" data-id="${esc(rule.id)}" aria-label="Edit rule">${icon("pencil", 15)}</button>
            <button type="button" class="icon-btn tiny subtle danger" data-action="route-delete" data-id="${esc(rule.id)}" aria-label="Delete rule">${icon("trash", 15)}</button>
          </div>
        </div>`).join("")}</div>`
      : `<div class="card">${emptyState({ iconName: "route", title: "No routing rules", text: "Add a domain or IP rule, import a ruleset, or start from a predefined preset.", action: `<button type="button" class="btn btn-primary btn-small" data-action="route-edit" data-id="">${icon("plus", 15)} Add Rule</button>` })}</div>`}

    ${groupLabel("Import & Export")}
    ${cardList([
      navRow({ iconName: "clipboard", tone: "cyan", title: "Import from Clipboard", subtitle: "Import one route URL or a full JSON list", action: "route-import-clipboard" }),
      navRow({ iconName: "copy", tone: "green", title: "Export to Clipboard", subtitle: "Copy every route as shareable text", action: "route-export-clipboard" }),
      navRow({ iconName: "fileImport", tone: "amber", title: "Import from File", subtitle: "Choose a .txt or .json route file", action: "route-import-file" }),
      navRow({ iconName: "books", tone: "purple", title: "Import Predefined Rulesets", subtitle: "Select a ruleset directly from the presets. Existing rules will be overwritten.", action: "route-presets" }),
      navRow({ iconName: "database", tone: "cyan", title: "Geo Assets", subtitle: "geoip.dat, geosite.dat, iran.dat and custom assets", action: "nav-open", target: "geoassets" }),
    ].join(""))}
    ${infoNote("Enable Fragmentation: Works on direct behavior only! Fragment settings: range 80-250 or 80, milisecond 10-100 or 100, range: tlshello or 1-3.", "info")}
  `;
  return subScreen("Routing", body);
}

/* -------------------------------- geo assets ------------------------------- */

export function renderGeoAssets() {
  const custom = state.geoCustom || [];
  const all = [...GEO_ASSETS, ...custom];
  const body = `
    <div class="section-head">
      <div><h2 class="section-title">Geo Assets</h2><p class="section-sub">Databases used by routing rules (geosite:, geoip:)</p></div>
      <div class="section-action"><button type="button" class="btn btn-primary btn-small" data-action="geo-add">${icon("plus", 15)} Add Asset</button></div>
    </div>

    <div class="geo-list">
      ${all.map((asset) => {
        const updated = (runtime.geoUpdates && runtime.geoUpdates[asset.id]) || asset.updated;
        return `<div class="card geo-card">
        <div class="geo-head">
          <span class="tile ${asset.kind === "builtin" ? "tile-cyan" : "tile-purple"}">${icon("database", 18)}</span>
          <div class="geo-copy">
            <div class="geo-name">${esc(asset.displayName)} <span class="chip chip-type">${asset.kind === "builtin" ? "Built-in" : "Custom"}</span></div>
            <div class="geo-file"><code>${esc(asset.fileName)}</code> · ${esc(asset.size || "—")} · Updated ${esc(updated || "—")}</div>
            <p class="geo-detail">${esc(asset.detail || "Custom geo asset")}</p>
            <div class="geo-source">${icon("link", 12)} <span>${esc(asset.source)}</span></div>
          </div>
        </div>
        <div class="backup-actions">
          <button type="button" class="btn btn-secondary btn-small" data-action="geo-refresh" data-id="${esc(asset.id)}">${icon("refresh", 14)} Update</button>
          ${asset.kind === "builtin"
            ? ""
            : `<button type="button" class="btn btn-danger-soft btn-small" data-action="geo-delete" data-id="${esc(asset.id)}">${icon("trash", 14)} Remove</button>`}
        </div>
      </div>`;
      }).join("")}
    </div>

    ${groupLabel("Predefined Rulesets")}
    <div class="card list-card">
      ${Object.entries(ROUTING_PRESETS).map(([key, preset]) => `<div class="preset-row">
        <div class="preset-row-copy">
          <div class="preset-row-name">${esc(preset.name)}</div>
          <p class="setting-desc">${esc(preset.description)}</p>
          <div class="rule-values">${preset.rules.flatMap((r) => r.values).slice(0, 4).map((v) => `<code>${esc(v)}</code>`).join("")}</div>
        </div>
        <button type="button" class="btn btn-soft btn-small" data-action="route-apply-preset" data-preset="${esc(key)}">Apply</button>
      </div>`).join("")}
    </div>
    ${infoNote("Updating a built-in asset refreshes its local timestamp in this UI-only build. No files are downloaded from the network.", "info")}
  `;
  return subScreen("Geo Assets", body);
}

/* ----------------------------------- logs ---------------------------------- */

const LOG_LEVELS = [["debug", "Debug"], ["info", "Info"], ["warning", "Warning"], ["error", "Error"]];
const LOG_TABS = [["access", "Access Log"], ["error", "Error Log"], ["dns", "DNS Log"]];

export function renderLogs() {
  const s = state.settings;
  const activeTab = runtime.logsTab || "access";
  const entries = (state.logs && state.logs[activeTab]) || [];
  const emptyText = activeTab === "error" ? "No error logs recorded." : activeTab === "dns" ? "No DNS records in logs. Enable DNS Log to start collecting lookups." : "No access logs recorded.";
  const body = `
    ${groupLabel("Logging Settings")}
    <div class="card pad-card form-stack">
      <div class="field">
        <label class="field-label" for="log-level">Log Level</label>
        <select id="log-level" class="input select" data-change="settings.logLevel">
          ${LOG_LEVELS.map(([val, label]) => `<option value="${val}" ${s.logLevel === val ? "selected" : ""}>${label}</option>`).join("")}
        </select>
      </div>
    </div>
    ${cardList([
      toggleRow({ iconName: "terminal", tone: "cyan", title: "Access Log", desc: "Record accepted connections and tunnel reloads.", checked: s.accessLog, change: "settings.accessLog" }),
      `<div class="divider"></div>`,
      toggleRow({ iconName: "warning", tone: "amber", title: "Error Log", desc: "Record core warnings and handshake failures.", checked: s.errorLog, change: "settings.errorLog" }),
      `<div class="divider"></div>`,
      toggleRow({ iconName: "dns", tone: "purple", title: "DNS Log", desc: "Record DNS queries resolved by the core.", checked: s.dnsLog, change: "settings.dnsLog" }),
    ].join(""))}

    ${groupLabel("Show Logs")}
    <div class="log-tabs" role="tablist" aria-label="Log channels">
      ${LOG_TABS.map(([key, label]) => `<button type="button" class="log-tab ${activeTab === key ? "is-active" : ""}" role="tab" aria-selected="${activeTab === key}" data-action="logs-tab" data-tab="${key}">${esc(label)} <span class="log-count">${(state.logs && state.logs[key]?.length) || 0}</span></button>`).join("")}
    </div>
    <div class="card log-viewer" role="tabpanel">
      ${entries.length
        ? entries.map((entry) => `<div class="log-line"><span class="log-time">${esc(formatDateTime(entry.ts))}</span><span class="log-text">${esc(entry.text)}</span></div>`).join("")
        : `<div class="log-empty">${icon("terminal", 22)}<p>${esc(emptyText)}</p></div>`}
    </div>
    <div class="btn-row spread">
      <button type="button" class="btn btn-secondary btn-small" data-action="logs-copy" data-tab="${activeTab}">${icon("copy", 14)} Copy Log</button>
      <button type="button" class="btn btn-danger-soft btn-small" data-action="logs-clear" data-tab="${activeTab}">${icon("trash", 14)} Clear</button>
    </div>
    ${cardList(navRow({ iconName: "chart", tone: "purple", title: "Diagnostics", subtitle: "Network, DNS, routing table, crash logs", screen: "diagnostics" }))}
  `;
  return subScreen("Logs", body);
}

/* -------------------------------- diagnostics ------------------------------- */

export function renderDiagnostics() {
  const dns = activeDns();
  const server = selectedServer();
  const granted = Boolean(runtime.locationGranted);
  const ifaceRows = [
    { name: "en0", kind: "Wi-Fi", addr: "192.168.1.24", active: true },
    { name: "utun4", kind: "VPN Tunnel", addr: "10.8.0.2", active: runtime.connected },
    { name: "pdp_ip0", kind: "Cellular", addr: "10.42.18.77", active: !runtime.connected },
    { name: "lo0", kind: "Loopback", addr: "127.0.0.1 / ::1", active: true },
  ];
  const body = `
    ${groupLabel("Network / Wi-Fi")}
    <div class="card list-card">
      <div class="kv-row"><span>${icon("wifi", 15)} SSID</span><span class="kv-value">${granted ? "Studio-5G" : "Unavailable (Tethered / Simulator)"}</span></div>
      <div class="divider"></div>
      <div class="kv-row"><span>${icon("router", 15)} BSSID</span><span class="kv-value mono">${granted ? "A4:2B:8C:10:5E:71" : "Unavailable (Tethered / Simulator)"}</span></div>
      <div class="divider"></div>
      <div class="kv-row"><span>${icon("pin", 15)} Location</span><span class="kv-value">${granted ? "Authorized" : "Location Permission Required"}</span></div>
    </div>
    ${granted ? infoNote("Wi-Fi network details are available. SSID and BSSID are simulated for this UI-only build.", "info") : `<div class="card pad-card">
      <p class="setting-desc">Location Permission Required to read Wi-Fi SSID and BSSID. Location Permission Denied will show Unavailable (Tethered / Simulator).</p>
      <div class="btn-row"><button type="button" class="btn btn-primary btn-small" data-action="request-location">${icon("pin", 15)} Request Location Permission</button></div>
    </div>`}

    ${groupLabel("Active Network Interfaces")}
    ${ifaceRows.length
      ? `<div class="card list-card">${ifaceRows.map((row, i) => `${i ? `<div class="divider"></div>` : ""}<div class="kv-row">
          <span><span class="iface-name">${esc(row.name)}</span> <span class="muted">${esc(row.kind)} · ${esc(row.addr)}</span></span>
          <span class="chip ${row.active ? "chip-good" : "chip-neutral"}">${row.active ? "Active" : "Standby"}</span>
        </div>`).join("")}</div>`
      : `<div class="card pad-card"><p class="setting-desc">No active interfaces found. Make sure WiFi & Cellular is ON.</p></div>`}

    ${groupLabel("System Proxy Settings")}
    ${cardList(navRow({ iconName: "globe", tone: "cyan", title: "Show System Proxy Details", subtitle: "System Proxy Settings", action: "diag-system-proxy" }))}

    ${groupLabel("DNS")}
    <div class="card list-card">
      <div class="kv-row"><span>${icon("dns", 15)} Device DNS Servers</span><span class="kv-value mono">192.168.1.1, 8.8.8.8</span></div>
      <div class="divider"></div>
      <div class="kv-row"><span>${icon("shield", 15)} Active VPN DNS Configuration</span><span class="kv-value">${esc(dns.name || "System")} · ${esc(dns.url || "System resolver")}</span></div>
      <div class="divider"></div>
      <div class="kv-row"><span>${icon("globe", 15)} Server / Endpoint</span><span class="kv-value mono">${server ? esc(`${server.address}:${server.port}`) : "None"}</span></div>
      <div class="divider"></div>
      <div class="kv-row"><span>${icon("server", 15)} Bootstrap Addresses / Servers</span><span class="kv-value mono">91.108.56.130:443, 149.154.167.50:443</span></div>
    </div>

    ${groupLabel("Routing Table")}
    ${cardList([
      navRow({ iconName: "route", tone: "green", title: "Show Routing Table", subtitle: "VPN routes and device routing table", action: "diag-routing" }),
    ].join(""))}

    ${groupLabel("Config Files")}
    ${cardList(navRow({ iconName: "fileImport", tone: "amber", title: "Show Config Files", subtitle: "Generated core configuration files", action: "diag-config-files" }))}

    ${groupLabel("Core Crash Logs")}
    ${cardList(navRow({ iconName: "warning", tone: "red", title: "Show Core Crash Logs", subtitle: "Inspect crash reports saved by the core", action: "diag-crash-logs" }))}
  `;
  return subScreen("Diagnostics", body);
}

export const NETWORK_RENDERERS = {
  dns: renderDns,
  routing: renderRouting,
  geoassets: renderGeoAssets,
  logs: renderLogs,
  diagnostics: renderDiagnostics,
};
