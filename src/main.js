import { esc, qs, qsa, formatBytes, formatDate, formatDateTime, uid } from "./lib/dom.js";
import { icon } from "./lib/icons.js";
import { state, saveState, addLog, serverById, groupById, selectedServer, serversInGroup } from "./store.js";
import { PROTOCOLS, ROUTING_PRESETS, GEO_ASSETS, createDefaultSettings } from "./data.js";
import { runtime, bindRender, ROUTE_TITLES } from "./runtime.js";
import { renderDock, dockHeightClass } from "./shell.js";
import { initUI, closeSheet, sheetOpen, showToast, copyText, downloadText, readFileText, openConfirm } from "./ui.js";
import { persistDevice, DEFAULT_USER_AGENT } from "./state.js";
import { serverToJsonObject, buildUri } from "./lib/uri.js";
import {
  ensureStateShape,
  importFromText,
  importBundle,
  selectServer,
  deleteServer,
  pingServer,
  pingGroup,
  pingAll,
  fastestServer,
  updateSubscription,
  updateAllSubscriptions,
  removeGroup,
  removeLocalConfigs,
  connectNow,
  disconnectNow,
  toggleConnect,
  readClipboardText,
  buildExportBundle,
  exportBundleAction,
  createBackup,
  restoreBackup,
  deleteBackup,
  resetAll,
  updateBackupLabel,
} from "./ops.js";
import { renderHome } from "./screens/home.js";
import { renderConfigs } from "./screens/configs.js";
import { renderSettings, SETTINGS_RENDERERS } from "./screens/settings.js";
import { NETWORK_RENDERERS } from "./screens/network.js";
import { renderOnboarding } from "./screens/onboarding.js";
import { topBar, setPath, groupBodyHtml } from "./screens/shared.js";
import {
  openManualSheet,
  openEditServer,
  openRawConfigSheet,
  openServerDetail,
  openShareSheet,
  openServerMenu,
  submitServerForm,
  handleServerProtocolChange,
  refreshChainUI,
  saveRawNew,
  saveRawEdit,
  wireRawEditorIfAny,
  updateRawEditorUI,
} from "./sheets/forms.js";
import {
  openGroupMenu,
  openQrSheet,
  openLockShareSheet,
  openSortSheet,
  openAutoSelectSheet,
  openAddSubscription,
  submitSubscriptionForm,
} from "./sheets/sharing.js";
import {
  openDnsEditSheet,
  submitDnsForm,
  openDnsPickerSheet,
  openOnDemandRuleSheet,
  saveOnDemandRule,
  setOnDemandDraft,
  addOnDemandSsid,
  removeOnDemandSsid,
  openRouteEditSheet,
  saveRouteRule,
  setRouteDraft,
  openRoutePresetsSheet,
  applyRoutePreset,
  exportRoutesToClipboard,
  importRoutesFromText,
  openRouteImportSheet,
  submitRouteImportSheet,
  openGeoAddSheet,
  submitGeoForm,
  openClipboardImportSheet,
  openDiagSheet,
  openDocSheet,
  openExternalUrl,
  openScannerSheet,
  decodeQrFromFile,
  openUpdateFlowSheet,
  renderUpdateStyleSheet,
  startMigrationPreview,
  startUpdateMigration,
  skipMigrationPreview,
  finishMigrationSheet,
  openPasswordPromptSheet,
  submitPasswordForm,
  mapBundleError,
} from "./editors.js";

const appEl = qs("#app");

/* --------------------------------- theming -------------------------------- */

const darkQuery = window.matchMedia ? window.matchMedia("(prefers-color-scheme: dark)") : null;

function applyTheme() {
  const pref = state.prefs?.theme || "system";
  const dark = pref === "dark" || (pref === "system" && Boolean(darkQuery?.matches));
  document.documentElement.dataset.theme = dark ? "dark" : "light";
  document.documentElement.style.colorScheme = dark ? "dark" : "light";
}

darkQuery?.addEventListener?.("change", () => {
  if ((state.prefs?.theme || "system") === "system") applyTheme();
});

/* --------------------------------- routing -------------------------------- */

function routeKey() {
  return `${runtime.tab}|${runtime.stack.join("/")}`;
}

function saveCurrentScroll() {
  const scroller = qs("#screen");
  if (scroller && runtime.routeKey) runtime.scroll[runtime.routeKey] = scroller.scrollTop;
}

function fallbackScreen(key) {
  return `<div class="sub-screen">${topBar(ROUTE_TITLES[key] || key, { subtitle: "This screen is unavailable in this UI-only build." })}
    <div class="card">${icon("info", 26)}<p class="field-hint">Return to Settings to continue.</p></div>
  </div>`;
}

function renderFrame() {
  applyTheme();
  if (!state.onboarded) {
    const prevScroll = qs("#onboard-scroll");
    if (prevScroll) runtime.onboardScroll = prevScroll.scrollTop;
    const step = runtime.onboardStep || 0;
    const stepChanged = runtime.onboardShownStep !== step;
    runtime.onboardShownStep = step;
    appEl.innerHTML = `<div class="app-frame onboarding-frame ${stepChanged ? "onboard-enter" : ""}">${renderOnboarding()}</div>`;
    runtime.routeKey = "";
    const next = qs("#onboard-scroll");
    if (next) next.scrollTop = runtime.onboardScroll || 0;
    return;
  }

  if (runtime.tab !== "home" && runtime.tab !== "configs" && runtime.tab !== "settings") runtime.tab = "home";
  if (runtime.tab !== "settings") runtime.stack = [];

  const oldKey = runtime.routeKey;
  const oldScreen = qs("#screen");
  if (oldKey && oldScreen) runtime.scroll[oldKey] = oldScreen.scrollTop;

  const key = routeKey();
  const routeChanged = oldKey !== key;
  const tabChanged = runtime.shownTab !== null && runtime.shownTab !== runtime.tab;
  const sub = runtime.tab === "settings" && runtime.stack.length ? runtime.stack[runtime.stack.length - 1] : "";
  let screenHtml = "";
  let viewClass = "";
  if (runtime.tab === "home") {
    screenHtml = renderHome();
    viewClass = "view-home";
  } else if (runtime.tab === "configs") {
    screenHtml = renderConfigs();
    viewClass = "view-configs";
  } else if (!sub) {
    screenHtml = renderSettings();
    viewClass = "view-settings";
  } else {
    const fn = SETTINGS_RENDERERS[sub] || NETWORK_RENDERERS[sub];
    screenHtml = fn ? fn() : fallbackScreen(sub);
    viewClass = "view-subscreen";
  }

  appEl.innerHTML = `<div class="app-frame nav-${state.prefs.navStyle} ${dockHeightClass()} ${routeChanged ? "route-enter" : ""} ${tabChanged ? "tab-enter" : ""}" data-nav="${state.prefs.navStyle}">
    <main id="screen" class="screen ${viewClass}" tabindex="-1">${screenHtml}</main>
    ${renderDock()}
  </div>`;
  runtime.routeKey = key;
  runtime.shownTab = runtime.tab;
  const nextScreen = qs("#screen");
  if (nextScreen) nextScreen.scrollTop = runtime.scroll[key] ?? 0;
}

