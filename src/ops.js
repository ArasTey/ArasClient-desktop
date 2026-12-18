import {
  state,
  saveState,
  resetState,
  addLog,
  groupById,
  selectedServer,
  serverById,
  serversInGroup,
} from "./store.js";
import { ensureDevice, ensureLogs } from "./state.js";
import { createEmptyServer, PROTOCOLS } from "./data.js";
import { clone, uid, formatDate, sanitizeFilename } from "./lib/dom.js";
import { b64Encode, b64Decode, buildUri, parseImportedText } from "./lib/uri.js";
import { showToast, copyText, downloadText } from "./ui.js";
import { runtime, render } from "./runtime.js";

export function ensureStateShape() {
  ensureDevice();
  ensureLogs();
  if (!state.logs) state.logs = { access: [], error: [], dns: [] };
  if (!state.backups) state.backups = [];
  if (!state.geoCustom) state.geoCustom = [];
  if (!state.settings) state.settings = createDefaultSettingsSafe();
  if (!state.settings.routing) state.settings.routing = { enabled: true, domainStrategy: "IPIfNonMatch", defaultTag: "proxy", routeOnly: true, fragment: false, appleOnDirect: false, rules: [] };
  if (!Array.isArray(state.settings.routing.rules)) state.settings.routing.rules = [];
  if (!state.settings.dns) state.settings.dns = { defaultDns: "", servers: [] };
  if (!Array.isArray(state.settings.dns.servers)) state.settings.dns.servers = [];
  if (!Array.isArray(state.settings.onDemandRules)) state.settings.onDemandRules = [];
  if (!state.prefs) state.prefs = { theme: "system", navStyle: "glassy", legacySlider: true, appIcon: "v2box", fabSize: "medium", fabFixed: true, fabOnlyHome: false, proUnlocked: true };
}

function createDefaultSettingsSafe() {
  return {
    smartConnect: true, stopOnSleep: true, preferIpv6: false, mux: true, xudp: true, xhttpOptimization: "normal",
    memoryLimit: 256, killSwitch: false, enforceRoutes: false, includeAllNetworks: false, includeLocalNetworks: true,
    includeAPNs: false, includeCellularServices: false, useXrayTun: true, persistTunnel: true, onDemand: false,
    onDemandRules: [], showAnnouncements: true, sendHwid: true, lanSharing: false, shareProxy: false,
    socksPort: 10808, httpPort: 10807, proxyInterface: "en0", combineWifiCellular: false, combineMode: "auto",
    wifiRatio: 60, autoSync: false, syncServers: false,
    speedTest: { timeout: 10, endpoint: "speed.cloudflare.com", concurrency: 4, method: "connection" },
    sortBy: "default", dns: { defaultDns: "", servers: [] }, routing: { enabled: true, rules: [] },
    logLevel: "warning", accessLog: true, errorLog: true, dnsLog: false,
  };
}

export function hwid() {
  return ensureDevice().hwid;
}

export function ensureDefaultPing() {
  for (const server of state.servers) {
    if (server.ping === undefined) server.ping = null;
  }
}

export function uniqueRemark(base, ignoreId = null) {
  const clean = String(base || "Config").trim() || "Config";
  const taken = new Set(state.servers.filter((s) => s.id !== ignoreId).map((s) => String(s.remark).toLowerCase()));
  if (!taken.has(clean.toLowerCase())) return clean;
  let i = 2;
  while (taken.has(`${clean} (${i})`.toLowerCase())) i += 1;
  return `${clean} (${i})`;
}

export function addImportedServers(servers, { groupId = "local", announce = true } = {}) {
  const added = [];
  const now = Date.now();
  for (const raw of servers) {
    const server = {
      ...createEmptyServer(raw.protocol || "vless"),
      ...raw,
      id: uid("server"),
      groupId,
      remark: uniqueRemark(raw.remark || `${PROTOCOLS[raw.protocol]?.label || "Config"} config`),
      flag: raw.flag || "🌐",
      ping: raw.ping === undefined ? null : raw.ping,
      createdAt: now,
      selected: false,
    };
    delete server.connected;
    state.servers.push(server);
    added.push(server);
  }
  saveState();
  if (added.length) runtime.expandedGroups[groupId] = true;
  if (announce) {
    if (added.length === 1) showToast("Imported successfully", { type: "success" });
    else showToast("Configs Imported.", { type: "success" });
  }
  return added;
}

