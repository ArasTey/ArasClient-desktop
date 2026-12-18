import jsQR from "jsqr";
import { esc, qs, qsa, uid, formatDate, formatDateTime, clone, sanitizeFilename } from "./lib/dom.js";
import { icon } from "./lib/icons.js";
import { field, infoNote, segmented, emptyState } from "./lib/components.js";
import { state, selectedServer, activeDns, saveState, serverById, groupById } from "./store.js";
import { ROUTING_PRESETS, GEO_ASSETS, PROTOCOLS } from "./data.js";
import { runtime, render } from "./runtime.js";
import {
  openSheet,
  updateSheet,
  closeSheet,
  sheetOpen,
  showToast,
  copyText,
  downloadText,
  readFileText,
  readFileDataURL,
  openConfirm,
} from "./ui.js";
import { importBundle, buildUriSafe, inspectBundle } from "./ops.js";

function presentSheet(opts) {
  if (sheetOpen()) updateSheet(opts);
  else openSheet({ title: "", ...opts });
}

/* --------------------------------- DNS edit -------------------------------- */

export function openDnsEditSheet(id = "") {
  const dns = state.settings.dns;
  const existing = id ? dns.servers.find((s) => s.id === id) : null;
  const draft = existing || { name: "", url: "", ips: "", scope: "remote", ipv6: true };
  const body = `<form class="sheet-form" id="dns-form" data-form="dns" data-id="${esc(existing ? existing.id : "")}" novalidate>
    <div class="field">
      <label class="field-label" for="dns-name">Name</label>
      <input id="dns-name" class="input" type="text" name="name" value="${esc(draft.name)}" placeholder="Cloudflare" required autocomplete="off">
    </div>
    <div class="field">
      <label class="field-label" for="dns-url">Server URL</label>
      <input id="dns-url" class="input mono" type="text" name="url" value="${esc(draft.url)}" placeholder="https://cloudflare-dns.com/dns-query" required autocomplete="off" spellcheck="false">
      <p class="field-hint">DoH (https://), DoT (tls://) or QUIC URL of the DNS server.</p>
    </div>
    <div class="field">
      <label class="field-label" for="dns-ips">IP Addresses of DNS Server</label>
      <input id="dns-ips" class="input mono" type="text" name="ips" value="${esc(draft.ips || "")}" placeholder="1.1.1.1, 1.0.0.1" autocomplete="off" spellcheck="false">
      <p class="field-hint">Comma separated IP addresses are supported.</p>
    </div>
    <div class="field">
      <label class="field-label" for="dns-scope">Scope</label>
      <select id="dns-scope" class="input select" name="scope">
        <option value="remote" ${draft.scope === "remote" ? "selected" : ""}>Remote (proxied connections)</option>
        <option value="domestic" ${draft.scope === "domestic" ? "selected" : ""}>Domestic (direct connections)</option>
      </select>
    </div>
    <label class="check-row"><input type="checkbox" name="ipv6" ${draft.ipv6 ? "checked" : ""}><span>IPv4 / IPv6 supported</span></label>
  </form>`;
  const footer = `<div class="sheet-foot-row">
    <button type="button" class="btn btn-secondary" data-action="close-sheet">Cancel</button>
    <button type="submit" form="dns-form" class="btn btn-primary btn-grow">${icon("check", 16)} ${existing ? "Save Changes" : "Add DNS Server"}</button>
  </div>`;
  openSheet({ title: existing ? "DNS Item" : "Add Dns Server", subtitle: "Remote / Domestic DNS server", body, footer });
}

export function submitDnsForm(form) {
  const fd = new FormData(form);
  const name = String(fd.get("name") || "").trim();
  const url = String(fd.get("url") || "").trim();
  const ips = String(fd.get("ips") || "").trim();
  const scope = String(fd.get("scope") || "remote");
  const ipv6 = Boolean(fd.get("ipv6"));
  if (!name) {
    showToast("Name is required", { type: "error" });
    return;
  }
  if (!/^(https?|tls|quic|tcp|udp):\/\/.+/i.test(url)) {
    showToast("Server URL must start with https://, tls:// or quic://", { type: "error" });
    return;
  }
  const dns = state.settings.dns;
  const id = form.dataset.id;
  if (id) {
    const target = dns.servers.find((s) => s.id === id);
    if (!target) return;
    Object.assign(target, { name, url, ips, scope, ipv6 });
    saveState();
    closeSheet();
    showToast("DNS server saved.", { type: "success" });
    render();
    return;
  }
  const item = { id: uid("dns"), name, url, ips, scope, ipv6 };
  dns.servers.push(item);
  if (!dns.defaultDns || !dns.servers.some((s) => s.id === dns.defaultDns)) dns.defaultDns = item.id;
  saveState();
  closeSheet();
  showToast("DNS server added.", { type: "success" });
  render();
}

export function openDnsPickerSheet() {
  const dns = state.settings.dns;
  const options = [
    { id: "", name: "System DNS", url: "Uses the device resolver", scope: "system", ips: "—" },
    ...dns.servers,
  ];
  const body = `<div class="action-list">
    ${options
      .map((s) => {
        const active = String(s.id || "") === String(dns.defaultDns || "");
        return `<button type="button" class="action-row ${active ? "is-current" : ""}" data-action="dns-set-default" data-id="${esc(s.id || "")}">
          <span class="tile ${s.scope === "domestic" ? "tile-green" : "tile-cyan"}">${icon("dns", 17)}</span>
          <span class="action-row-copy">
            <span class="action-row-title">${esc(s.name)} ${s.scope === "domestic" ? `<span class="chip chip-type">Domestic</span>` : s.scope === "system" ? `<span class="chip chip-type">System</span>` : `<span class="chip chip-type">Remote</span>`}</span>
            <span class="action-row-sub mono">${esc(s.url)}</span>
          </span>
          ${active ? `<span class="row-check">${icon("check", 17)}</span>` : `<span class="row-chevron">${icon("chevronRight", 16)}</span>`}
        </button>`;
      })
      .join("")}
  </div>`;
  openSheet({ title: "Default DNS", subtitle: "Choose the resolver used for proxied or direct queries", body });
}

/* ------------------------------ On Demand rule ------------------------------ */

export function openOnDemandRuleSheet(id = "") {
  const rules = state.settings.onDemandRules || [];
  const existing = id ? rules.find((r) => r.id === id) : null;
  const draft = existing
    ? { action: existing.action || "connect", network: existing.network || "wifi", ssids: [...(existing.ssids || [])], enabled: existing.enabled !== false }
    : { action: "connect", network: "wifi", ssids: [], enabled: true };
  runtime.sheetState.ondemandDraft = { id: existing ? existing.id : "", ...draft };
  renderOnDemandSheet();
}

