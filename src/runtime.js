export const runtime = {
  tab: "home",
  shownTab: null,
  stack: [],
  connected: false,
  connecting: false,
  connectedAt: null,
  session: { upMb: 0, downMb: 0 },
  pinging: {},
  pingAll: false,
  expandedGroups: {},
  scroll: {},
  routeKey: "",
  sheetState: {},
  onboardStep: 0,
  onboardDraft: { routingPreset: "global", interface: "auto", navStyle: "glassy" },
  onboardMode: "first-run",
  migrationTimer: null,
  migrationDone: false,
  resolvedIp: "",
  resolvedFlag: "",
  locationGranted: false,
  proxies: {},
  connectTimer: null,
  statTimer: null,
  timers: {},
  lastAutoSelectGroup: null,
  infoTip: "",
};

window.__v2boxRuntime = runtime;

let renderFn = null;

export function bindRender(fn) {
  renderFn = fn;
}

export function render() {
  if (renderFn) renderFn();
}

export function resetRuntime() {
  runtime.tab = "home";
  runtime.shownTab = null;
  runtime.stack = [];
  runtime.connected = false;
  runtime.connecting = false;
  runtime.connectedAt = null;
  runtime.session = { upMb: 0, downMb: 0 };
  runtime.pinging = {};
  runtime.pingAll = false;
  runtime.expandedGroups = {};
  runtime.scroll = {};
  runtime.sheetState = {};
  runtime.resolvedIp = "";
  runtime.resolvedFlag = "";
  runtime.connectTimer = null;
  runtime.statTimer = null;
}

export function stopConnectionTimers() {
  if (runtime.connectTimer) {
    clearTimeout(runtime.connectTimer);
    runtime.connectTimer = null;
  }
  if (runtime.statTimer) {
    clearInterval(runtime.statTimer);
    runtime.statTimer = null;
  }
}

export const ROUTE_TITLES = {
  advanced: "Advanced Settings",
  device: "Device",
  appearance: "Appearance",
  tunnel: "Tunnel Settings",
  ondemand: "On Demand",
  "ondemand-edit": "Rule Settings",
  subscription: "Subscription Settings",
  speedtest: "Speed Test Settings",
  proxyshare: "Proxy Share Settings",
  icloud: "iCloud Backup",
  reset: "Reset",
  dns: "DNS Settings",
  "dns-edit": "DNS Item",
  routing: "Routing",
  "route-edit": "Add Rule",
  geoassets: "Geo Assets",
  logs: "Logs",
  diagnostics: "Diagnostics",
  urlschemes: "URL Schemes",
  about: "About",
  migration: "Migrating Your Data",
  update: "V2Box Has Been Updated!",
};