export function importFromText(text, { origin = "clipboard" } = {}) {
  const trimmed = String(text ?? "").trim();
  if (!trimmed) {
    showToast(origin === "clipboard" ? "Clipboard is empty!" : "No Config Selected!", { type: "error" });
    return { count: 0 };
  }
  let parsed;
  try {
    parsed = parseImportedText(trimmed);
  } catch (err) {
    const message = String(err.message || "");
    if (message.toLowerCase().includes("json")) showToast("Wrong v2ray json!", { type: "error" });
    else if (message.toLowerCase().includes("uri")) showToast("Wrong v2ray uri!", { type: "error" });
    else showToast("Importing failed!", { type: "error" });
    return { count: 0, error: message };
  }
  if (!parsed.length) {
    showToast("Wrong v2ray uri!", { type: "error" });
    return { count: 0 };
  }
  const added = addImportedServers(parsed, { groupId: "local", announce: false });
  if (origin === "qr") {
    showToast("QR Code imported successfully", { type: "success" });
  } else if (added.length === 1) {
    showToast("Imported successfully", { type: "success" });
  } else {
    showToast("Configs Imported.", { type: "success" });
  }
  addLog("access", `imported ${added.length} config(s) via ${origin}`);
  render();
  return { count: added.length, servers: added };
}

export function addOrUpdateServer(draft, { editingId = null, groupId = "local", announce = "Imported successfully" } = {}) {
  const duplicate = state.servers.find(
    (s) => s.id !== editingId && String(s.remark).trim().toLowerCase() === String(draft.remark || "").trim().toLowerCase()
  );
  if (duplicate) {
    showToast("Remark already exists! Please choose another one.", { type: "error" });
    return null;
  }
  if (editingId) {
    const existing = serverById(editingId);
    if (!existing) return null;
    const wasSelected = existing.selected;
    Object.assign(existing, draft, { id: editingId, groupId: existing.groupId, selected: wasSelected });
    saveState();
    if (announce) showToast("Configuration saved.", { type: "success" });
    render();
    return existing;
  }
  const now = Date.now();
  const server = {
    ...createEmptyServer(draft.protocol || "vless"),
    ...draft,
    id: uid("server"),
    groupId,
    flag: draft.flag || "🌐",
    ping: null,
    selected: false,
    createdAt: now,
  };
  state.servers.push(server);
  saveState();
  runtime.expandedGroups[groupId] = true;
  if (announce) showToast(announce, { type: "success" });
  render();
  return server;
}

export function selectServer(id, { silent = false } = {}) {
  const server = serverById(id);
  if (!server) return;
  const group = groupById(server.groupId);
  if (group?.locked) {
    showToast("This subscription is locked and cannot be modified.", { type: "error" });
    return;
  }
  if (server.selected) {
    if (!silent) showToast("Server Changed!", { type: "success" });
    return;
  }
  for (const s of state.servers) s.selected = s.id === id;
  saveState();
  if (runtime.connected) reloadConnection();
  if (!silent) showToast("Server Changed!", { type: "success" });
  render();
}

export function deleteServer(id) {
  const server = serverById(id);
  if (!server) return;
  const group = groupById(server.groupId);
  if (group?.locked) {
    showToast("This subscription is locked and cannot be modified.", { type: "error" });
    return;
  }
  state.servers = state.servers.filter((s) => s.id !== id);
  saveState();
  showToast("Config removed.", { type: "success" });
  render();
}

export function serverPingValue(id) {
  return serverById(id)?.ping ?? null;
}