function renderOnDemandSheet() {
  const d = runtime.sheetState.ondemandDraft;
  if (!d) return;
  const actionOpts = [["connect", "Connect"], ["disconnect", "Disconnect"], ["ignore", "Ignore"]];
  const networkOpts = [["any", "Any"], ["wifi", "Wi-Fi"], ["cellular", "Cellular"]];
  const body = `<div class="sheet-form">
    <div class="field">
      <label class="field-label">Action</label>
      <div class="segmented" role="radiogroup" aria-label="Action">
        ${actionOpts
          .map(
            ([val, label]) => `<button type="button" class="seg-btn ${d.action === val ? "is-active" : ""}" data-action="ondemand-set" data-key="action" data-value="${val}" role="radio" aria-checked="${d.action === val}">${esc(label)}</button>`
          )
          .join("")}
      </div>
      <p class="field-hint">${d.action === "connect" ? "Triggers the VPN to connect automatically." : d.action === "disconnect" ? "Automatically stops the VPN." : "Keeps the current VPN state unchanged."}</p>
    </div>
    <div class="field">
      <label class="field-label">Network</label>
      <div class="segmented" role="radiogroup" aria-label="Network">
        ${networkOpts
          .map(
            ([val, label]) => `<button type="button" class="seg-btn ${d.network === val ? "is-active" : ""}" data-action="ondemand-set" data-key="network" data-value="${val}" role="radio" aria-checked="${d.network === val}">${esc(label)}</button>`
          )
          .join("")}
      </div>
    </div>
    ${d.network === "wifi"
      ? `<div class="field">
          <label class="field-label" for="ondemand-ssid-input">SSIDs</label>
          <div class="inline-add">
            <input id="ondemand-ssid-input" class="input" type="text" placeholder="Home Wi-Fi" autocomplete="off">
            <button type="button" class="btn btn-soft btn-small" data-action="ondemand-ssid-add">${icon("plus", 15)} Add</button>
          </div>
          <div class="chip-wrap" id="ondemand-ssid-list">
            ${d.ssids.length
              ? d.ssids.map((s) => `<span class="ssid-chip">${esc(s)}<button type="button" class="chip-x" data-action="ondemand-ssid-remove" data-value="${esc(s)}" aria-label="Remove ${esc(s)}">${icon("x", 12)}</button></span>`).join("")
              : `<p class="field-hint">No SSIDs added. Rule matches any Wi-Fi network.</p>`}
          </div>
        </div>`
      : ""}
    <div class="lock-toggle-row">
      <div class="setting-copy"><div class="setting-title">Rule Enabled</div><p class="setting-desc">Disable to keep the rule without applying it.</p></div>
      <label class="switch"><input class="switch-input" type="checkbox" id="ondemand-enabled-input" ${d.enabled ? "checked" : ""}><span class="switch-track"><span class="switch-thumb"></span></span></label>
    </div>
  </div>`;
  const footer = `<div class="sheet-foot-row">
    <button type="button" class="btn btn-secondary" data-action="close-sheet">Cancel</button>
    <button type="button" class="btn btn-primary btn-grow" data-action="ondemand-save">${icon("check", 16)} Save Rule</button>
  </div>`;
  presentSheet({ title: d.id ? "Rule Settings" : "Add On Demand Rule", subtitle: "Connect, disconnect or ignore the VPN based on the active network.", body, footer });
}

export function setOnDemandDraft(key, value) {
  const d = runtime.sheetState.ondemandDraft;
  if (!d) return;
  d[key] = value;
  renderOnDemandSheet();
}

export function addOnDemandSsid() {
  const d = runtime.sheetState.ondemandDraft;
  if (!d) return;
  const input = qs("#ondemand-ssid-input");
  const val = input ? input.value.trim() : "";
  if (val && !d.ssids.includes(val)) d.ssids.push(val);
  renderOnDemandSheet();
  requestAnimationFrame(() => qs("#ondemand-ssid-input")?.focus());
}

export function removeOnDemandSsid(value) {
  const d = runtime.sheetState.ondemandDraft;
  if (!d) return;
  d.ssids = d.ssids.filter((s) => s !== value);
  renderOnDemandSheet();
}

export function saveOnDemandRule() {
  const d = runtime.sheetState.ondemandDraft;
  if (!d) return;
  const rules = state.settings.onDemandRules || (state.settings.onDemandRules = []);
  const ssidInput = qs("#ondemand-ssid-input");
  if (ssidInput && ssidInput.value.trim() && d.network === "wifi") {
    const val = ssidInput.value.trim();
    if (!d.ssids.includes(val)) d.ssids.push(val);
  }
  const enabledEl = qs("#ondemand-enabled-input");
  if (enabledEl) d.enabled = enabledEl.checked;
  if (d.network !== "wifi") d.ssids = [];
  if (d.id) {
    const target = rules.find((r) => r.id === d.id);
    if (!target) return;
    Object.assign(target, { action: d.action, network: d.network, ssids: [...d.ssids], enabled: d.enabled !== false });
  } else {
    rules.push({ id: uid("rule"), action: d.action, network: d.network, ssids: [...d.ssids], enabled: d.enabled !== false });
  }
  runtime.sheetState.ondemandDraft = null;
  saveState();
  closeSheet();
  showToast("On Demand rule saved.", { type: "success" });
  render();
}

/* -------------------------------- Route edit ------------------------------- */

function getRuleTags() {
  return [
    ["proxy", "proxy"],
    ["direct", "direct"],
    ["block", "block"],
  ];
}

export function openRouteEditSheet(id = "") {
  const rules = state.settings.routing.rules || [];
  const existing = id ? rules.find((r) => r.id === id) : null;
  runtime.sheetState.routeDraft = existing
    ? { id: existing.id, type: existing.type || "domain", tag: existing.tag || "proxy", values: [...(existing.values || [])].join("\n"), enabled: existing.enabled !== false }
    : { id: "", type: "domain", tag: "direct", values: "", enabled: true };
  renderRouteEditSheet();
}

function renderRouteEditSheet() {
  const d = runtime.sheetState.routeDraft;
  if (!d) return;
  const isDomain = d.type === "domain";
  const body = `<div class="sheet-form">
    <div class="field">
      <label class="field-label">Rule Type</label>
      <div class="segmented" role="radiogroup" aria-label="Rule Type">
        ${[["domain", "Domain"], ["ip", "IP"]]
          .map(
            ([val, label]) => `<button type="button" class="seg-btn ${d.type === val ? "is-active" : ""}" data-action="route-set" data-key="type" data-value="${val}" role="radio" aria-checked="${d.type === val}">${esc(label)}</button>`
          )
          .join("")}
      </div>
    </div>
    <div class="field">
      <label class="field-label">Tag (behavior)</label>
      <div class="segmented segmented-3" role="radiogroup" aria-label="Tag (behavior)">
        ${getRuleTags()
          .map(
            ([val, label]) => `<button type="button" class="seg-btn ${d.tag === val ? "is-active" : ""}" data-action="route-set" data-key="tag" data-value="${val}" role="radio" aria-checked="${d.tag === val}">${esc(label)}</button>`
          )
          .join("")}
      </div>
      <p class="field-hint">${d.tag === "proxy" ? "Matched traffic is sent through the selected proxy." : d.tag === "direct" ? "Matched traffic bypasses the proxy and goes out directly." : "Matched traffic is blocked."}</p>
    </div>
    <div class="field">
      <label class="field-label" for="route-values">${isDomain ? "Domains" : "IP or CIDR"}</label>
      <textarea id="route-values" class="input textarea mono" rows="7" spellcheck="false" placeholder="${isDomain ? "geosite:cn\ndomain:example.org\nfull:www.example.com" : "geoip:private\ngeoip:ir\n192.168.0.0/16\n2001:db8::/32"}">${esc(d.values || "")}</textarea>
      <p class="field-hint">${isDomain ? "One per line: geosite:category, domain:example.com, full:host or keyword:word." : "One per line: geoip:country, IPv4/IPv6 address or CIDR range."}</p>
    </div>
    <label class="check-row"><input type="checkbox" id="route-enabled-input" ${d.enabled !== false ? "checked" : ""}><span>Rule Enabled</span></label>
  </div>`;
  const footer = `<div class="sheet-foot-row">
    <button type="button" class="btn btn-secondary" data-action="close-sheet">Cancel</button>
    <button type="button" class="btn btn-primary btn-grow" data-action="route-save">${icon("check", 16)} Save Rule</button>
  </div>`;
  presentSheet({ title: d.id ? "Rule Settings" : "Add Rule", subtitle: isDomain ? "Add Domain Rule" : "Add IP Rule", body, footer });
}