/* ------------------------------ live ticking ------------------------------ */

function tickLive() {
  if (!runtime.connected) return;
  const memMb = 38 + (Number(state.settings.memoryLimit) || 256) * 0.035 + Math.sin(Date.now() / 4000) * 2;
  const sec = runtime.connectedAt ? Math.max(0, Math.floor((Date.now() - runtime.connectedAt) / 1000)) : 0;
  const uptime = `${String(Math.floor(sec / 3600)).padStart(2, "0")}:${String(Math.floor((sec % 3600) / 60)).padStart(2, "0")}:${String(sec % 60).padStart(2, "0")}`;
  qsa("[data-live]").forEach((el) => {
    const kind = el.dataset.live;
    if (kind === "up") el.textContent = formatBytes(runtime.session.upMb);
    else if (kind === "down") el.textContent = formatBytes(runtime.session.downMb);
    else if (kind === "mem") el.textContent = `${memMb.toFixed(1)} MB`;
    else if (kind === "uptime") el.textContent = uptime;
  });
}
window.__v2boxTick = tickLive;

/* -------------------------------- helpers --------------------------------- */

function saveAndRender() {
  saveState();
  renderFrame();
}

function clipboardText(value, okMessage = "Copied!") {
  return copyText(value ?? "", okMessage);
}

function serverByIdOrToast(id) {
  const server = serverById(id);
  if (!server) showToast("No Config Selected!", { type: "error", iconName: "server" });
  return server;
}

function groupUris(groupId) {
  return serversInGroup(groupId)
    .map((s) => {
      try {
        return buildUri(s);
      } catch {
        return "";
      }
    })
    .filter(Boolean)
    .join("\n");
}

function finishOnboarding() {
  const draft = runtime.onboardDraft || { routingPreset: "global", interface: "auto", navStyle: "glassy" };
  const preset = ROUTING_PRESETS[draft.routingPreset] || ROUTING_PRESETS.global;
  state.settings.routing.rules = preset.rules.map((r) => ({
    id: uid("rule"),
    type: r.type,
    values: [...r.values],
    tag: r.tag,
    enabled: true,
  }));
  state.settings.routing.enabled = true;
  state.prefs.navStyle = draft.navStyle === "legacy" ? "legacy" : "glassy";
  state.onboarded = true;
  addLog("access", `first-run setup completed · preset=${preset.name} · interface=${draft.interface || "auto"} · nav=${state.prefs.navStyle}`);
  saveState();
  runtime.tab = "home";
  runtime.stack = [];
  runtime.expandedGroups = {};
  runtime.onboardStep = 0;
  runtime.routeKey = "";
  runtime.scroll = {};
  showToast("Setup complete. Welcome to V2Box!", { type: "success", iconName: "success" });
  renderFrame();
}

function applyOnboardChoice(key, value) {
  if (!runtime.onboardDraft) runtime.onboardDraft = { routingPreset: "global", interface: "auto", navStyle: "glassy" };
  runtime.onboardDraft[key] = value;
  if (key === "routingPreset") {
    qsa(".preset-card").forEach((btn) => {
      const on = btn.dataset.value === value;
      btn.classList.toggle("is-selected", on);
      btn.setAttribute("aria-checked", String(on));
      const mark = qs(".radio-mark", btn);
      if (mark) mark.innerHTML = on ? icon("check", 13) : "";
    });
    return;
  }
  if (key === "navStyle") {
    qsa(".style-card").forEach((btn) => {
      const on = btn.dataset.value === value;
      btn.classList.toggle("is-selected", on);
      btn.setAttribute("aria-pressed", String(on));
      const name = qs(".style-name", btn);
      if (!name) return;
      if (!name.dataset.base) name.dataset.base = name.textContent.trim();
      name.innerHTML = `${esc(name.dataset.base)} ${on ? `<span class="style-check">${icon("check", 13)}</span>` : ""}`;
    });
  }
}

async function handleLockShareSubmit(form) {
  const type = form.dataset.type || "server";
  const id = form.dataset.id || "";
  const fd = new FormData(form);
  const mode = String(fd.get("shareMode") || "file");
  const lock = Boolean(fd.get("lock"));
  const rawFilename = String(fd.get("filename") || "v2box-export").trim().replace(/\.v2box$/i, "") || "v2box-export";
  const legacyFormat = Boolean(fd.get("legacyFormat"));
  const recipientKeys = String(fd.get("recipientKeys") || "").trim();
  if (lock && legacyFormat && recipientKeys) {
    showToast("Recipient keys need the new file format. Turn off “Compatible with older apps”.", { type: "error" });
    return;
  }
  try {
    const { bundle, filename } = await buildExportBundle({
      type,
      id,
      filename: rawFilename,
      lock,
      password: lock ? String(fd.get("password") || "") : "",
      expiresAt: lock ? String(fd.get("expiresAt") || "") : "",
      allowedDevices: lock ? String(fd.get("allowedDevices") || "") : "",
      note: lock ? String(fd.get("note") || "") : "",
      recipientKeys: lock ? recipientKeys : "",
      legacyFormat,
    });
    const ok = await exportBundleAction({ bundle, filename, mode: mode === "copy" ? "copy" : "file" });
    if (ok) closeSheet();
  } catch (err) {
    const code = err?.code;
    if (code === "recipientsNeedNewFormat" || String(err?.message || "").includes("Recipients need")) {
      showToast("Recipient keys need the new file format. Turn off “Compatible with older apps”.", { type: "error" });
    } else if (code === "invalidRecipientKey" || String(err?.message || "").includes("valid public key")) {
      showToast("One of the keys is not a valid public key", { type: "error" });
    } else if (code === "subscriptionLocked") {
      showToast("This subscription is locked and cannot be modified.", { type: "error" });
    } else {
      showToast("Exporting failed!", { type: "error" });
    }
  }
}

async function handleImportBundleText(text, source = "file") {
  let bundle;
  try {
    bundle = JSON.parse(text);
  } catch {
    showToast("This file is damaged or was changed", { type: "error" });
    return;
  }
  try {
    const res = await importBundle(bundle);
    showToast(res.count === 1 ? "Imported successfully" : "Configs Imported.", { type: "success" });
    if (res.note) setTimeout(() => showToast(`Note from the configuration creator: ${res.note}`, { type: "info", iconName: "info", duration: 4200 }), 300);
    addLog("access", `imported ${res.count} config(s) from ${source}`);
    renderFrame();
  } catch (err) {
    if (err?.code === "passwordRequired") {
      openPasswordPromptSheet(bundle);
      return;
    }
    showToast(mapBundleError(err), { type: "error" });
  }
}