export function pingServer(id) {
  const server = serverById(id);
  if (!server) return;
  if (runtime.pinging[id]) return;
  runtime.pinging[id] = true;
  render();
  const delay = 420 + Math.random() * 520;
  setTimeout(() => {
    delete runtime.pinging[id];
    const target = serverById(id);
    if (target) {
      let ping;
      const r = Math.random();
      if (r < 0.06) ping = null;
      else if (r < 0.55) ping = Math.round(32 + Math.random() * 68);
      else if (r < 0.85) ping = Math.round(101 + Math.random() * 99);
      else ping = Math.round(201 + Math.random() * 180);
      target.ping = ping;
      target.pingAt = Date.now();
      if (ping === null) showToast("timeout", { type: "error", iconName: "clock" });
      saveState();
    }
    render();
  }, delay);
}

export function pingGroup(groupId) {
  const servers = serversInGroup(groupId);
  if (!servers.length) {
    showToast("No Config Selected!", { type: "error" });
    return;
  }
  for (const s of servers) if (!runtime.pinging[s.id]) runtime.pinging[s.id] = true;
  render();
  const delay = 500 + Math.random() * 450;
  setTimeout(() => {
    for (const s of servers) {
      delete runtime.pinging[s.id];
      const target = serverById(s.id);
      if (!target) continue;
      const r = Math.random();
      target.ping = r < 0.05 ? null : Math.round(35 + Math.random() * 170);
      target.pingAt = Date.now();
    }
    saveState();
    render();
  }, delay);
}

export function pingAll() {
  if (runtime.pingAll) return;
  runtime.pingAll = true;
  for (const s of state.servers) runtime.pinging[s.id] = true;
  render();
  setTimeout(() => {
    runtime.pingAll = false;
    for (const s of state.servers) {
      delete runtime.pinging[s.id];
      s.ping = Math.random() < 0.05 ? null : Math.round(36 + Math.random() * 185);
      s.pingAt = Date.now();
    }
    saveState();
    showToast("Ping All finished", { type: "success", iconName: "activity" });
    render();
  }, 900);
}

export function fastestServer({ groupId = null, limit = 10 } = {}) {
  let pool = state.servers.filter((s) => (!groupId || s.groupId === groupId) && s.ping !== null && s.ping !== undefined);
  if (!pool.length) {
    pool = state.servers.filter((s) => !groupId || s.groupId === groupId);
  }
  if (!pool.length) return null;
  pool.sort((a, b) => (a.ping ?? 9999) - (b.ping ?? 9999));
  const candidates = pool.slice(0, limit);
  const pick = candidates[Math.floor(Math.random() * Math.min(3, candidates.length))];
  return pick || candidates[0];
}

const DEMO_LOCATIONS = [
  { city: "Tokyo", flag: "🇯🇵", country: "Japan", protocol: "vless" },
  { city: "Frankfurt", flag: "🇩🇪", country: "Germany", protocol: "trojan" },
  { city: "Singapore", flag: "🇸🇬", country: "Singapore", protocol: "vmess" },
  { city: "Los Angeles", flag: "🇺🇸", country: "United States", protocol: "shadowsocks" },
  { city: "Amsterdam", flag: "🇳🇱", country: "Netherlands", protocol: "hysteria2" },
];