function captureRouteDraft() {
  const d = runtime.sheetState.routeDraft;
  if (!d) return null;
  const ta = qs("#route-values");
  if (ta) d.values = ta.value;
  const en = qs("#route-enabled-input");
  if (en) d.enabled = en.checked;
  return d;
}

export function setRouteDraft(key, value) {
  const d = captureRouteDraft();
  if (!d) return;
  if (key === "type" && d.type !== value) {
    // Values may be incompatible across domain/IP modes; keep text so the user does not lose it.
    d.type = value;
  } else {
    d[key] = value;
  }
  renderRouteEditSheet();
}

const DOMAIN_RE = /^(geosite:[a-z0-9-]+|domain:[a-z0-9._-]+|full:[a-z0-9._-]+|keyword:[^\s]+|regexp:.+|[a-z0-9]([a-z0-9-]*[a-z0-9])?(\.[a-z0-9]([a-z0-9-]*[a-z0-9])?)+)$/i;
const IP_RE = /^(geoip:[a-z0-9-]+|(\d{1,3}\.){3}\d{1,3}(\/\d{1,2})?|[0-9a-f:]+(\/\d{1,3})?)$/i;

function validateRouteValue(type, value) {
  if (type === "domain") {
    if (!DOMAIN_RE.test(value)) return false;
    if (value.includes(" ")) return false;
    return true;
  }
  if (!IP_RE.test(value)) return false;
  if (/^\d{1,3}(\.\d{1,3}){3}/.test(value)) {
    const parts = value.split("/")[0].split(".").map(Number);
    if (parts.some((n) => n > 255)) return false;
    if (value.includes("/") && Number(value.split("/")[1]) > 32) return false;
  }
  return true;
}

export function saveRouteRule() {
  const d = captureRouteDraft();
  if (!d) return;
  const values = String(d.values || "")
    .split(/\r?\n/)
    .map((v) => v.trim())
    .filter(Boolean);
  if (!values.length) {
    showToast(d.type === "domain" ? "Add at least one domain" : "Add at least one IP or CIDR", { type: "error" });
    return;
  }
  const invalid = values.find((v) => !validateRouteValue(d.type, v));
  if (invalid) {
    showToast(`Wrong ${d.type === "domain" ? "domain" : "IP"} rule: ${invalid}`, { type: "error" });
    return;
  }
  const rules = state.settings.routing.rules;
  if (d.id) {
    const target = rules.find((r) => r.id === d.id);
    if (!target) return;
    Object.assign(target, { type: d.type, tag: d.tag, values, enabled: d.enabled !== false });
  } else {
    rules.push({ id: uid("rule"), type: d.type, tag: d.tag, values, enabled: d.enabled !== false });
  }
  runtime.sheetState.routeDraft = null;
  saveState();
  closeSheet();
  showToast("Route rule saved.", { type: "success" });
  render();
}

/* ------------------------------ Route presets ------------------------------ */

export function openRoutePresetsSheet() {
  const body = `<div class="action-list">
    ${Object.entries(ROUTING_PRESETS)
      .map(
        ([key, preset]) => `<div class="preset-card static">
          <div class="preset-row-copy">
            <div class="preset-row-name">${esc(preset.name)} <span class="chip chip-type">${preset.rules.length} rules</span></div>
            <p class="setting-desc">${esc(preset.description)}</p>
            <div class="rule-values">${preset.rules
              .flatMap((r) => r.values)
              .slice(0, 6)
              .map((v) => `<code>${esc(v)}</code>`)
              .join("")}</div>
          </div>
          <button type="button" class="btn btn-primary btn-small" data-action="route-apply-preset" data-preset="${esc(key)}">Apply</button>
        </div>`
      )
      .join("")}
  </div>
  ${infoNote("Select a ruleset directly from the presets. Existing rules will be overwritten.", "books")}`;
  openSheet({ title: "Import Predefined Rulesets", subtitle: "White List, Black or Global starting points", body, className: "sheet-tall" });
}

export async function applyRoutePreset(presetKey) {
  const preset = ROUTING_PRESETS[presetKey];
  if (!preset) return;
  if (state.settings.routing.rules.length) {
    const ok = await openConfirm({
      title: "Replace Routing Rules?",
      message: `Apply "${preset.name}"? Existing rules will be overwritten.`,
      confirmLabel: "Apply Ruleset",
      tone: "danger",
      iconName: "books",
    });
    if (!ok) return;
  }
  state.settings.routing.rules = preset.rules.map((r) => ({
    id: uid("rule"),
    type: r.type,
    values: [...r.values],
    tag: r.tag,
    enabled: true,
  }));
  saveState();
  closeSheet();
  showToast(`${preset.name} ruleset applied.`, { type: "success" });
  render();
}

/* ------------------------------ Route import/export ------------------------ */

export function routesToText(rules = state.settings.routing.rules) {
  return rules
    .map((r) => `${r.enabled === false ? "# disabled " : ""}${r.type}:${(r.values || []).join(",")} -> ${r.tag}`)
    .join("\n");
}

export async function exportRoutesToClipboard() {
  const text = routesToText();
  if (!text.trim()) {
    showToast("No routing rules to export.", { type: "info" });
    return;
  }
  const ok = await copyText(text, "All Routes copied to clipboard");
  if (!ok) showToast("Exporting failed!", { type: "error" });
}

