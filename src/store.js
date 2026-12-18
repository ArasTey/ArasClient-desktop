import { STORAGE_KEY, STATE_VERSION, createDefaultState } from "./data.js";

function isPlainObject(value) {
  return Boolean(value) && typeof value === "object" && !Array.isArray(value);
}

function mergeDefaults(base, saved) {
  if (!isPlainObject(saved)) return base;
  const out = Array.isArray(base) ? base : { ...base };
  if (Array.isArray(base)) return Array.isArray(saved) ? saved : base;
  for (const key of Object.keys(saved)) {
    if (!(key in base)) {
      out[key] = saved[key];
    } else if (isPlainObject(base[key]) && isPlainObject(saved[key])) {
      out[key] = mergeDefaults(base[key], saved[key]);
    } else {
      out[key] = saved[key];
    }
  }
  return out;
}

function freshRuntime() {
  return {
    tab: "home",
    stack: [],
    connected: false,
    connecting: false,
    connectedAt: null,
    session: { upMb: 0, downMb: 0 },
    pinging: null,
    pingAll: false,
    modalBusy: false,
  };
}

function loadState() {
  const base = createDefaultState();
  let saved = null;
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (raw) saved = JSON.parse(raw);
  } catch {
    saved = null;
  }
  if (!saved || saved.version !== STATE_VERSION) {
    return { ...base, runtime: freshRuntime() };
  }
  const merged = mergeDefaults(base, saved);
  if (!Array.isArray(merged.groups) || !merged.groups.some((g) => g.id === "local")) {
    merged.groups = [
      ...merged.groups.filter((g) => g && g.id !== "local"),
      { id: "local", name: "Custom configs", type: "local", pinned: false, locked: false, createdAt: Date.now(), updatedAt: Date.now() },
    ];
  }
  merged.version = STATE_VERSION;
  return { ...merged, runtime: freshRuntime() };
}

export const state = loadState();

export function saveState() {
  try {
    const { runtime, ...persisted } = state;
    localStorage.setItem(STORAGE_KEY, JSON.stringify(persisted));
  } catch {
    // Storage may be disabled by the webview; the in-memory session still works.
  }
}

export function resetState({ onboarding = false } = {}) {
  const fresh = createDefaultState();
  fresh.onboarded = !onboarding;
  state.version = fresh.version;
  state.onboarded = fresh.onboarded;
  state.prefs = fresh.prefs;
  state.settings = fresh.settings;
  state.groups = fresh.groups;
  state.servers = fresh.servers;
  state.backups = fresh.backups;
  state.logs = fresh.logs;
  state.geoCustom = fresh.geoCustom;
  state.runtime = freshRuntime();
  saveState();
}

export function selectedServer() {
  return state.servers.find((s) => s.selected) || null;
}

export function serverById(id) {
  return state.servers.find((s) => s.id === id) || null;
}

export function groupById(id) {
  return state.groups.find((g) => g.id === id) || null;
}

export function addLog(channel, text) {
  if (!state.logs[channel]) state.logs[channel] = [];
  state.logs[channel].unshift({ ts: Date.now(), text });
  state.logs[channel] = state.logs[channel].slice(0, 60);
}

export function serversInGroup(groupId) {
  const list = state.servers.filter((s) => s.groupId === groupId);
  const mode = state.settings.sortBy;
  if (mode === "name") return [...list].sort((a, b) => a.remark.localeCompare(b.remark));
  if (mode === "ping") return [...list].sort((a, b) => (a.ping ?? 99999) - (b.ping ?? 99999));
  if (mode === "created") return [...list].sort((a, b) => (b.createdAt || 0) - (a.createdAt || 0));
  return list;
}

export function orderedGroups() {
  const list = [...state.groups];
  const pinned = list.filter((g) => g.pinned);
  const rest = list.filter((g) => !g.pinned);
  if (state.settings.sortBy === "name") {
    pinned.sort((a, b) => a.name.localeCompare(b.name));
    rest.sort((a, b) => a.name.localeCompare(b.name));
  } else if (state.settings.sortBy === "ping") {
    const minPing = (g) => Math.min(...state.servers.filter((s) => s.groupId === g.id).map((s) => s.ping ?? 99999), 99999);
    pinned.sort((a, b) => minPing(a) - minPing(b));
    rest.sort((a, b) => minPing(a) - minPing(b));
  }
  return [...pinned, ...rest];
}

export function isGroupLocked(groupId) {
  return Boolean(groupById(groupId)?.locked);
}

export function isServerLocked(server) {
  return Boolean(server) && isGroupLocked(server.groupId);
}

export function activeDns() {
  const dns = state.settings.dns;
  if (dns.defaultDns === "") {
    return { id: "", name: "System", url: "System resolver", ips: "Device resolvers", scope: "system", ipv6: true };
  }
  const found = dns.servers.find((s) => s.id === dns.defaultDns);
  return found || { id: "", name: "System", url: "System resolver", ips: "Device resolvers", scope: "system", ipv6: true };
}

export function computeTrafficTotals() {
  const used = state.groups
    .filter((g) => g.type === "subscription")
    .reduce((sum, g) => sum + (Number(g.trafficUsed) || 0), 0);
  return { groups: state.groups.filter((g) => g.type === "subscription").length, used };
}

export function pingTone(ping) {
  if (ping === null || ping === undefined) return "unknown";
  if (ping <= 100) return "good";
  if (ping <= 200) return "fair";
  return "bad";
}