export function generateSubServers(group, count = 5) {
  const slug = group.name.toLowerCase().replace(/[^a-z0-9]+/g, "").slice(0, 10) || "sub";
  const servers = [];
  for (let i = 0; i < count; i += 1) {
    const loc = DEMO_LOCATIONS[i % DEMO_LOCATIONS.length];
    const base = createEmptyServer(loc.protocol);
    const n = i + 1;
    const server = {
      ...base,
      id: uid("server"),
      groupId: group.id,
      remark: `${loc.city} ${String(n).padStart(2, "0")}`,
      flag: loc.flag,
      country: loc.country,
      protocol: loc.protocol,
      address: `${slug}${n}.${loc.city.toLowerCase().replace(/\s+/g, "")}.example`,
      port: loc.protocol === "hysteria2" ? 443 : 443,
      uuid: `aaaaaaaa-bbbb-4ccc-8ddd-${String(n).padStart(12, "0")}`,
      password: `${slug}-${loc.protocol}-${n}`,
      method: "chacha20-ietf-poly1305",
      network: loc.protocol === "vmess" || loc.protocol === "trojan" ? "ws" : "tcp",
      security: loc.protocol === "shadowsocks" || loc.protocol === "hysteria2" ? "none" : "tls",
      sni: `${loc.city.toLowerCase().replace(/\s+/g, "")}${n}.example`,
      host: loc.protocol === "vmess" || loc.protocol === "trojan" ? `${slug}${n}.example` : "",
      path: loc.protocol === "vmess" || loc.protocol === "trojan" ? `/${slug}` : "",
      flow: loc.protocol === "vless" ? "xtls-rprx-vision" : "",
      obfs: loc.protocol === "hysteria2" ? "salamander" : "none",
      obfsPassword: loc.protocol === "hysteria2" ? `${slug}-obfs` : "",
      ping: Math.round(38 + Math.random() * 150),
      selected: false,
      createdAt: Date.now(),
    };
    servers.push(server);
  }
  return servers;
}

export function createSubscription({ name, url, autoUpdate = false, count = 5, announce = true } = {}) {
  const cleanName = String(name || "").trim();
  const cleanUrl = String(url || "").trim();
  let validUrl = false;
  try {
    const parsed = new URL(cleanUrl);
    validUrl = parsed.protocol === "http:" || parsed.protocol === "https:";
  } catch {
    validUrl = false;
  }
  if (!cleanName || !validUrl) return null;
  const now = Date.now();
  const group = {
    id: uid("sub"),
    name: uniqueGroupName(cleanName),
    type: "subscription",
    url: cleanUrl,
    autoUpdate: Boolean(autoUpdate),
    updateHours: 12,
    pinned: false,
    locked: false,
    expiresAt: now + (7 + count) * 86400000,
    trafficUsed: Math.round(Math.random() * 20 * 10) / 10,
    trafficTotal: 100,
    announcement: "",
    hiddenAnnouncement: false,
    supportUrl: "",
    websiteUrl: "",
    createdAt: now,
    updatedAt: now,
  };
  state.groups.push(group);
  const servers = generateSubServers(group, count);
  state.servers.push(...servers);
  saveState();
  runtime.expandedGroups[group.id] = true;
  if (announce) showToast("Subscription added successfully", { type: "success" });
  render();
  return group;
}

export function uniqueGroupName(base) {
  const clean = String(base || "Subscription").trim() || "Subscription";
  const taken = new Set(state.groups.map((g) => g.name.toLowerCase()));
  if (!taken.has(clean.toLowerCase())) return clean;
  let i = 2;
  while (taken.has(`${clean} (${i})`.toLowerCase())) i += 1;
  return `${clean} (${i})`;
}

export function updateSubscription(id, { announce = true } = {}) {
  const group = groupById(id);
  if (!group || group.type !== "subscription") return false;
  if (group.locked) {
    if (announce) showToast("This subscription is locked and cannot be modified.", { type: "error" });
    return false;
  }
  group.updatedAt = Date.now();
  group.trafficUsed = Math.min(Number(group.trafficTotal) || 100, Math.round(((Number(group.trafficUsed) || 0) + Math.random() * 1.2) * 10) / 10);
  for (const s of serversInGroup(id)) {
    s.ping = Math.random() < 0.05 ? null : Math.round(36 + Math.random() * 160);
  }
  saveState();
  if (announce) showToast("Subscription updated", { type: "success" });
  render();
  return true;
}

export function updateAllSubscriptions() {
  const subs = state.groups.filter((g) => g.type === "subscription" && !g.locked);
  if (!subs.length) {
    showToast("Nothing to change.", { type: "info" });
    return;
  }
  showToast("Updating subscriptions...", { type: "info", iconName: "refresh" });
  setTimeout(() => {
    for (const g of subs) updateSubscription(g.id, { announce: false });
    showToast("Subscription updated", { type: "success" });
    render();
  }, 650);
}