export function parseRoutesText(text) {
  const raw = String(text || "").trim();
  if (!raw) return { error: "Clipboard is empty!" };
  // JSON list of rules
  if (raw.startsWith("[") || raw.startsWith("{")) {
    try {
      const data = JSON.parse(raw);
      const list = Array.isArray(data) ? data : Array.isArray(data.rules) ? data.rules : null;
      if (!list) return { error: "Wrong route url" };
      const rules = [];
      for (const item of list) {
        if (!item || typeof item !== "object") return { error: "Wrong route url" };
        const type = item.type === "ip" ? "ip" : "domain";
        const tag = ["proxy", "direct", "block"].includes(item.tag) ? item.tag : "proxy";
        const values = (Array.isArray(item.values) ? item.values : String(item.values || "").split(/[,\n]/)).map((v) => String(v).trim()).filter(Boolean);
        if (!values.length || values.some((v) => !validateRouteValue(type, v))) return { error: "Wrong route url" };
        rules.push({ id: uid("rule"), type, values, tag, enabled: item.enabled !== false });
      }
      return { rules };
    } catch {
      return { error: "Wrong route url" };
    }
  }
  // Line based text: `domain:geosite:cn,domain:example.com -> direct` or `geosite:cn -> direct` or `geosite:cn,direct`
  const rules = [];
  for (const line of raw.split(/\r?\n/)) {
    const clean = line.trim();
    if (!clean) continue;
    let enabled = true;
    let body = clean;
    if (body.startsWith("#")) {
      if (/^#\s*disabled\b/i.test(body)) {
        enabled = false;
        body = body.replace(/^#\s*disabled\s*/i, "");
      } else {
        continue;
      }
    }
    let tag = "proxy";
    let left = body;
    const arrow = body.split(/\s*(?:->|=>|=)\s*/);
    if (arrow.length >= 2) {
      left = arrow[0];
      tag = arrow[1].trim().toLowerCase();
    } else if (body.includes(",")) {
      const parts = body.split(",").map((x) => x.trim());
      const last = parts[parts.length - 1].toLowerCase();
      if (["proxy", "direct", "block"].includes(last)) {
        tag = last;
        left = parts.slice(0, -1).join(",");
      }
    }
    if (!["proxy", "direct", "block"].includes(tag)) return { error: "Wrong route url" };
    let type = "domain";
    let valuesText = left;
    if (/^(domain|ip):/i.test(left)) {
      type = left.slice(0, left.indexOf(":")).toLowerCase();
      valuesText = left.slice(left.indexOf(":") + 1);
    }
    const values = valuesText.split(",").map((x) => x.trim()).filter(Boolean);
    if (!values.length || values.some((v) => !validateRouteValue(type, v))) return { error: "Wrong route url" };
    rules.push({ id: uid("rule"), type, values, tag, enabled });
  }
  if (!rules.length) return { error: "Wrong route url" };
  return { rules };
}

export async function importRoutesFromText(text, { announce = true } = {}) {
  const parsed = parseRoutesText(text);
  if (parsed.error) {
    showToast(parsed.error, { type: "error" });
    return false;
  }
  if (state.settings.routing.rules.length) {
    const ok = await openConfirm({
      title: "Import Routes?",
      message: `Import ${parsed.rules.length} rule${parsed.rules.length === 1 ? "" : "s"}? Existing rules will be overwritten.`,
      confirmLabel: "Import Rules",
      tone: "danger",
      iconName: "route",
    });
    if (!ok) return false;
  }
  state.settings.routing.rules = parsed.rules;
  saveState();
  if (announce) showToast(`${parsed.rules.length} route${parsed.rules.length === 1 ? "" : "s"} imported.`, { type: "success" });
  render();
  return true;
}

export function openRouteImportSheet() {
  const body = `<div class="sheet-form">
    <p class="field-hint">Paste a route URL, JSON list or line-based rules. Examples:</p>
    <pre class="code-block small">geosite:cn,domain:example.org -> direct
ip:geoip:private -> direct
{"type":"domain","values":["geosite:category-ads-all"],"tag":"block"}</pre>
    <div class="field">
      <label class="field-label" for="route-import-text">Routes</label>
      <textarea id="route-import-text" class="input textarea mono" rows="8" placeholder="domain:geosite:cn,domain:example.org -> direct" spellcheck="false"></textarea>
    </div>
    <p class="field-hint" id="route-import-error" role="alert"></p>
  </div>`;
  const footer = `<div class="sheet-foot-row">
    <button type="button" class="btn btn-secondary" data-action="close-sheet">Cancel</button>
    <button type="button" class="btn btn-primary btn-grow" data-action="route-import-submit">${icon("fileImport", 16)} Import Routes</button>
  </div>`;
  openSheet({ title: "Import Routes", subtitle: "From clipboard, JSON or rule list", body, footer, className: "sheet-tall" });
  requestAnimationFrame(() => qs("#route-import-text")?.focus());
}

export async function submitRouteImportSheet() {
  const ta = qs("#route-import-text");
  const errEl = qs("#route-import-error");
  const text = ta ? ta.value : "";
  if (!text.trim()) {
    if (errEl) errEl.textContent = "Clipboard is empty!";
    showToast("Clipboard is empty!", { type: "error" });
    return;
  }
  const parsed = parseRoutesText(text);
  if (parsed.error) {
    if (errEl) errEl.textContent = parsed.error;
    showToast(parsed.error, { type: "error" });
    return;
  }
  const ok = await importRoutesFromText(text, { announce: false });
  if (!ok) return;
  closeSheet();
  showToast(`${parsed.rules.length} route${parsed.rules.length === 1 ? "" : "s"} imported.`, { type: "success" });
}

/* --------------------------------- Geo add --------------------------------- */

export function openGeoAddSheet() {
  const body = `<form class="sheet-form" id="geo-form" data-form="geo" novalidate>
    <div class="field">
      <label class="field-label" for="geo-display">Asset Name</label>
      <input id="geo-display" class="input" type="text" name="displayName" placeholder="My Routing List" required autocomplete="off">
    </div>
    <div class="field">
      <label class="field-label" for="geo-file">File Name</label>
      <input id="geo-file" class="input mono" type="text" name="fileName" placeholder="custom.dat" required autocomplete="off" spellcheck="false">
      <p class="field-hint">Must end with .dat or .list.</p>
    </div>
    <div class="field">
      <label class="field-label" for="geo-url">Asset Url</label>
      <input id="geo-url" class="input mono" type="url" name="url" placeholder="https://example.com/custom.dat" required autocomplete="off" spellcheck="false">
      <p class="field-hint">The asset is registered locally in this UI-only build; no file is downloaded.</p>
    </div>
  </form>`;
  const footer = `<div class="sheet-foot-row">
    <button type="button" class="btn btn-secondary" data-action="close-sheet">Cancel</button>
    <button type="submit" form="geo-form" class="btn btn-primary btn-grow">${icon("plus", 16)} Add Asset</button>
  </div>`;
  openSheet({ title: "Add Geo Asset", subtitle: "Custom geoip / geosite database", body, footer });
}

export function submitGeoForm(form) {
  const fd = new FormData(form);
  const displayName = String(fd.get("displayName") || "").trim();
  const fileName = String(fd.get("fileName") || "").trim();
  const url = String(fd.get("url") || "").trim();
  if (!displayName || !fileName) {
    showToast("Asset name and file name are required", { type: "error" });
    return;
  }
  if (!/\.(dat|list)$/i.test(fileName)) {
    showToast("File name must end with .dat or .list", { type: "error" });
    return;
  }
  const custom = state.geoCustom || [];
  if ([...GEO_ASSETS, ...custom].some((a) => a.fileName.toLowerCase() === fileName.toLowerCase() || a.displayName.toLowerCase() === displayName.toLowerCase())) {
    showToast("Asset with this name already exists", { type: "error" });
    return;
  }
  try {
    const parsed = new URL(url);
    if (parsed.protocol !== "http:" && parsed.protocol !== "https:") throw new Error("bad");
  } catch {
    showToast("Asset Url must be a valid http(s) URL", { type: "error" });
    return;
  }
  state.geoCustom = custom;
  state.geoCustom.push({
    id: uid("geo"),
    fileName: sanitizeFilename(fileName),
    displayName,
    detail: "Custom geo asset",
    source: url,
    size: "—",
    updated: formatDate(Date.now()),
    kind: "custom",
  });
  saveState();
  closeSheet();
  showToast("Geo asset added.", { type: "success" });
  render();
}

/* --------------------------- Clipboard import sheet -------------------------- */

export function openClipboardImportSheet() {
  const body = `<div class="sheet-form">
    <p class="field-hint">Paste a share link (vless://, vmess://, trojan://, ss://, hy2://, wireguard://, ssh://, socks://, http://, pingtunnel://, dnstt://, masterdns://, chain://) or v2ray JSON config below.</p>
    <textarea id="clipboard-import-text" class="input textarea mono" rows="8" placeholder="vless://uuid@example.com:443?type=tcp&security=reality#Tokyo" spellcheck="false"></textarea>
    ${infoNote("System clipboard access was not available. Paste the copied text here with ⌘V / Ctrl+V.", "info")}
  </div>`;
  const footer = `<div class="sheet-foot-row">
    <button type="button" class="btn btn-secondary" data-action="close-sheet">Cancel</button>
    <button type="button" class="btn btn-primary btn-grow" data-action="clipboard-import-submit">${icon("filePlus", 16)} Import Config</button>
  </div>`;
  openSheet({ title: "Import from Clipboard", subtitle: "Paste config text", body, footer });
}

/* ------------------------------- Diagnostics -------------------------------- */

const DIAG_ROUTES = [
  ["default", "0.0.0.0/0", "en0", "192.168.1.1"],
  ["127.0.0.1", "127.0.0.1/32", "lo0", "link#1"],
  ["192.168.1.0/24", "192.168.1.0/24", "en0", "link#6"],
  ["224.0.0.0/4", "224.0.0.0/4", "en0", "link#6"],
];

const DIAG_PROXY = [
  ["Auto Proxy Configuration", "Disabled"],
  ["HTTP Proxy", "Not configured"],
  ["HTTPS Proxy", "Not configured"],
  ["SOCKS Proxy", "Not configured"],
  ["Proxy Auto-Config (PAC)", "Not configured"],
];

export function openDiagSheet(kind) {
  if (kind === "system-proxy") {
    const body = `<div class="card list-card">
        ${DIAG_PROXY.map(
          ([k, v], i) => `${i ? `<div class="divider"></div>` : ""}<div class="kv-row"><span>${esc(k)}</span><span class="kv-value">${esc(v)}</span></div>`
        ).join("")}
      </div>
      ${infoNote("No system proxy settings found.", "info")}
      <div class="sheet-actions">
        <button type="button" class="btn btn-secondary" data-action="diag-refresh" data-kind="system-proxy">${icon("refresh", 15)} Refresh</button>
        <button type="button" class="btn btn-primary btn-grow" data-action="close-sheet">Done</button>
      </div>`;
    openSheet({ title: "System Proxy Details", subtitle: "System Proxy Settings", body });
    return;
  }
  if (kind === "routing") {
    const server = selectedServer();
    const rows = [...DIAG_ROUTES];
    if (runtime.connected && server) {
      rows.unshift([`${server.address}/32`, `${server.address}/32`, "utun4", "link#14"]);
      rows.push(["default", "0.0.0.0/0", "utun4", "link#14"]);
    }
    const text = rows.map(([dest, mask, iface, gw]) => `${dest.padEnd(26)} ${mask.padEnd(22)} ${iface.padEnd(8)} ${gw}`).join("\n");
    const body = `<div class="card pad-card">
        <div class="route-table-head"><span>Destination</span><span>Mask / Prefix</span><span>Interface</span><span>Gateway</span></div>
        ${rows.map(([dest, mask, iface, gw]) => `<div class="route-table-row"><span class="mono">${esc(dest)}</span><span class="mono">${esc(mask)}</span><span class="mono">${esc(iface)}</span><span class="mono">${esc(gw)}</span></div>`).join("")}
      </div>
      ${runtime.connected ? infoNote("VPN tunnel routes are active. Traffic to the default route is handled by the tunnel interface.", "shield") : infoNote("VPN is disconnected. Only device routes are shown.", "info")}
      <div class="sheet-actions">
        <button type="button" class="btn btn-secondary" data-action="copy-text" data-value="${esc(text)}" data-toast="Copied!">${icon("copy", 15)} Copy Table</button>
        <button type="button" class="btn btn-primary btn-grow" data-action="close-sheet">Done</button>
      </div>`;
    openSheet({ title: "Device Routing Table", subtitle: "VPN routes and device routing table", body, className: "sheet-tall" });
    return;
  }
  if (kind === "config-files") {
    const server = selectedServer();
    const config = {
      outbounds: server
        ? [{ protocol: server.protocol, settings: { address: server.address, port: server.port, ...(server.uuid ? { id: server.uuid } : {}), ...(server.password ? { password: "••••••" } : {}) }, streamSettings: { network: server.network || "tcp", security: server.security || "none", ...(server.sni ? { tlsSettings: { serverName: server.sni, fingerprint: server.fingerprint || "chrome" } } : {}) } }]
        : [],
      routing: { domainStrategy: state.settings.routing.domainStrategy, rules: state.settings.routing.rules },
      dns: { queryStrategy: state.settings.dns.queryStrategy, servers: state.settings.dns.servers.map((d) => ({ name: d.name, url: d.url, scope: d.scope })) },
    };
    const text = JSON.stringify(config, null, 2);
    const body = `<div class="card pad-card">
        <div class="backup-head"><span class="tile tile-amber">${icon("fileImport", 17)}</span><div class="backup-copy"><div class="backup-name">config.json</div><div class="backup-meta">Generated core configuration (bundled dns + routing)</div></div></div>
        <pre class="code-block small config-preview">${esc(text)}</pre>
        <div class="btn-row"><button type="button" class="btn btn-secondary btn-small" data-action="copy-text" data-value="${esc(text)}" data-toast="Copied!">${icon("copy", 14)} Copy config.json</button><button type="button" class="btn btn-soft btn-small" data-action="diag-config-download">${icon("download", 14)} Save File</button></div>
      </div>
      ${infoNote("These files are generated locally for inspection. No VPN core runs in this UI-only build.", "info")}`;
    openSheet({ title: "Config Files", subtitle: "Generated core configuration files", body, className: "sheet-tall" });
    return;
  }
  if (kind === "crash-logs") {
    const crashes = runtime.crashLogs || [];
    const body = crashes.length
      ? `<div class="card log-viewer">${crashes.map((c) => `<div class="log-line"><span class="log-time">${esc(formatDateTime(c.ts))}</span><span class="log-text">${esc(c.text)}</span></div>`).join("")}</div>`
      : `<div class="card">${emptyState({ iconName: "success", title: "No crash logs found", text: "The core has not reported any crashes on this device." })}</div>`;
    const footer = `<div class="sheet-foot-row">
      ${crashes.length ? `<button type="button" class="btn btn-danger-soft" data-action="diag-crash-clear">${icon("trash", 15)} Clear Logs</button>` : ""}
      <button type="button" class="btn btn-primary btn-grow" data-action="close-sheet">Done</button>
    </div>`;
    openSheet({ title: "Core Crash Logs", subtitle: "Inspect crash reports saved by the core", body, footer });
    return;
  }
}

/* ---------------------------------- Docs ----------------------------------- */

const DOCS = {
  rate: {
    title: "Rate V2Box",
    iconName: "success",
    body: `<div class="doc-body">
      <div class="rate-stars" aria-hidden="true">${Array.from({ length: 5 }).map(() => `<span>★</span>`).join("")}</div>
      <h3>Enjoying V2Box?</h3>
      <p>Your rating helps other people discover the app and helps us keep improving protocols, routing and the interface.</p>
      <p class="field-hint">Ratings are simulated in this UI-only build.</p>
      <button type="button" class="btn btn-primary btn-block" data-action="doc-rate-submit">${icon("success", 16)} Rate 5 Stars</button>
    </div>`,
  },
  privacy: {
    title: "Privacy Policy",
    iconName: "lock",
    body: `<div class="doc-body">
      <h3>Your data stays on this device</h3>
      <p>V2Box is a local-first client. Configurations, subscriptions, routing rules, DNS settings, logs and backups are stored locally in the app's storage on this device.</p>
      <h3>No tracking</h3>
      <p>This UI-only build contains no analytics, advertising SDKs, VPN engine, tunnel or network backend. Connection status, pings, resolved IPs and traffic counters are local simulations.</p>
      <h3>Subscriptions</h3>
      <p>When the optional HWID header is enabled, the device ID is prepared for subscription requests. Subscription content is never uploaded anywhere by this build.</p>
      <h3>Exports</h3>
      <p>Lock &amp; Share files (.v2box) are generated on-device. Passwords are stored as one-way hashes inside the exported document.</p>
    </div>`,
  },
  terms: {
    title: "Terms of Use",
    iconName: "fileImport",
    body: `<div class="doc-body">
      <h3>Acceptable use</h3>
      <p>You are responsible for how you use configurations, subscription links and exported files, and for complying with the laws that apply to you.</p>
      <h3>No warranty</h3>
      <p>This UI-only build is provided for interface evaluation. It does not establish a VPN connection or route any network traffic, and is provided “as is” without warranties of any kind.</p>
      <h3>Limitations</h3>
      <p>Wireless, cellular, location, certificate and iCloud features are simulated. Locking a subscription is a local state change that disables editing and sharing for that group.</p>
    </div>`,
  },
  publickey: {
    title: "Public Key",
    iconName: "key",
    body: `<div class="doc-body">
      <h3>Lock files to specific devices</h3>
      <p>Sellers use this key to make files only this device can open. Share your public key with the sender, and add it to <strong>Recipient public keys</strong> in Lock &amp; Share.</p>
      <p>You can also allow devices by Device ID (HWID) or protect the file with a password and an expiry date.</p>
      <div class="mono-box small mono-break">${esc(state.device?.publicKey || "Unavailable")}</div>
      <button type="button" class="btn btn-secondary btn-small" data-action="copy-text" data-value="${esc(state.device?.publicKey || "")}" data-toast="Copied!">${icon("copy", 14)} Copy Public Key</button>
    </div>`,
  },
};

const EXTERNAL_URLS = {
  telegram: "https://t.me/v2box",
  support: "https://t.me/v2box",
  website: "https://v2box.app",
};

export function openDocSheet(target, opts = {}) {
  if (DOCS[target]) {
    const doc = DOCS[target];
    openSheet({ title: doc.title, body: doc.body });
    return;
  }
  const url = opts.url || EXTERNAL_URLS[target] || (/^https?:\/\//i.test(target || "") ? target : EXTERNAL_URLS.telegram);
  const body = `<div class="doc-body">
    <h3>${esc(opts.title || "External Link")}</h3>
    <div class="mono-box small mono-break">${esc(url)}</div>
    <p class="field-hint">Opens in your default browser. You can also copy the address.</p>
    <div class="sheet-actions">
      <button type="button" class="btn btn-secondary" data-action="copy-text" data-value="${esc(url)}" data-toast="Copied!">${icon("copy", 15)} Copy URL</button>
      <button type="button" class="btn btn-primary btn-grow" data-action="doc-open-external" data-url="${esc(url)}">${icon("external", 15)} Open in Browser</button>
    </div>
  </div>`;
  openSheet({ title: opts.title || (target === "telegram" ? "Telegram Community" : "External Link"), subtitle: url, body });
}

export function openExternalUrl(url) {
  try {
    const win = window.open(url, "_blank", "noopener,noreferrer");
    if (win) {
      showToast("Opened in your browser.", { type: "info", iconName: "external" });
      return;
    }
  } catch {
    // fall through
  }
  copyText(url, "Link copied to clipboard").then((ok) => {
    if (!ok) showToast("Could not open the link. Copy it manually.", { type: "error" });
  });
}

/* --------------------------------- Scanner --------------------------------- */

export function openScannerSheet() {
  const body = `<div class="scanner-sheet">
    <div class="scanner-stage" aria-hidden="true">
      <span class="scanner-corner tl"></span><span class="scanner-corner tr"></span>
      <span class="scanner-corner bl"></span><span class="scanner-corner br"></span>
      ${icon("qr", 76)}
      <span class="scanner-line"></span>
    </div>
    <h3 class="scanner-title">Scan or select from photos</h3>
    <p class="scanner-text">Pick a screenshot or photo containing a QR code. The image is decoded locally on this device — nothing is uploaded.</p>
    <div class="scanner-actions">
      <button type="button" class="btn btn-primary btn-grow" data-action="scanner-pick-photo">${icon("fileImport", 16)} Choose from Photos</button>
    </div>
    ${infoNote("Camera scanning is unavailable in this desktop build. Use a photo containing the QR code, or paste the QR link below.", "info")}
    <div class="field">
      <label class="field-label" for="scanner-manual-text">QR Link or Content</label>
      <textarea id="scanner-manual-text" class="input textarea mono" rows="4" placeholder="vless://… or subscription URL" spellcheck="false"></textarea>
    </div>
    <div class="sheet-actions">
      <button type="button" class="btn btn-secondary" data-action="close-sheet">Cancel</button>
      <button type="button" class="btn btn-primary btn-grow" data-action="scanner-import-text">${icon("scan", 16)} Import QR Content</button>
    </div>
  </div>`;
  openSheet({ title: "Scan QR Code", subtitle: "Select from photos or paste content", body });
}

export async function decodeQrFromFile(file) {
  const dataUrl = await readFileDataURL(file);
  const img = new Image();
  await new Promise((resolve, reject) => {
    img.onload = resolve;
    img.onerror = () => reject(new Error("image"));
    img.src = dataUrl;
  });
  const maxSide = 1600;
  const scale = Math.min(1, maxSide / Math.max(img.naturalWidth || img.width, img.naturalHeight || img.height));
  const w = Math.max(1, Math.round((img.naturalWidth || img.width) * scale));
  const h = Math.max(1, Math.round((img.naturalHeight || img.height) * scale));
  const canvas = document.createElement("canvas");
  canvas.width = w;
  canvas.height = h;
  const ctx = canvas.getContext("2d", { willReadFrequently: true });
  ctx.fillStyle = "#ffffff";
  ctx.fillRect(0, 0, w, h);
  ctx.drawImage(img, 0, 0, w, h);
  const imageData = ctx.getImageData(0, 0, w, h);
  const result = jsQR(imageData.data, w, h, { inversionAttempts: "attemptBoth" });
  return result?.data || "";
}

/* ------------------------------- Update flow ------------------------------- */

export function openUpdateFlowSheet() {
  runtime.sheetState.updateStyle = state.prefs.navStyle || "glassy";
  runtime.sheetState.migrationActive = false;
  renderUpdateStyleSheet();
}

function styleCard(style, title, image, desc, selected) {
  return `<button type="button" class="style-card ${selected ? "is-selected" : ""}" data-action="update-style" data-value="${style}" aria-pressed="${selected}">
    <span class="style-art"><img src="${image}" width="1314" height="700" alt="${esc(title)} navigation layout preview"></span>
    <span class="style-copy">
      <span class="style-name">${esc(title)} ${selected ? `<span class="style-check">${icon("check", 13)}</span>` : ""}</span>
      <span class="style-desc">${esc(desc)}</span>
    </span>
  </button>`;
}

export function renderUpdateStyleSheet() {
  const selected = runtime.sheetState.updateStyle || "glassy";
  const body = `<div class="update-sheet">
    <div class="update-hero">
      <img src="/assets/icon-pro.png" width="72" height="72" alt="" class="update-icon">
      <div>
        <h2 class="update-title">V2Box Has Been Updated!</h2>
        <p class="update-lead">We've added a brand-new user interface design. Choose your default display style below.</p>
      </div>
    </div>
    <div class="style-grid">
      ${styleCard("legacy", "Legacy", "/assets/layout-legacy.png", "Connection slider and a classic three-tab bar.", selected === "legacy")}
      ${styleCard("glassy", "Glassy", "/assets/layout-glassy.png", "Floating power button and a compact glass tab bar.", selected === "glassy")}
    </div>
    ${infoNote("You can switch between Legacy and Glassy at any time in Settings → Appearance.", "info")}
    <button type="button" class="btn btn-soft btn-block" data-action="update-preview-migration">${icon("refresh", 15)} Preview Legacy Data Migration</button>
  </div>`;
  const footer = `<div class="sheet-foot-row">
    <button type="button" class="btn btn-secondary" data-action="close-sheet">Not Now</button>
    <button type="button" class="btn btn-primary btn-grow" data-action="update-continue">Continue ${icon("chevronRight", 16)}</button>
  </div>`;
  presentSheet({
    title: "What's New",
    subtitle: "V2Box 10.2.2",
    body,
    footer,
    className: "sheet-tall",
    onClose: () => {
      runtime.sheetState.migrationActive = false;
    },
  });
}

const MIGRATION_STEPS = [
  { text: "Migrating preferences", result: "done" },
  { text: "Reading legacy DNS list", result: "4 DNS entries migrated" },
  { text: "Reading legacy route list", result: "4 route rules migrated" },
  { text: "Reading CoreData", result: "Local configs found" },
  { text: "Reading subscriptions", result: "2 subscriptions migrated" },
  { text: "Reading old server list", result: "8 configs migrated" },
];

export function startMigrationPreview() {
  runtime.sheetState.migrationStep = 0;
  runtime.sheetState.migrationActive = true;
  runtime.sheetState.migrationComplete = false;
  runtime.sheetState.migrationMode = "preview";
  renderMigrationSheet();
  scheduleMigrationTick();
}

export function startUpdateMigration() {
  const style = runtime.sheetState.updateStyle || "glassy";
  if (state.prefs.navStyle !== style) {
    state.prefs.navStyle = style;
    saveState();
  }
  runtime.sheetState.migrationStep = 0;
  runtime.sheetState.migrationActive = true;
  runtime.sheetState.migrationComplete = false;
  runtime.sheetState.migrationMode = "update";
  renderMigrationSheet();
  scheduleMigrationTick();
}

function patchMigrationBody(step) {
  const body = qs("#migration-body");
  if (!body) {
    renderMigrationSheet();
    return;
  }
  const rows = qsa(".migration-row", body);
  rows.forEach((row, i) => {
    const done = i < step;
    const active = i === step;
    row.classList.toggle("is-done", done);
    row.classList.toggle("is-active", active);
    const ico = qs(".migration-ico", row);
    if (ico) ico.innerHTML = done ? icon("check", 14) : active ? icon("spinner", 14, "spin") : icon("clock", 14);
    const copy = qs(".migration-copy", row);
    if (!copy) return;
    let result = qs(".migration-result", row);
    if (done && MIGRATION_STEPS[i]?.result) {
      if (!result) {
        result = document.createElement("span");
        result.className = "migration-result";
        copy.appendChild(result);
      }
      result.textContent = MIGRATION_STEPS[i].result;
    } else if (result) {
      result.remove();
    }
  });
  const total = Math.max(1, MIGRATION_STEPS.length);
  const bar = qs(".migration-progress > span", body);
  if (bar) bar.style.width = `${Math.round((Math.min(step, total) / total) * 100)}%`;
  const footBtn = qs('.sheet-foot [data-action="migration-skip"]');
  if (footBtn && runtime.sheetState.migrationMode === "preview") {
    footBtn.textContent = step >= total ? "Done" : "Skip Preview";
  }
}

function scheduleMigrationTick() {
  const mode = runtime.sheetState.migrationMode;
  const step = runtime.sheetState.migrationStep || 0;
  if (!runtime.sheetState.migrationActive || step >= MIGRATION_STEPS.length) {
    if (runtime.sheetState.migrationActive && mode === "update") {
      runtime.sheetState.migrationComplete = true;
      runtime.sheetState.migrationActive = false;
      renderMigrationSheet();
      render();
    }
    return;
  }
  runtime.migrationTimer = setTimeout(() => {
    if (!runtime.sheetState.migrationActive) return;
    if (!qs("#migration-body")) return;
    runtime.sheetState.migrationStep = (runtime.sheetState.migrationStep || 0) + 1;
    const nowStep = runtime.sheetState.migrationStep;
    if (nowStep >= MIGRATION_STEPS.length && mode === "update") {
      runtime.sheetState.migrationActive = false;
      runtime.sheetState.migrationComplete = true;
      renderMigrationSheet();
      render();
      return;
    }
    patchMigrationBody(nowStep);
    scheduleMigrationTick();
  }, 520);
}

function migrationBodyHtml() {
  const step = runtime.sheetState.migrationStep || 0;
  const complete = runtime.sheetState.migrationComplete;
  const mode = runtime.sheetState.migrationMode;
  if (complete) {
    return `<div class="migration-body" id="migration-body">
      <div class="migration-hero">
        <span class="migration-ring complete">${icon("check", 34)}</span>
        <h2>Migration Complete</h2>
        <p>All your data has been transferred to the new system.</p>
        <p class="field-hint">Please keep the app open.</p>
        <span class="chip chip-good">This only happens once.</span>
      </div>
      <div class="card pad-card migration-summary">
        <div class="kv-row"><span>Preferences</span><span class="kv-value">${esc(state.prefs.navStyle === "legacy" ? "Legacy" : "Glassy")} layout</span></div>
        <div class="divider"></div>
        <div class="kv-row"><span>DNS Servers</span><span class="kv-value">${state.settings.dns.servers.length} migrated</span></div>
        <div class="divider"></div>
        <div class="kv-row"><span>Routing Rules</span><span class="kv-value">${state.settings.routing.rules.length} migrated</span></div>
        <div class="divider"></div>
        <div class="kv-row"><span>Subscriptions</span><span class="kv-value">${state.groups.filter((g) => g.type === "subscription").length} migrated</span></div>
        <div class="divider"></div>
        <div class="kv-row"><span>Configurations</span><span class="kv-value">${state.servers.length} migrated</span></div>
      </div>
    </div>`;
  }
  const shown = MIGRATION_STEPS.map((s, i) => {
    const isDone = i < step;
    const isActive = i === step;
    return `<div class="migration-row ${isDone ? "is-done" : isActive ? "is-active" : ""}">
      <span class="migration-ico">${isDone ? icon("check", 14) : isActive ? icon("spinner", 14, "spin") : icon("clock", 14)}</span>
      <span class="migration-copy"><span class="migration-text">${esc(s.text)}</span>${isDone ? `<span class="migration-result">${esc(s.result)}</span>` : ""}</span>
    </div>`;
  }).join("");
  return `<div class="migration-body" id="migration-body">
    <div class="migration-hero">
      <span class="migration-ring">${icon("database", 30)}</span>
      <h2>${mode === "preview" ? "Migration Preview" : "Migrating Your Data"}</h2>
      <p>${mode === "preview" ? "This preview shows the one-time migration older installs run when upgrading to the new design." : "Reading your previous V2Box data. Please keep the app open."}</p>
      <div class="migration-progress"><span style="width:${Math.round((step / MIGRATION_STEPS.length) * 100)}%"></span></div>
    </div>
    <div class="migration-list">${shown}</div>
  </div>`;
}

function renderMigrationSheet() {
  const complete = runtime.sheetState.migrationComplete;
  const isPreview = runtime.sheetState.migrationMode === "preview";
  const footer = `<div class="sheet-foot-row">
    ${complete
      ? `<button type="button" class="btn btn-primary btn-grow" data-action="migration-finish">${isPreview ? "Done" : "Start Using V2Box"}</button>`
      : `<button type="button" class="btn btn-secondary" data-action="migration-skip">${isPreview ? ((runtime.sheetState.migrationStep || 0) >= MIGRATION_STEPS.length ? "Done" : "Skip Preview") : "Skip Animation"}</button>`}
  </div>`;
  updateSheet({
    title: complete ? "Migration Complete" : isPreview ? "Migration Preview" : "Migrating Your Data",
    subtitle: complete ? "All your data has been transferred to the new system." : isPreview ? "Legacy data migration simulation" : "One-time upgrade step",
    body: migrationBodyHtml(),
    footer,
  });
}

export function skipMigrationPreview() {
  if (runtime.migrationTimer) clearTimeout(runtime.migrationTimer);
  const mode = runtime.sheetState.migrationMode;
  runtime.sheetState.migrationActive = false;
  if (mode === "preview") {
    runtime.sheetState.migrationComplete = false;
    runtime.sheetState.migrationActive = false;
    renderUpdateStyleSheet();
    return;
  }
  runtime.sheetState.migrationComplete = true;
  renderMigrationSheet();
  render();
}

export function finishMigrationSheet() {
  if (runtime.migrationTimer) clearTimeout(runtime.migrationTimer);
  runtime.sheetState.migrationActive = false;
  runtime.sheetState.migrationComplete = false;
  runtime.sheetState.migrationMode = "";
  closeSheet();
  render();
}

/* ----------------------------- Password prompt ----------------------------- */

export function openPasswordPromptSheet(bundle, onUnlocked) {
  runtime.sheetState.pendingBundle = bundle;
  const body = `<form class="sheet-form" id="password-form" data-form="password" novalidate>
    <div class="card pad-card password-banner">
      <span class="tile tile-amber">${icon("lock", 18)}</span>
      <div>
        <strong>Encrypted Config</strong>
        <p class="setting-desc">This .v2box file is password protected. Enter the password to decrypt and import the configurations.</p>
      </div>
    </div>
    ${bundle.note ? infoNote(`Note from the configuration creator: ${esc(bundle.note)}`, "info") : ""}
    <div class="field">
      <label class="field-label" for="password-input">Enter password</label>
      <div class="input-with-icon">
        <input id="password-input" class="input" type="password" placeholder="Enter password" autocomplete="current-password" data-autofocus>
        <button type="button" class="input-icon-btn" data-action="toggle-password" aria-label="Show password">${icon("eye", 17)}</button>
      </div>
    </div>
    <p class="field-hint form-error" id="password-error" role="alert"></p>
  </form>`;
  const footer = `<div class="sheet-foot-row">
    <button type="button" class="btn btn-secondary" data-action="password-cancel">Cancel</button>
    <button type="submit" form="password-form" id="password-submit" class="btn btn-primary btn-grow">${icon("unlock", 16)} Unlock &amp; Import</button>
  </div>`;
  openSheet({ title: "Encrypted Config", subtitle: "Password required", body, footer, onClose: () => {
    runtime.sheetState.pendingBundle = null;
  } });
  requestAnimationFrame(() => qs("#password-input")?.focus());
}

export async function submitPasswordForm(form, bundle) {
  const input = qs("#password-input");
  const errEl = qs("#password-error");
  const password = input ? input.value : "";
  if (!password) {
    if (errEl) errEl.textContent = "Enter the file password to continue.";
    input?.focus();
    return;
  }
  const btn = qs("#password-submit");
  if (btn) {
    btn.disabled = true;
    btn.innerHTML = `${icon("spinner", 16, "spin")} Unlocking…`;
  }
  try {
    const res = await importBundle(bundle, { password });
    const note = res.note ? `Note from the configuration creator: ${res.note}` : "";
    closeSheet();
    showToast(res.count === 1 ? "Imported successfully" : "Configs Imported.", { type: "success" });
    if (note) setTimeout(() => showToast(note, { type: "info", iconName: "info", duration: 4200 }), 300);
    runtime.sheetState.pendingBundle = null;
    render();
  } catch (err) {
    if (btn) {
      btn.disabled = false;
      btn.innerHTML = `${icon("unlock", 16)} Unlock &amp; Import`;
    }
    const code = err?.code;
    const msg = code === "incorrectPassword" ? "Incorrect password" : String(err?.message || "Importing failed!");
    if (code === "incorrectPassword") {
      if (errEl) errEl.textContent = "Incorrect password. Check the password and try again.";
      input?.select?.();
      showToast("Incorrect password", { type: "error" });
    } else {
      closeSheet();
      showToast(mapBundleError(err), { type: "error" });
    }
  }
}

export function mapBundleError(err) {
  const msg = String(err?.message || "");
  const code = err?.code;
  if (code === "magic" || msg.includes("Magic")) return "Magic signature mismatch";
  if (code === "expired" || msg.includes("expired")) return "This export file has expired";
  if (code === "device" || msg.includes("authorized")) return "This device is not authorized to open this file";
  if (code === "damaged" || msg.includes("damaged")) return "This file is damaged or was changed";
  if (code === "incorrectPassword") return "Incorrect password";
  if (code === "empty") return "This file has no configs this app can import";
  if (code === "recipientsNeedNewFormat") return "Recipient keys need the new file format. Turn off “Compatible with older apps”.";
  if (code === "invalidRecipientKey") return "One of the keys is not a valid public key";
  if (msg.includes("Recipients need")) return "Recipient keys need the new file format. Turn off “Compatible with older apps”.";
  if (msg.includes("valid public key")) return "One of the keys is not a valid public key";
  return "Importing failed!";
}