async function handleImportFile(file) {
  if (!file) return;
  const name = String(file.name || "").toLowerCase();
  let text;
  try {
    text = await readFileText(file);
  } catch {
    showToast("Importing failed!", { type: "error" });
    return;
  }
  if (name.endsWith(".v2box") || text.trim().startsWith("{") && text.includes('"magic"')) {
    await handleImportBundleText(text, "file");
    return;
  }
  if (!text.trim()) {
    showToast("No Config Selected!", { type: "error" });
    return;
  }
  const res = importFromText(text, { origin: "file" });
  if (res.count) closeSheet();
}

async function pasteRawEditor() {
  const ta = qs("#raw-editor");
  if (!ta) return;
  const text = await readClipboardText();
  if (text === null) {
    showToast("System clipboard access was not available. Paste with ⌘V / Ctrl+V instead.", { type: "info", iconName: "clipboard" });
    ta.focus();
    return;
  }
  if (!text.trim()) {
    showToast("Clipboard is empty!", { type: "error" });
    return;
  }
  ta.value = text;
  updateRawEditorUI();
  runtime.sheetState.manualRaw = text;
  showToast("Pasted from clipboard.", { type: "success", iconName: "clipboard" });
}

/* --------------------------------- actions -------------------------------- */

async function runAction(action, el) {
  switch (action) {
    /* -------- onboarding -------- */
    case "onboard-next": {
      runtime.onboardStep = Math.min(4, (runtime.onboardStep || 0) + 1);
      renderFrame();
      return;
    }
    case "onboard-back": {
      runtime.onboardStep = Math.max(0, (runtime.onboardStep || 0) - 1);
      renderFrame();
      return;
    }
    case "onboard-skip": {
      finishOnboarding();
      return;
    }
    case "onboard-finish": {
      finishOnboarding();
      return;
    }
    case "onboard-choice": {
      applyOnboardChoice(el.dataset.key, el.dataset.value);
      return;
    }

    /* -------- navigation -------- */
    case "nav-tab": {
      const tab = el.dataset.tab;
      if (!tab) return;
      saveCurrentScroll();
      const same = runtime.tab === tab;
      runtime.tab = tab;
      runtime.stack = [];
      const key = routeKey();
      runtime.scroll[key] = same ? 0 : runtime.scroll[key] || 0;
      if (same) runtime.scroll[key] = 0;
      renderFrame();
      if (same) {
        const sc = qs("#screen");
        if (sc) sc.scrollTop = 0;
      }
      return;
    }
    case "nav-open": {
      const target = el.dataset.screen || el.dataset.target;
      if (!target) return;
      saveCurrentScroll();
      runtime.tab = "settings";
      if (runtime.stack[runtime.stack.length - 1] !== target) runtime.stack.push(target);
      runtime.scroll[routeKey()] = 0;
      renderFrame();
      return;
    }
    case "nav-back": {
      saveCurrentScroll();
      runtime.stack.pop();
      renderFrame();
      return;
    }
    case "open-about": {
      saveCurrentScroll();
      runtime.tab = "settings";
      if (runtime.stack[runtime.stack.length - 1] !== "about") runtime.stack.push("about");
      runtime.scroll[routeKey()] = 0;
      renderFrame();
      return;
    }
    case "close-sheet": {
      closeSheet();
      return;
    }

    /* -------- connection -------- */
    case "toggle-connect":
    case "slider-connect": {
      toggleConnect();
      return;
    }
    case "ping-active": {
      const active = selectedServer();
      if (!active) {
        showToast("No Config Selected!", { type: "error" });
        return;
      }
      pingServer(active.id);
      return;
    }
    case "ping-server": {
      pingServer(el.dataset.id);
      return;
    }
    case "ping-group": {
      pingGroup(el.dataset.id);
      return;
    }
    case "ping-all": {
      pingAll();
      return;
    }
    case "open-auto-select": {
      openAutoSelectSheet();
      return;
    }
    case "auto-select-start": {
      const groupId = el.dataset.group || null;
      closeSheet();
      const pick = fastestServer({ groupId, limit: 10 });
      if (!pick) {
        showToast("No valid config available for Smart Connect.", { type: "error" });
        return;
      }
      if (runtime.connected) {
        selectServer(pick.id);
      } else {
        showToast(`Auto Select picked ${pick.flag} ${pick.remark}`, { type: "info", iconName: "gauge" });
        connectNow({ forceServerId: pick.id, autoSelect: true });
      }
      return;
    }

    /* -------- lists / groups / servers -------- */
    case "toggle-group": {
      const id = el.dataset.id;
      const group = groupById(id);
      if (!group) return;
      const currently = id in runtime.expandedGroups ? Boolean(runtime.expandedGroups[id]) : serversInGroup(id).some((s) => s.selected) || id === "local";
      const next = !currently;
      runtime.expandedGroups[id] = next;
      const card = el.closest(".group-card") || qs(`.group-card[data-group="${CSS.escape(id)}"]`);
      if (!card) {
        renderFrame();
        return;
      }
      card.classList.toggle("is-open", next);
      const chev = qs(".group-chev", card);
      if (chev) chev.classList.toggle("is-open", next);
      const toggleBtn = qs(".group-toggle", card);
      if (toggleBtn) toggleBtn.setAttribute("aria-expanded", String(next));
      const existing = qs(":scope > .group-body", card);
      if (next) {
        if (existing) existing.remove();
        const body = document.createElement("div");
        body.className = "group-body is-animating";
        body.innerHTML = groupBodyHtml(group, { context: runtime.tab === "configs" ? "configs" : "home" });
        card.appendChild(body);
        const targetHeight = body.scrollHeight;
        body.style.height = "0px";
        body.style.opacity = "0";
        void body.offsetHeight;
        body.style.height = `${targetHeight}px`;
        body.style.opacity = "1";
        let finished = false;
        let timer = 0;
        const onEnd = (event) => {
          if (event.target === body && event.propertyName === "height") finish();
        };
        const finish = () => {
          if (finished) return;
          finished = true;
          clearTimeout(timer);
          body.removeEventListener("transitionend", onEnd);
          body.style.height = "";
          body.classList.remove("is-animating");
        };
        body.__cancelOpen = () => {
          finished = true;
          clearTimeout(timer);
          body.removeEventListener("transitionend", onEnd);
        };
        body.addEventListener("transitionend", onEnd);
        timer = setTimeout(finish, 340);
      } else if (existing) {
        existing.__cancelOpen?.();
        existing.classList.add("is-animating");
        const startHeight = existing.offsetHeight;
        existing.style.height = `${startHeight}px`;
        void existing.offsetHeight;
        existing.style.height = "0px";
        existing.style.opacity = "0";
        let finished = false;
        let timer = 0;
        const onEnd = (event) => {
          if (event.target === existing && event.propertyName === "height") finish();
        };
        const finish = () => {
          if (finished) return;
          finished = true;
          clearTimeout(timer);
          existing.removeEventListener("transitionend", onEnd);
          existing.remove();
        };
        existing.addEventListener("transitionend", onEnd);
        timer = setTimeout(finish, 340);
      }
      return;
    }
    case "dismiss-announcement": {
      const group = groupById(el.dataset.id);
      if (!group) return;
      group.hiddenAnnouncement = true;
      saveState();
      renderFrame();
      showToast("Announcement hidden.", { type: "info", iconName: "bell" });
      return;
    }
    case "select-server": {
      selectServer(el.dataset.id);
      return;
    }
    case "open-server":
    case "server-detail": {
      openServerDetail(el.dataset.id);
      return;
    }
    case "server-select": {
      const id = el.dataset.id;
      closeSheet();
      selectServer(id);
      return;
    }
    case "server-menu": {
      openServerMenu(el.dataset.id);
      return;
    }
    case "group-menu": {
      openGroupMenu(el.dataset.id);
      return;
    }
    case "server-edit": {
      openEditServer(el.dataset.id);
      return;
    }
    case "server-raw": {
      openRawConfigSheet(el.dataset.id);
      return;
    }
    case "server-delete": {
      const server = serverById(el.dataset.id);
      if (!server) return;
      const ok = await openConfirm({
        title: "Delete Configuration?",
        message: `Remove “${server.remark}” from this device? This cannot be undone.`,
        confirmLabel: "Delete",
        tone: "danger",
        iconName: "trash",
      });
      if (!ok) return;
      closeSheet();
      deleteServer(server.id);
      return;
    }
    case "server-fetch-cert": {
      const server = serverById(el.dataset.id);
      if (!server) return;
      const seed = `${server.address}:${server.port}:${server.sni || ""}:${server.remark}`;
      let hash = 0;
      for (let i = 0; i < seed.length; i += 1) hash = (Math.imul(hash, 31) + seed.charCodeAt(i)) >>> 0;
      const chunks = [];
      let cur = hash || 0x9e3779b9;
      for (let i = 0; i < 8; i += 1) {
        cur = (Math.imul(cur, 1103515245) + 12345) >>> 0;
        chunks.push(cur.toString(16).padStart(8, "0"));
      }
      server.certFingerprint = `SHA256:${chunks.join(":").toUpperCase()}`;
      saveState();
      showToast("Certificate fingerprint fetched.", { type: "success", iconName: "lock" });
      openServerDetail(server.id);
      return;
    }
    case "server-copy-configs":
    case "copy-group-configs": {
      const gid = el.dataset.group || el.dataset.id;
      await clipboardText(groupUris(gid), "All Configs copied to clipboard");
      return;
    }
    case "share-server": {
      openShareSheet(el.dataset.id);
      return;
    }
    case "share-raw": {
      const server = serverByIdOrToast(el.dataset.id);
      if (!server) return;
      let uri = "";
      try {
        uri = buildUri(server);
      } catch {
        uri = "";
      }
      if (!uri) {
        showToast("Exporting failed!", { type: "error" });
        return;
      }
      try {
        if (navigator.share) {
          await navigator.share({ title: server.remark, text: uri });
          return;
        }
      } catch (err) {
        if (err?.name === "AbortError") return;
      }
      await clipboardText(uri, "Share link copied to clipboard");
      return;
    }
    case "qr-server": {
      openQrSheet({ kind: "server", id: el.dataset.id });
      return;
    }
    case "qr-group": {
      const group = groupById(el.dataset.id);
      if (!group) return;
      openQrSheet({ kind: group.type === "subscription" ? "subscription" : "group", id: group.id });
      return;
    }
    case "lock-share": {
      openLockShareSheet({ type: el.dataset.type || "server", id: el.dataset.id || "" });
      return;
    }

    /* -------- copy helpers -------- */
    case "copy-text":
    case "copy-qr": {
      await clipboardText(el.dataset.value || "", el.dataset.toast || "Copied!");
      return;
    }
    case "copy-uri": {
      const server = serverByIdOrToast(el.dataset.id);
      if (!server) return;
      let uri = "";
      try {
        uri = buildUri(server);
      } catch {
        showToast("Wrong v2ray uri!", { type: "error" });
        return;
      }
      await clipboardText(uri, "Copied!");
      return;
    }
    case "copy-json": {
      const server = serverByIdOrToast(el.dataset.id);
      if (!server) return;
      await clipboardText(JSON.stringify(serverToJsonObject(server), null, 2), "V2ray json copied to clipboard");
      return;
    }
    case "copy-url": {
      const server = serverByIdOrToast(el.dataset.id);
      if (!server) return;
      await clipboardText(`${server.address}:${server.port}`, "Copied!");
      return;
    }

    /* -------- manual / raw / import -------- */
    case "open-manual": {
      runtime.sheetState.manualDraft = null;
      runtime.sheetState.manualRaw = "";
      openManualSheet("form");
      return;
    }
    case "manual-tab": {
      const tab = el.dataset.tab === "raw" ? "raw" : "form";
      const raw = qs("#raw-editor");
      if (raw) runtime.sheetState.manualRaw = raw.value;
      openManualSheet(tab);
      return;
    }
    case "raw-paste": {
      await pasteRawEditor();
      return;
    }
    case "raw-validate": {
      const ta = qs("#raw-editor");
      const result = updateRawEditorUI();
      if (!ta || !ta.value.trim()) {
        showToast("Clipboard is empty!", { type: "error" });
      } else if (result?.valid) {
        showToast(`✓ VALID · ${result.servers.length} config${result.servers.length === 1 ? "" : "s"} detected`, { type: "success", iconName: "check" });
      } else {
        showToast(result?.kind === "json" ? "Wrong v2ray json!" : "Wrong v2ray uri!", { type: "error" });
      }
      return;
    }
    case "raw-save-new": {
      saveRawNew();
      return;
    }
    case "raw-save-edit": {
      saveRawEdit();
      return;
    }
    case "import-clipboard": {
      const text = await readClipboardText();
      if (text === null) {
        openClipboardImportSheet();
        return;
      }
      if (!text.trim()) {
        openClipboardImportSheet();
        return;
      }
      const res = importFromText(text, { origin: "clipboard" });
      if (res.count) closeSheet();
      return;
    }
    case "clipboard-import-submit": {
      const ta = qs("#clipboard-import-text");
      const text = ta ? ta.value : "";
      if (!text.trim()) {
        showToast("Clipboard is empty!", { type: "error" });
        return;
      }
      const res = importFromText(text, { origin: "clipboard" });
      if (res.count) closeSheet();
      return;
    }
    case "import-file": {
      const input = qs("#file-import");
      if (input) {
        input.value = "";
        input.click();
      }
      return;
    }
    case "open-scanner": {
      openScannerSheet();
      return;
    }
    case "scanner-pick-photo": {
      const input = qs("#photo-input");
      if (input) {
        input.value = "";
        input.click();
      }
      return;
    }
    case "scanner-import-text": {
      const ta = qs("#scanner-manual-text");
      const text = ta ? ta.value.trim() : "";
      if (!text) {
        showToast("Scan failed!", { type: "error", iconName: "scan" });
        return;
      }
      const res = importFromText(text, { origin: "qr" });
      if (res.count) closeSheet();
      return;
    }

    /* -------- subscription / sort / pins -------- */
    case "open-subscription": {
      openAddSubscription();
      return;
    }
    case "open-sub-edit": {
      openAddSubscription(el.dataset.id || el.dataset.target || "");
      return;
    }
    case "update-sub": {
      updateSubscription(el.dataset.id);
      closeSheet();
      return;
    }
    case "update-all-subs": {
      updateAllSubscriptions();
      return;
    }
    case "open-sort": {
      openSortSheet();
      return;
    }
    case "sort-set": {
      state.settings.sortBy = el.dataset.value || "default";
      saveState();
      renderFrame();
      openSortSheet();
      return;
    }
    case "group-toggle-pin": {
      const group = groupById(el.dataset.id);
      if (!group) return;
      group.pinned = !group.pinned;
      saveState();
      renderFrame();
      openSortSheet();
      return;
    }
    case "toggle-pin-group": {
      const group = groupById(el.dataset.id);
      if (!group) return;
      group.pinned = !group.pinned;
      saveState();
      closeSheet();
      showToast(group.pinned ? `“${group.name}” pinned.` : `“${group.name}” unpinned.`, { type: "success", iconName: "pin" });
      renderFrame();
      return;
    }
    case "sort-group-up":
    case "sort-group-down": {
      const groups = state.groups;
      const idx = groups.findIndex((g) => g.id === el.dataset.id);
      if (idx < 0) return;
      const swap = action === "sort-group-up" ? idx - 1 : idx + 1;
      if (swap < 0 || swap >= groups.length) return;
      [groups[idx], groups[swap]] = [groups[swap], groups[idx]];
      saveState();
      renderFrame();
      openSortSheet();
      return;
    }
    case "remove-group": {
      const group = groupById(el.dataset.id);
      if (!group) return;
      const count = serversInGroup(group.id).length;
      const ok = await openConfirm({
        title: "Remove Group?",
        message: `Remove “${group.name}” and its ${count} configuration${count === 1 ? "" : "s"}? This cannot be undone.`,
        confirmLabel: "Remove",
        tone: "danger",
        iconName: "trash",
      });
      if (!ok) return;
      closeSheet();
      removeGroup(group.id);
      return;
    }
    case "remove-local": {
      const count = serversInGroup("local").length;
      if (!count) {
        showToast("All Local Configs removed.", { type: "info", iconName: "trash" });
        return;
      }
      const ok = await openConfirm({
        title: "Remove Local Configs?",
        message: `Remove all ${count} local configuration${count === 1 ? "" : "s"}? This cannot be undone.`,
        confirmLabel: "Remove All",
        tone: "danger",
        iconName: "trash",
      });
      if (!ok) return;
      closeSheet();
      removeLocalConfigs();
      return;
    }

    /* -------- server form chain ordering -------- */
    case "chain-move-up":
    case "chain-move-down": {
      const item = el.closest(".chain-item");
      const list = el.closest(".chain-list");
      if (!item || !list) return;
      if (action === "chain-move-up" && item.previousElementSibling) {
        list.insertBefore(item, item.previousElementSibling);
      } else if (action === "chain-move-down" && item.nextElementSibling) {
        list.insertBefore(item.nextElementSibling, item);
      }
      refreshChainUI(list);
      return;
    }

    /* -------- appearance / device -------- */
    case "set-pref": {
      const key = el.dataset.key;
      const value = el.dataset.value;
      if (!key || value === undefined) return;
      state.prefs[key] = value;
      saveState();
      renderFrame();
      if (key === "navStyle") showToast(`Navigation style: ${value === "legacy" ? "Legacy" : "Glassy"}.`, { type: "info", iconName: "palette" });
      return;
    }
    case "set-app-icon": {
      const value = el.dataset.icon === "pro" ? "pro" : "v2box";
      if (state.prefs.appIcon === value) return;
      state.prefs.appIcon = value;
      saveState();
      renderFrame();
      showToast(`App icon changed to ${value === "pro" ? "V2Box Pro" : "V2Box"}.`, { type: "success", iconName: "check" });
      return;
    }
    case "reset-appearance": {
      const ok = await openConfirm({
        title: "Reset Appearance Settings?",
        message: "Theme, navigation style, app icon and connection button options return to their defaults.",
        confirmLabel: "Reset",
        tone: "danger",
        iconName: "palette",
      });
      if (!ok) return;
      Object.assign(state.prefs, {
        theme: "system",
        navStyle: "glassy",
        legacySlider: true,
        appIcon: "v2box",
        fabSize: "medium",
        fabFixed: true,
        fabOnlyHome: false,
      });
      saveState();
      renderFrame();
      showToast("Appearance reset to defaults.", { type: "success", iconName: "refresh" });
      return;
    }
    case "reset-user-agent": {
      if (!state.device) state.device = {};
      state.device.userAgent = DEFAULT_USER_AGENT;
      persistDevice();
      saveState();
      renderFrame();
      showToast("User-Agent reset.", { type: "success", iconName: "refresh" });
      return;
    }
    case "request-location": {
      showToast("Requesting location permission…", { type: "info", iconName: "pin" });
      setTimeout(() => {
        runtime.locationGranted = true;
        if (state.device) state.device.locationGranted = true;
        persistDevice();
        showToast("Location permission granted.", { type: "success", iconName: "pin" });
        renderFrame();
      }, 450);
      return;
    }

    /* -------- settings: generic toggles in Reset / Sheets / etc. -------- */
    case "reset-tunnel": {
      const ok = await openConfirm({
        title: "Reset Tunnel Configuration?",
        message: "Reinstall the VPN profile. Any active simulated connection will be stopped and local runtime state cleared. Do you want to continue?",
        confirmLabel: "Reset Tunnel",
        tone: "danger",
        iconName: "shield",
      });
      if (!ok) return;
      disconnectNow({ silent: true });
      runtime.session = { upMb: 0, downMb: 0 };
      runtime.resolvedIp = "";
      runtime.resolvedFlag = "";
      addLog("access", "tunnel configuration reset");
      saveState();
      renderFrame();
      showToast("Tunnel configuration reset.", { type: "success", iconName: "shield" });
      return;
    }
    case "reset-settings": {
      const ok = await openConfirm({
        title: "Reset Settings?",
        message: "Reset Settings (reset settings only). Routing rules, DNS, tunnel options and test settings return to defaults. Your configurations are kept.",
        confirmLabel: "Reset Settings",
        tone: "danger",
        iconName: "refresh",
      });
      if (!ok) return;
      state.settings = createDefaultSettings();
      ensureStateShape();
      saveState();
      renderFrame();
      showToast("Settings reset.", { type: "success", iconName: "refresh" });
      return;
    }
    case "reset-app-data": {
      const ok = await openConfirm({
        title: "Reset App Data?",
        message: "Reset App Data (reset all database). All configurations, subscriptions, backups and settings will be deleted and default demo data will be restored.",
        confirmLabel: "Reset App Data",
        tone: "danger",
        iconName: "database",
      });
      if (!ok) return;
      resetAll({ onboarding: false });
      renderFrame();
      showToast("App data reset.", { type: "success", iconName: "database" });
      return;
    }
    case "erase-data": {
      const ok = await openConfirm({
        title: "Erase V2Box Data?",
        message: "Delete all local data and restart the first-run setup? Configs, subscriptions, routing rules, DNS, backups and preferences will be erased.",
        confirmLabel: "Erase Everything",
        tone: "danger",
        iconName: "trash",
      });
      if (!ok) return;
      resetAll({ onboarding: true });
      runtime.onboardStep = 0;
      runtime.onboardDraft = { routingPreset: "global", interface: "auto", navStyle: "glassy" };
      runtime.onboardScroll = 0;
      runtime.expandedGroups = {};
      runtime.locationGranted = false;
      renderFrame();
      showToast("All data erased.", { type: "info", iconName: "trash" });
      return;
    }

    /* -------- iCloud backup (local simulation) -------- */
    case "backup-now": {
      createBackup();
      saveState();
      renderFrame();
      showToast("Backup created.", { type: "success", iconName: "cloudUp" });
      return;
    }
    case "backup-restore": {
      const backup = state.backups.find((b) => b.id === el.dataset.id);
      if (!backup) return;
      const ok = await openConfirm({
        title: "Restore Backup?",
        message: `Restore “${backup.label}” from ${formatDate(backup.createdAt)}? Current configs, subscriptions and settings will be replaced.`,
        confirmLabel: "Restore",
        tone: "danger",
        iconName: "refresh",
      });
      if (!ok) return;
      restoreBackup(backup.id);
      showToast("Backup restored.", { type: "success", iconName: "success" });
      return;
    }
    case "backup-delete": {
      const backup = state.backups.find((b) => b.id === el.dataset.id);
      if (!backup) return;
      const ok = await openConfirm({
        title: "Delete Backup?",
        message: `Delete “${backup.label}”? This cannot be undone.`,
        confirmLabel: "Delete",
        tone: "danger",
        iconName: "trash",
      });
      if (!ok) return;
      deleteBackup(backup.id);
      showToast("Backup deleted.", { type: "info", iconName: "trash" });
      return;
    }

    /* -------- DNS -------- */
    case "dns-add": {
      openDnsEditSheet("");
      return;
    }
    case "dns-edit": {
      openDnsEditSheet(el.dataset.id || "");
      return;
    }
    case "dns-pick-default": {
      openDnsPickerSheet();
      return;
    }
    case "dns-set-default": {
      const dns = state.settings.dns;
      dns.defaultDns = el.dataset.id || "";
      saveState();
      closeSheet();
      renderFrame();
      showToast(`Default DNS set to ${dns.defaultDns === "" ? "System" : dns.servers.find((s) => s.id === dns.defaultDns)?.name || "System"}.`, { type: "success", iconName: "dns" });
      return;
    }

    /* -------- On Demand -------- */
    case "ondemand-add": {
      openOnDemandRuleSheet("");
      return;
    }
    case "ondemand-edit": {
      openOnDemandRuleSheet(el.dataset.id || "");
      return;
    }
    case "ondemand-set": {
      setOnDemandDraft(el.dataset.key, el.dataset.value);
      return;
    }
    case "ondemand-ssid-add": {
      addOnDemandSsid();
      return;
    }
    case "ondemand-ssid-remove": {
      removeOnDemandSsid(el.dataset.value || "");
      return;
    }
    case "ondemand-save": {
      saveOnDemandRule();
      return;
    }
    case "ondemand-delete": {
      const rules = state.settings.onDemandRules || [];
      const rule = rules.find((r) => r.id === el.dataset.id);
      if (!rule) return;
      const ok = await openConfirm({
        title: "Delete On Demand Rule?",
        message: "This automatic connection rule will be removed.",
        confirmLabel: "Delete",
        tone: "danger",
        iconName: "trash",
      });
      if (!ok) return;
      state.settings.onDemandRules = rules.filter((r) => r.id !== rule.id);
      saveState();
      renderFrame();
      showToast("On Demand rule removed.", { type: "success", iconName: "clockFast" });
      return;
    }
    case "ondemand-move-up":
    case "ondemand-move-down": {
      const rules = state.settings.onDemandRules || [];
      const idx = rules.findIndex((r) => r.id === el.dataset.id);
      if (idx < 0) return;
      const swap = action === "ondemand-move-up" ? idx - 1 : idx + 1;
      if (swap < 0 || swap >= rules.length) return;
      [rules[idx], rules[swap]] = [rules[swap], rules[idx]];
      saveState();
      renderFrame();
      return;
    }

    /* -------- Routing -------- */
    case "route-edit": {
      openRouteEditSheet(el.dataset.id || "");
      return;
    }
    case "route-set": {
      setRouteDraft(el.dataset.key, el.dataset.value);
      return;
    }
    case "route-save": {
      saveRouteRule();
      return;
    }
    case "route-delete": {
      const rules = state.settings.routing.rules || [];
      const rule = rules.find((r) => r.id === el.dataset.id);
      if (!rule) return;
      const ok = await openConfirm({
        title: "Delete Route Rule?",
        message: "This routing rule will be removed from the ordered list.",
        confirmLabel: "Delete",
        tone: "danger",
        iconName: "trash",
      });
      if (!ok) return;
      state.settings.routing.rules = rules.filter((r) => r.id !== rule.id);
      saveState();
      renderFrame();
      showToast("Route rule removed.", { type: "success", iconName: "route" });
      return;
    }
    case "route-move-up":
    case "route-move-down": {
      const rules = state.settings.routing.rules || [];
      const idx = rules.findIndex((r) => r.id === el.dataset.id);
      if (idx < 0) return;
      const swap = action === "route-move-up" ? idx - 1 : idx + 1;
      if (swap < 0 || swap >= rules.length) return;
      [rules[idx], rules[swap]] = [rules[swap], rules[idx]];
      saveState();
      renderFrame();
      return;
    }
    case "route-presets": {
      openRoutePresetsSheet();
      return;
    }
    case "route-apply-preset": {
      await applyRoutePreset(el.dataset.preset);
      return;
    }
    case "route-import-clipboard": {
      const text = await readClipboardText();
      if (text === null || !text.trim()) {
        openRouteImportSheet();
        return;
      }
      await importRoutesFromText(text);
      return;
    }
    case "route-import-submit": {
      await submitRouteImportSheet();
      return;
    }
    case "route-export-clipboard": {
      await exportRoutesToClipboard();
      return;
    }
    case "route-import-file": {
      const input = qs("#route-file-import");
      if (input) {
        input.value = "";
        input.click();
      }
      return;
    }

    /* -------- Geo assets -------- */
    case "geo-add": {
      openGeoAddSheet();
      return;
    }
    case "geo-refresh": {
      const asset = [...GEO_ASSETS, ...(state.geoCustom || [])].find((a) => a.id === el.dataset.id);
      if (!asset) return;
      if (!runtime.geoUpdates) runtime.geoUpdates = {};
      runtime.geoUpdates[asset.id] = formatDate(Date.now());
      addLog("access", `geo asset refreshed: ${asset.fileName}`);
      renderFrame();
      showToast(`${asset.displayName} updated.`, { type: "success", iconName: "refresh" });
      return;
    }
    case "geo-delete": {
      const asset = (state.geoCustom || []).find((a) => a.id === el.dataset.id);
      if (!asset) return;
      const ok = await openConfirm({
        title: "Remove Geo Asset?",
        message: `Remove “${asset.displayName}” (${asset.fileName}) from your custom geo assets?`,
        confirmLabel: "Remove",
        tone: "danger",
        iconName: "trash",
      });
      if (!ok) return;
      state.geoCustom = (state.geoCustom || []).filter((a) => a.id !== asset.id);
      saveState();
      renderFrame();
      showToast("Geo asset removed.", { type: "success", iconName: "database" });
      return;
    }

    /* -------- Logs -------- */
    case "logs-tab": {
      runtime.logsTab = el.dataset.tab || "access";
      renderFrame();
      return;
    }
    case "logs-copy": {
      const tab = el.dataset.tab || runtime.logsTab || "access";
      const entries = state.logs?.[tab] || [];
      if (!entries.length) {
        showToast("No logs to copy.", { type: "info", iconName: "terminal" });
        return;
      }
      const text = entries.map((e) => `${formatDateTime(e.ts)}  ${e.text}`).join("\n");
      await clipboardText(text, "Logs copied to clipboard");
      return;
    }
    case "logs-clear": {
      const tab = el.dataset.tab || runtime.logsTab || "access";
      const entries = state.logs?.[tab] || [];
      if (!entries.length) {
        showToast("No logs to clear.", { type: "info", iconName: "terminal" });
        return;
      }
      const label = tab === "dns" ? "DNS Log" : tab === "error" ? "Error Log" : "Access Log";
      const ok = await openConfirm({
        title: `Clear ${label}?`,
        message: `Clear ${entries.length} entr${entries.length === 1 ? "y" : "ies"} from the ${label.toLowerCase()}?`,
        confirmLabel: "Clear Log",
        tone: "danger",
        iconName: "trash",
      });
      if (!ok) return;
      if (!state.logs) state.logs = { access: [], error: [], dns: [] };
      state.logs[tab] = [];
      saveState();
      renderFrame();
      showToast(`${label} cleared.`, { type: "success", iconName: "terminal" });
      return;
    }

    /* -------- Diagnostics -------- */
    case "diag-system-proxy":
    case "diag-routing":
    case "diag-config-files":
    case "diag-crash-logs": {
      openDiagSheet(action.replace(/^diag-/, ""));
      return;
    }
    case "diag-refresh": {
      openDiagSheet(el.dataset.kind || "system-proxy");
      showToast("System proxy settings refreshed.", { type: "info", iconName: "refresh" });
      return;
    }
    case "diag-config-download": {
      const pre = qs(".sheet-body .config-preview");
      const text = pre ? pre.textContent : "{}";
      if (downloadText("config.json", text, "application/json")) {
        showToast("config.json saved.", { type: "success", iconName: "download" });
      }
      return;
    }
    case "diag-crash-clear": {
      runtime.crashLogs = [];
      openDiagSheet("crash-logs");
      showToast("Crash logs cleared.", { type: "success", iconName: "trash" });
      return;
    }

    /* -------- Documents / links -------- */
    case "open-doc": {
      const target = el.dataset.target || "";
      if (el.dataset.url || target === "external") {
        openDocSheet(target, { url: el.dataset.url || "", title: el.dataset.title || "External Link" });
      } else {
        openDocSheet(target);
      }
      return;
    }
    case "doc-open-external": {
      openExternalUrl(el.dataset.url || "https://t.me/v2box");
      return;
    }
    case "doc-rate-submit": {
      addLog("access", "rated V2Box 5 stars");
      closeSheet();
      showToast("Thanks for rating V2Box 5 stars!", { type: "success", iconName: "success" });
      return;
    }

    /* -------- Update / migration -------- */
    case "open-update-flow": {
      openUpdateFlowSheet();
      return;
    }
    case "update-style": {
      runtime.sheetState.updateStyle = el.dataset.value === "legacy" ? "legacy" : "glassy";
      renderUpdateStyleSheet();
      return;
    }
    case "update-continue": {
      startUpdateMigration();
      return;
    }
    case "update-preview-migration": {
      startMigrationPreview();
      return;
    }
    case "migration-skip": {
      skipMigrationPreview();
      return;
    }
    case "migration-finish": {
      finishMigrationSheet();
      return;
    }

    /* -------- Password prompt -------- */
    case "password-cancel": {
      runtime.sheetState.pendingBundle = null;
      closeSheet();
      return;
    }
    case "toggle-password": {
      const input = qs("#password-input");
      if (!input) return;
      const show = input.type === "password";
      input.type = show ? "text" : "password";
      el.setAttribute("aria-label", show ? "Hide password" : "Show password");
      el.innerHTML = icon(show ? "eyeOff" : "eye", 17);
      input.focus();
      return;
    }

    case "noop": {
      return;
    }
    default: {
      console.warn("[v2box] Unhandled action:", action);
      showToast(`Action “${action}” is not available.`, { type: "info", iconName: "info" });
    }
  }
}