export function removeGroup(groupId) {
  const group = groupById(groupId);
  if (!group) return;
  if (group.type === "local") {
    removeLocalConfigs();
    return;
  }
  if (group.locked) {
    showToast("This subscription is locked and cannot be modified.", { type: "error" });
    return;
  }
  state.groups = state.groups.filter((g) => g.id !== groupId);
  state.servers = state.servers.filter((s) => s.groupId !== groupId);
  saveState();
  showToast("Group removed.", { type: "success" });
  render();
}

export function removeLocalConfigs() {
  const local = groupById("local");
  if (local?.locked) {
    showToast("This subscription is locked and cannot be modified.", { type: "error" });
    return;
  }
  state.servers = state.servers.filter((s) => s.groupId !== "local");
  saveState();
  showToast("All Local Configs removed.", { type: "success" });
  render();
}

export function groupPayload(groupId) {
  const group = groupById(groupId);
  if (!group) return { label: "QR code", text: "" };
  if (group.type === "subscription" && group.url) return { label: group.name, text: group.url };
  const servers = serversInGroup(groupId);
  return { label: group.name, text: servers.map((s) => buildUriSafe(s)).filter(Boolean).join("\n") || "v2box://empty" };
}

export function buildUriSafe(server) {
  try {
    return buildUri(server);
  } catch {
    return "";
  }
}

export async function sha256Hex(text) {
  const value = String(text);
  try {
    if (globalThis.crypto?.subtle) {
      const buf = await crypto.subtle.digest("SHA-256", new TextEncoder().encode(value));
      return Array.from(new Uint8Array(buf)).map((b) => b.toString(16).padStart(2, "0")).join("");
    }
  } catch {
    // fall through to lightweight checksum
  }
  let h1 = 0x811c9dc5;
  let h2 = 0x01000193;
  for (let i = 0; i < value.length; i += 1) {
    h1 = Math.imul(h1 ^ value.charCodeAt(i), 16777619) >>> 0;
    h2 = Math.imul(h2 + value.charCodeAt(i) + i, 2246822519) >>> 0;
  }
  return `${h1.toString(16).padStart(8, "0")}${h2.toString(16).padStart(8, "0")}`.repeat(4).slice(0, 64);
}

export function stripServer(server) {
  const out = { ...server };
  delete out.selected;
  delete out.ping;
  delete out.pingAt;
  delete out.createdAt;
  delete out.groupId;
  delete out.id;
  return out;
}

const KEY_RE = /^[A-Za-z0-9+/=_-]{32,}$/;

export async function buildExportBundle({
  type,
  id,
  filename = "v2box-export",
  lock = false,
  password = "",
  expiresAt = "",
  allowedDevices = "",
  note = "",
  recipientKeys = "",
  legacyFormat = false,
}) {
  const recipients = String(recipientKeys || "")
    .split(/\r?\n/)
    .map((k) => k.trim())
    .filter(Boolean);
  if (recipients.length && legacyFormat) {
    const err = new Error("Recipients need the new file format.");
    err.code = "recipientsNeedNewFormat";
    throw err;
  }
  for (const key of recipients) {
    if (!KEY_RE.test(key)) {
      const err = new Error("One of the keys is not a valid public key");
      err.code = "invalidRecipientKey";
      throw err;
    }
  }
  let payload;
  if (type === "server") {
    const server = serverById(id);
    if (!server) throw new Error("Exporting failed!");
    payload = { kind: "servers", servers: [stripServer(server)] };
  } else if (type === "group" || type === "subscription") {
    const group = groupById(id);
    if (!group) throw new Error("Exporting failed!");
    if (group.locked) {
      const err = new Error("This subscription is locked and cannot be modified.");
      err.code = "subscriptionLocked";
      throw err;
    }
    const servers = serversInGroup(id).map(stripServer);
    payload = {
      kind: "group",
      group: {
        name: group.name,
        type: group.type,
        url: group.url || "",
        autoUpdate: Boolean(group.autoUpdate),
        expiresAt: group.expiresAt || null,
        trafficUsed: group.trafficUsed || 0,
        trafficTotal: group.trafficTotal || 100,
        announcement: group.announcement || "",
      },
      servers,
    };
  } else if (type === "servers") {
    payload = { kind: "servers", servers: (id || []).map((sid) => serverById(sid)).filter(Boolean).map(stripServer) };
  } else {
    payload = { kind: "text", text: String(id || "") };
  }

  const data = b64Encode(JSON.stringify(payload));
  const devices = String(allowedDevices || "")
    .split(/[,\n]/)
    .map((d) => d.trim())
    .filter(Boolean);
  const passwordHash = lock && password ? await sha256Hex(`v2box:${password}`) : null;
  const bundle = {
    magic: "V2BOX_EXPORT_V2",
    format: "v2box-export",
    version: legacyFormat ? 1 : 2,
    createdAt: Date.now(),
    expiresAt: expiresAt ? new Date(`${expiresAt}T23:59:59`).getTime() : null,
    allowedDevices: devices,
    note: String(note || "").trim(),
    lock: Boolean(lock),
    passwordProtected: Boolean(passwordHash),
    passwordHash,
    legacyFormat: Boolean(legacyFormat),
    recipients,
    data,
    checksum: await sha256Hex(data),
  };
  return {
    bundle,
    filename: `${sanitizeFilename(filename || "v2box-export")}.v2box`,
  };
}

