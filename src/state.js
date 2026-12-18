import { state, saveState } from "./store.js";
import { b64Encode } from "./lib/uri.js";

const DEVICE_KEY = "v2box-device-v1";

export const DEFAULT_USER_AGENT = "V2Box/10.2.2 (Tauri; UI-only)";

function randomBytes(length) {
  const bytes = new Uint8Array(length);
  if (globalThis.crypto?.getRandomValues) {
    crypto.getRandomValues(bytes);
    return bytes;
  }
  for (let i = 0; i < length; i += 1) bytes[i] = Math.floor(Math.random() * 256);
  return bytes;
}

function hex(bytes) {
  return Array.from(bytes).map((b) => b.toString(16).padStart(2, "0")).join("");
}

function makeDevice() {
  const seed = randomBytes(16);
  return {
    hwid: `V2B-${hex(seed.slice(0, 4)).toUpperCase()}-${hex(seed.slice(4, 8)).toUpperCase()}-${hex(seed.slice(8, 12)).toUpperCase()}-${hex(seed.slice(12, 16)).toUpperCase()}`,
    publicKey: b64Encode(String.fromCharCode(...randomBytes(32))).replace(/=+$/, "").replace(/\+/g, "-").replace(/\//g, "_"),
    userAgent: DEFAULT_USER_AGENT,
    locationGranted: false,
  };
}

export function ensureDevice() {
  if (state.device && state.device.hwid) return state.device;
  let saved = null;
  try {
    const raw = localStorage.getItem(DEVICE_KEY);
    if (raw) saved = JSON.parse(raw);
  } catch {
    saved = null;
  }
  const base = makeDevice();
  state.device = saved && saved.hwid ? { ...base, ...saved } : base;
  try {
    localStorage.setItem(DEVICE_KEY, JSON.stringify(state.device));
  } catch {
    // storage optional
  }
  return state.device;
}

export function persistDevice() {
  try {
    localStorage.setItem(DEVICE_KEY, JSON.stringify(state.device));
  } catch {
    // storage optional
  }
}

export function ensureLogs() {
  if (!state.logs || typeof state.logs !== "object") {
    state.logs = { access: [], error: [], dns: [] };
  }
  for (const key of ["access", "error", "dns"]) {
    if (!Array.isArray(state.logs[key])) state.logs[key] = [];
  }
}