/* --------------------------------- events --------------------------------- */

document.addEventListener("click", (event) => {
  const target = event.target instanceof Element ? event.target : null;
  if (!target) return;
  const el = target.closest("[data-action]");
  if (!el) return;
  if (el.disabled) return;
  const action = el.dataset.action;
  if (!action) return;
  if (event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
  Promise.resolve(runAction(action, el)).catch((err) => {
    console.error("[v2box] action failed:", action, err);
    showToast("Something went wrong. Please try again.", { type: "error", iconName: "warning" });
  });
});

document.addEventListener("keydown", (event) => {
  if (event.key !== "Enter" && event.key !== " ") return;
  const target = event.target;
  if (!(target instanceof Element)) return;
  if (target.id === "ondemand-ssid-input" && event.key === "Enter") {
    event.preventDefault();
    addOnDemandSsid();
    return;
  }
  if (target.matches('[role="button"][tabindex]')) {
    event.preventDefault();
    target.click();
  }
});

const RERENDER_ON_CHANGE = new Set([
  "settings.sortBy",
  "settings.combineMode",
  "settings.combineWifiCellular",
  "settings.killSwitch",
  "settings.proxyInterface",
  "settings.socksPort",
  "prefs.legacySlider",
  "prefs.fabSize",
  "prefs.fabFixed",
  "prefs.fabOnlyHome",
]);

function syncDerivedUI(path) {
  if (path === "prefs.theme") {
    applyTheme();
    return;
  }
  if (path === "settings.smartConnect") {
    const hint = qs(".toggle-card .mini-hint");
    if (hint) {
      hint.textContent = state.settings.smartConnect
        ? "Auto-picks the fastest eligible config on connect."
        : "Enable Smart Connect to use the fastest config automatically.";
    }
  }
  if (path === "settings.shareProxy" || path === "settings.lanSharing") {
    const grid = qs(".proxy-grid");
    if (grid) grid.classList.toggle("is-on", Boolean(state.settings.shareProxy || state.settings.lanSharing));
  }
  if (path === "settings.xhttpOptimization") {
    const input = qs('input[name="xhttpOptimization"]');
    const hint = input?.closest(".card")?.querySelector(".field-hint");
    if (hint) {
      hint.textContent = state.settings.xhttpOptimization === "none"
        ? "No XHTTP optimization is applied."
        : "This option may cause network instability but improves memory usage.";
    }
  }
}

document.addEventListener("change", (event) => {
  const target = event.target;
  if (!(target instanceof HTMLElement)) return;

  if (target.matches('[data-form-change="server-protocol"]')) {
    try {
      handleServerProtocolChange(target);
    } catch (err) {
      console.error("[v2box] protocol change failed", err);
      showToast("Could not switch protocol.", { type: "error" });
    }
    return;
  }

  if (target.matches('input[name="chainIds"]')) {
    const list = qs("#chain-list");
    if (list) refreshChainUI(list);
    return;
  }

  const path = target.dataset.change;
  if (!path) return;

  if (path === "onboard-interface") {
    if (!runtime.onboardDraft) runtime.onboardDraft = { routingPreset: "global", interface: "auto", navStyle: "glassy" };
    runtime.onboardDraft.interface = target.value || "auto";
    return;
  }

  let value;
  if (target.type === "checkbox") {
    if (target.dataset.value !== undefined) {
      value = target.checked ? target.dataset.value : target.dataset.unchecked !== undefined ? target.dataset.unchecked : false;
    } else {
      value = target.checked;
    }
  } else if (target.type === "radio") {
    if (!target.checked) return;
    value = target.value;
  } else {
    value = target.value;
  }
  if (typeof value === "string" && target.dataset.type === "number") {
    const num = Number(value);
    value = Number.isFinite(num) ? num : 0;
  }

  if (path === "device.userAgent") {
    if (!state.device) state.device = {};
    state.device.userAgent = String(value);
    persistDevice();
    saveState();
    return;
  }

  try {
    setPath(state, path, value);
  } catch (err) {
    console.error("[v2box] change failed", path, err);
    return;
  }
  saveState();
  syncDerivedUI(path);
  // Keep the live control in place so CSS transitions (switch thumb, segments,
  // slider, toggle rows) actually animate; only rebuild when layout changes.
  if (RERENDER_ON_CHANGE.has(path)) renderFrame();
});

document.addEventListener("input", (event) => {
  const target = event.target;
  if (!(target instanceof HTMLElement)) return;
  if (target.matches('[data-raw-editor]')) {
    updateRawEditorUI();
    if (sheetOpen()) runtime.sheetState.manualRaw = target.value;
    return;
  }
  const rangeId = target.dataset.rangeDisplay;
  if (rangeId) {
    const display = qs(`#${CSS.escape(rangeId)}`);
    if (display) display.textContent = `${target.dataset.rangePrefix || ""}${target.value}${target.dataset.rangeSuffix || ""}`;
  }
  if (target.id === "wifi-ratio") {
    const card = target.closest(".card");
    const wifi = Number(target.value) || 60;
    const cell = 100 - wifi;
    if (card) {
      const strongs = qsa("label strong", card);
      if (strongs[0]) strongs[0].textContent = `${wifi}%`;
      if (strongs[1]) strongs[1].textContent = `${cell}%`;
      const bar = qs(".ratio-bar span", card);
      if (bar) bar.style.width = `${wifi}%`;
      const scale = qsa(".range-scale span", card);
      if (scale[0]) scale[0].textContent = `WiFi ${wifi}%`;
      if (scale[1]) scale[1].textContent = `Cellular ${cell}%`;
    }
  }
});

document.addEventListener("submit", (event) => {
  const form = event.target;
  if (!(form instanceof HTMLFormElement)) return;
  event.preventDefault();
  const is = (id) => form.id === id || form.dataset.form === id;
  try {
    if (is("server-form") || form.dataset.form === "server") {
      submitServerForm(form);
    } else if (is("lock-share-form") || form.dataset.form === "lock-share") {
      Promise.resolve(handleLockShareSubmit(form)).catch((err) => {
        console.error("[v2box] lock-share failed", err);
        showToast("Exporting failed!", { type: "error" });
      });
    } else if (is("sub-form") || form.dataset.form === "subscription") {
      Promise.resolve(submitSubscriptionForm(form)).catch((err) => {
        console.error("[v2box] subscription failed", err);
        showToast("Adding Subscription failed!", { type: "error" });
      });
    } else if (is("dns-form") || form.dataset.form === "dns") {
      submitDnsForm(form);
    } else if (is("geo-form") || form.dataset.form === "geo") {
      submitGeoForm(form);
    } else if (is("password-form") || form.dataset.form === "password") {
      const bundle = runtime.sheetState.pendingBundle;
      if (!bundle) {
        closeSheet();
        return;
      }
      Promise.resolve(submitPasswordForm(form, bundle)).catch((err) => {
        console.error("[v2box] password import failed", err);
        showToast("Importing failed!", { type: "error" });
      });
    }
  } catch (err) {
    console.error("[v2box] submit failed", err);
    showToast("Something went wrong. Please try again.", { type: "error" });
  }
});

/* ------------------------------ file pickers ------------------------------ */

qs("#file-import")?.addEventListener("change", (event) => {
  const input = event.target;
  const file = input.files && input.files[0];
  input.value = "";
  handleImportFile(file).catch((err) => {
    console.error("[v2box] file import failed", err);
    showToast("Importing failed!", { type: "error" });
  });
});

qs("#route-file-import")?.addEventListener("change", (event) => {
  const input = event.target;
  const file = input.files && input.files[0];
  input.value = "";
  if (!file) return;
  readFileText(file)
    .then((text) => importRoutesFromText(text))
    .catch((err) => {
      console.error("[v2box] route file import failed", err);
      showToast("Importing failed!", { type: "error" });
    });
});

qs("#photo-input")?.addEventListener("change", (event) => {
  const input = event.target;
  const file = input.files && input.files[0];
  input.value = "";
  if (!file) return;
  decodeQrFromFile(file)
    .then((text) => {
      if (!text) {
        showToast("Scan failed!", { type: "error", iconName: "scan" });
        return;
      }
      const res = importFromText(text, { origin: "qr" });
      if (res.count) closeSheet();
    })
    .catch((err) => {
      console.warn("[v2box] QR decode failed", err);
      showToast("Scan failed!", { type: "error", iconName: "scan" });
    });
});

/* ---------------------------------- boot ---------------------------------- */

ensureStateShape();
applyTheme();
initUI();
bindRender(renderFrame);
renderFrame();