export async function inspectBundle(bundle) {
  if (!bundle || typeof bundle !== "object" || bundle.magic !== "V2BOX_EXPORT_V2") {
    const err = new Error("Magic signature mismatch");
    err.code = "magic";
    throw err;
  }
  if (bundle.expiresAt && Date.now() > Number(bundle.expiresAt)) {
    const err = new Error("This export file has expired");
    err.code = "expired";
    throw err;
  }
  if (Array.isArray(bundle.allowedDevices) && bundle.allowedDevices.length && !bundle.allowedDevices.includes(hwid())) {
    const err = new Error("This device is not authorized to open this file");
    err.code = "device";
    throw err;
  }
  if (await sha256Hex(bundle.data) !== bundle.checksum) {
    const err = new Error("This file is damaged or was changed");
    err.code = "damaged";
    throw err;
  }
  return true;
}

export async function importBundle(bundle, { password = null } = {}) {
  await inspectBundle(bundle);
  if (bundle.passwordHash) {
    if (password === null) {
      const err = new Error("Password required");
      err.code = "passwordRequired";
      throw err;
    }
    const hash = await sha256Hex(`v2box:${password}`);
    if (hash !== bundle.passwordHash) {
      const err = new Error("Incorrect password");
      err.code = "incorrectPassword";
      throw err;
    }
  }
  let payload;
  try {
    payload = JSON.parse(b64Decode(bundle.data));
  } catch {
    const err = new Error("Invalid or corrupted export file format");
    err.code = "damaged";
    throw err;
  }
  if (!payload || typeof payload !== "object") {
    const err = new Error("This file has no configs this app can import");
    err.code = "empty";
    throw err;
  }
  let importedCount = 0;
  if (payload.kind === "servers" && Array.isArray(payload.servers)) {
    const added = addImportedServers(payload.servers, { groupId: "local", announce: false });
    importedCount = added.length;
  } else if (payload.kind === "group" && Array.isArray(payload.servers)) {
    const now = Date.now();
    const meta = payload.group || {};
    const group = {
      id: uid("sub"),
      name: uniqueGroupName(meta.name || "Imported subscription"),
      type: meta.type === "subscription" ? "subscription" : "local",
      url: meta.url || "",
      autoUpdate: Boolean(meta.autoUpdate),
      updateHours: 12,
      pinned: false,
      locked: false,
      expiresAt: meta.expiresAt || null,
      trafficUsed: Number(meta.trafficUsed) || 0,
      trafficTotal: Number(meta.trafficTotal) || 100,
      announcement: meta.announcement || "",
      hiddenAnnouncement: false,
      supportUrl: "",
      websiteUrl: "",
      createdAt: now,
      updatedAt: now,
    };
    state.groups.push(group);
    const added = addImportedServers(payload.servers, { groupId: group.id, announce: false });
    importedCount = added.length;
  } else if (payload.kind === "text" && payload.text) {
    const parsed = parseImportedText(payload.text);
    const added = addImportedServers(parsed, { groupId: "local", announce: false });
    importedCount = added.length;
  }
  if (!importedCount) {
    const err = new Error("This file has no configs this app can import");
    err.code = "empty";
    throw err;
  }
  saveState();
  render();
  return { count: importedCount, note: bundle.note || "" };
}

export function createBackup({ label = "" } = {}) {
  const now = Date.now();
  const backup = {
    id: uid("backup"),
    label: label || `Backup ${formatDate(now)}`,
    createdAt: now,
    groups: clone(state.groups),
    servers: clone(state.servers),
    settings: clone(state.settings),
    prefs: clone(state.prefs),
  };
  state.backups.unshift(backup);
  state.backups = state.backups.slice(0, 8);
  saveState();
  return backup;
}

export function restoreBackup(id) {
  const backup = state.backups.find((b) => b.id === id);
  if (!backup) return false;
  state.groups = clone(backup.groups);
  state.servers = clone(backup.servers);
  state.settings = clone(backup.settings);
  state.prefs = clone(backup.prefs);
  ensureStateShape();
  saveState();
  if (runtime.connected) reloadConnection();
  render();
  return true;
}

export function deleteBackup(id) {
  state.backups = state.backups.filter((b) => b.id !== id);
  saveState();
  render();
}

export function updateBackupLabel(id, label) {
  const backup = state.backups.find((b) => b.id === id);
  if (!backup) return false;
  const next = String(label || "").trim();
  if (next) backup.label = next;
  saveState();
  render();
  return true;
}

/* ---------------------------- connection simulation ---------------------------- */

const IP_POOL = [
  ["185.220.101.42", "🇯🇵"], ["45.83.220.17", "🇩🇪"], ["103.152.118.63", "🇸🇬"], ["198.51.100.24", "🇺🇸"],
  ["91.198.174.22", "🇳🇱"], ["203.0.113.61", "🇦🇪"], ["88.214.26.9", "🇨🇭"], ["51.140.118.8", "🇬🇧"],
];

export function dismissAllPingsForRender() {
  // no-op helper kept for clarity
}

function startStatTicker() {
  if (runtime.statTimer) clearInterval(runtime.statTimer);
  runtime.statTimer = setInterval(() => {
    if (!runtime.connected) return;
    runtime.session.upMb += 0.04 + Math.random() * 0.22;
    runtime.session.downMb += 0.12 + Math.random() * 0.85;
    if (typeof window.__v2boxTick === "function") window.__v2boxTick();
    else render();
  }, 1000);
}

export function connectNow({ silent = false, forceServerId = null, autoSelect = false } = {}) {
  if (runtime.connecting || runtime.connected) return;
  let target = forceServerId ? serverById(forceServerId) : selectedServer();
  if (forceServerId && target) {
    if (!target.selected) {
      for (const s of state.servers) s.selected = s.id === target.id;
      saveState();
    }
  } else if (state.settings.smartConnect || autoSelect) {
    const pool = state.servers.filter((s) => s.ping !== null && s.ping !== undefined);
    const candidates = (pool.length ? pool : state.servers).slice().sort((a, b) => (a.ping ?? 9999) - (b.ping ?? 9999)).slice(0, 10);
    if (candidates.length) {
      const pick = candidates[Math.floor(Math.random() * Math.min(2, candidates.length))];
      if (pick) {
        if (!pick.selected) {
          for (const s of state.servers) s.selected = s.id === pick.id;
          saveState();
          if (!silent) showToast("Server Changed!", { type: "success" });
        }
        target = pick;
      }
    } else {
      showToast("No valid config available for Smart Connect.", { type: "error" });
      return;
    }
  }
  if (!target) {
    showToast("No Config Selected!", { type: "error" });
    return;
  }
  runtime.connecting = true;
  runtime.tab = runtime.tab || "home";
  showToast("Switching VPN!", { type: "info", iconName: "shield" });
  render();
  if (runtime.connectTimer) clearTimeout(runtime.connectTimer);
  runtime.connectTimer = setTimeout(() => {
    runtime.connecting = false;
    runtime.connected = true;
    runtime.connectedAt = Date.now();
    runtime.session = { upMb: 0.2 + Math.random(), downMb: 0.6 + Math.random() * 2 };
    const ip = IP_POOL[Math.floor(Math.random() * IP_POOL.length)];
    runtime.resolvedIp = ip[0];
    runtime.resolvedFlag = target.flag && target.flag !== "🌐" ? target.flag : ip[1];
    addLog("access", `tunnel started -> ${target.remark} (${target.address}:${target.port})`);
    startStatTicker();
    saveState();
    showToast("VPN configuration reloaded!", { type: "success", iconName: "shield" });
    render();
  }, 850);
}

export function disconnectNow({ silent = false } = {}) {
  if (!runtime.connected && !runtime.connecting) return;
  if (runtime.connectTimer) {
    clearTimeout(runtime.connectTimer);
    runtime.connectTimer = null;
  }
  if (runtime.statTimer) {
    clearInterval(runtime.statTimer);
    runtime.statTimer = null;
  }
  const wasConnected = runtime.connected;
  runtime.connecting = false;
  runtime.connected = false;
  runtime.connectedAt = null;
  runtime.resolvedIp = "";
  runtime.resolvedFlag = "";
  addLog("access", "tunnel stopped by user");
  if (wasConnected && !silent) showToast("Disconnected!", { type: "info", iconName: "power" });
  render();
}

export function toggleConnect() {
  if (runtime.connecting) return;
  if (runtime.connected) disconnectNow();
  else connectNow();
}

export function reloadConnection() {
  if (!runtime.connected) return;
  showToast("Reloading VPN config...", { type: "info", iconName: "refresh" });
  setTimeout(() => {
    if (!runtime.connected) return;
    const server = selectedServer();
    addLog("access", `tunnel reloaded -> ${server?.remark || "none"}`);
    const ip = IP_POOL[Math.floor(Math.random() * IP_POOL.length)];
    runtime.resolvedIp = ip[0];
    runtime.resolvedFlag = server?.flag && server.flag !== "🌐" ? server.flag : ip[1];
    showToast("VPN configuration reloaded!", { type: "success", iconName: "shield" });
    render();
  }, 600);
}

/* ---------------------------- clipboard / export helpers ---------------------------- */

export async function readClipboardText() {
  try {
    if (navigator.clipboard?.readText) {
      const text = await navigator.clipboard.readText();
      return String(text || "");
    }
  } catch {
    // ignore and fall back to manual paste prompt
  }
  return null;
}

export async function exportBundleAction({ bundle, filename, mode = "file" }) {
  const text = JSON.stringify(bundle, null, 2);
  if (mode === "copy") {
    const ok = await copyText(text, "Copied!");
    return ok;
  }
  const saved = downloadText(filename, text, "application/json");
  if (saved) showToast("Export file saved.", { type: "success", iconName: "download" });
  return saved;
}

export function resetAll({ onboarding = false } = {}) {
  resetState({ onboarding });
  runtime.tab = "home";
  runtime.stack = [];
  runtime.expandedGroups = {};
  runtime.sheetState = {};
  runtime.connected = false;
  runtime.connecting = false;
  runtime.connectedAt = null;
  runtime.session = { upMb: 0, downMb: 0 };
  runtime.resolvedIp = "";
  runtime.resolvedFlag = "";
  if (runtime.statTimer) clearInterval(runtime.statTimer);
  if (runtime.connectTimer) clearTimeout(runtime.connectTimer);
  ensureStateShape();
  ensureDevice();
  saveState();
}

export function save() {
  saveState();
}

export function findServerByRemark(remark) {
  return state.servers.find((s) => s.remark === remark) || null;
}

export { buildUri };
