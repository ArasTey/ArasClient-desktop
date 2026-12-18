import { esc, qs, qsa, uid } from "../lib/dom.js";
import { icon } from "../lib/icons.js";
import { field, infoNote, pingBadge, protocolChip } from "../lib/components.js";
import { state, serverById, groupById, serversInGroup, saveState } from "../store.js";
import {
  PROTOCOLS,
  PROTOCOL_ORDER,
  PROTOCOL_FIELDS,
  NETWORK_OPTIONS,
  SECURITY_OPTIONS,
  createEmptyServer,
  isSecretKey,
  maskValue,
  pingTone,
} from "../data.js";
import { runtime, render } from "../runtime.js";
import {
  openSheet,
  updateSheet,
  closeSheet,
  showToast,
  qrSvg,
  copyText,
} from "../ui.js";
import {
  buildUri,
  normalizeServer,
  serverToJsonObject,
  validateRawInput,
  guessFlag,
  parseImportedText,
} from "../lib/uri.js";
import {
  addOrUpdateServer,
  addImportedServers,
  selectServer,
  pingServer,
  reloadConnection,
  ensureStateShape,
} from "../ops.js";

/* ----------------------------- server edit form ----------------------------- */

function propValue(draft, key) {
  const v = draft[key];
  return v === undefined || v === null ? "" : String(v);
}

export function renderServerFormBody(draft, { isNew = false } = {}) {
  const protocol = draft.protocol || "vless";
  const pFields = PROTOCOL_FIELDS[protocol] || [];
  const protocolOptions = PROTOCOL_ORDER.map((p) => [p, PROTOCOLS[p]?.label || p]);
  const flagOptions = [["🌐", "🌐 Global"], ["🇯🇵", "🇯🇵 Japan"], ["🇩🇪", "🇩🇪 Germany"], ["🇸🇬", "🇸🇬 Singapore"], ["🇺🇸", "🇺🇸 United States"], ["🇬🇧", "🇬🇧 United Kingdom"], ["🇳🇱", "🇳🇱 Netherlands"], ["🇫🇷", "🇫🇷 France"], ["🇨🇭", "🇨🇭 Switzerland"], ["🇦🇪", "🇦🇪 UAE"], ["🇮🇷", "🇮🇷 Iran"], ["🇹🇷", "🇹🇷 Türkiye"], ["🇷🇺", "🇷🇺 Russia"], ["🇨🇳", "🇨🇳 China"]];
  const flagList = flagOptions.map(([v]) => v);
  if (draft.flag && !flagList.includes(draft.flag)) flagOptions.unshift([draft.flag, `${draft.flag} Custom`]);

  const protoHtml = pFields
    .map((def) =>
      field({
        label: def.label,
        name: def.key,
        value: propValue(draft, def.key),
        type: def.type || "text",
        placeholder: def.placeholder || "",
        required: Boolean(def.required),
        mono: Boolean(def.mono),
        inputmode: def.inputmode || "",
        rows: 4,
        options: def.options || null,
        hint: def.hint || "",
      })
    )
    .join("");

  const chainHtml = protocol === "chain" ? renderChainSection(draft) : "";

  return `
    <section class="form-section">
      <h3 class="form-section-title">${icon("server", 15)} General</h3>
      <div class="form-grid">
        ${field({ label: "Name", name: "remark", value: propValue(draft, "remark"), placeholder: "Tokyo Edge 01", required: true, autofocus: isNew })}
        ${field({ label: "Address", name: "address", value: propValue(draft, "address"), placeholder: "example.com", required: protocol !== "chain", mono: true })}
        ${field({ label: "Port", name: "port", value: propValue(draft, "port") || String(createEmptyServer(protocol).port), type: "number", inputmode: "numeric", min: 1, max: 65535, required: true })}
        <div class="field">
          <label class="field-label" for="server-flag-select">Flag</label>
          <select id="server-flag-select" class="input select" name="flag">
            ${flagOptions.map(([val, label]) => `<option value="${esc(val)}" ${draft.flag === val || (!draft.flag && val === "🌐") ? "selected" : ""}>${esc(label)}</option>`).join("")}
          </select>
        </div>
      </div>
      <div class="field">
        <label class="field-label" for="server-protocol-select">Protocol</label>
        <select id="server-protocol-select" class="input select" name="protocol" data-form-change="server-protocol">
          ${protocolOptions.map(([val, label]) => `<option value="${val}" ${protocol === val ? "selected" : ""}>${esc(label)}</option>`).join("")}
        </select>
      </div>
      <p class="field-hint">${esc(PROTOCOLS[protocol]?.label || protocol)} share links and QR codes are generated from these fields.</p>
    </section>

    <section class="form-section">
      <h3 class="form-section-title">${icon("key", 15)} ${esc(PROTOCOLS[protocol]?.label || protocol)} Settings</h3>
      ${protoHtml || `<p class="field-hint">No protocol-specific fields are required. Enter the server address and port above.</p>`}
      ${protocol === "pingtunnel" ? infoNote("make sure use socks5 mode in server", "info") : ""}
      ${protocol === "dnstt" || protocol === "masterdns" ? infoNote("A resolver has to reach the internet outside the tunnel, and it has to resolve into the tunnel's zone.", "info") : ""}
      ${protocol === "chain" ? chainHtml : ""}
    </section>

    <section class="form-section">
      <h3 class="form-section-title">${icon("layers", 15)} Transport & TLS</h3>
      <div class="form-grid two">
        <div class="field">
          <label class="field-label" for="server-network-select">Network</label>
          <select id="server-network-select" class="input select" name="network">
            ${NETWORK_OPTIONS.map(([val, label]) => `<option value="${val}" ${(draft.network || "tcp") === val ? "selected" : ""}>${esc(label)}</option>`).join("")}
          </select>
        </div>
        <div class="field">
          <label class="field-label" for="server-security-select">Security</label>
          <select id="server-security-select" class="input select" name="security">
            ${SECURITY_OPTIONS.map(([val, label]) => `<option value="${val}" ${(draft.security || "none") === val ? "selected" : ""}>${esc(label)}</option>`).join("")}
          </select>
        </div>
        ${field({ label: "SNI", name: "sni", value: propValue(draft, "sni"), placeholder: "www.example.com", mono: true })}
        ${field({ label: "Fingerprint", name: "fingerprint", value: propValue(draft, "fingerprint"), placeholder: "chrome", mono: true })}
        ${field({ label: "Host", name: "host", value: propValue(draft, "host"), placeholder: "cdn.example.com", mono: true })}
        ${field({ label: "Path", name: "path", value: propValue(draft, "path"), placeholder: "/ws", mono: true })}
        ${field({ label: "ALPN", name: "alpn", value: propValue(draft, "alpn"), placeholder: "h2, http/1.1", mono: true })}
        ${field({ label: "Header Type", name: "headerType", value: propValue(draft, "headerType"), placeholder: "none" })}
        ${field({ label: "gRPC Service Name", name: "serviceName", value: propValue(draft, "serviceName"), placeholder: "grpc" })}
        <div class="field">
          <label class="field-label" for="server-xhttp-mode">XHTTP Mode</label>
          <select id="server-xhttp-mode" class="input select" name="xhttpMode">
            ${["auto", "none", "normal", "aggressive"].map((val) => `<option value="${val}" ${(draft.xhttpMode || "auto") === val ? "selected" : ""}>${val === "auto" ? "Auto" : val[0].toUpperCase() + val.slice(1)}</option>`).join("")}
          </select>
        </div>
      </div>
    </section>

    <section class="form-section">
      <h3 class="form-section-title">${icon("shield", 15)} SNI Spoofing (Experimental)</h3>
      <div class="form-grid two">
        ${field({ label: "Fake SNI", name: "fakeSni", value: propValue(draft, "fakeSni"), placeholder: "e.g. www.speedtest.net", mono: true })}
        ${field({ label: "Connect IP", name: "connectIp", value: propValue(draft, "connectIp"), placeholder: "e.g. 203.0.113.10", mono: true })}
      </div>
      <p class="field-hint">Both fields are required; spoofing is skipped if either is empty.</p>
      <p class="field-hint">You do not need to change the server Address and Port above — they are rewritten automatically when spoofing runs.</p>
    </section>
  `;
}

export function renderChainSection(draft) {
  const currentIds = String(draft.chainIds || "").split(",").map((x) => x.trim()).filter(Boolean);
  const others = state.servers.filter((s) => s.id !== draft.id && s.protocol !== "chain");
  const ordered = [];
  for (const id of currentIds) {
    const found = others.find((s) => s.id === id);
    if (found && !ordered.includes(found)) ordered.push(found);
  }
  for (const s of others) if (!ordered.includes(s)) ordered.push(s);
  return `<div class="chain-box">
    <div class="chain-box-head">
      <div><strong>Proxy chain</strong><p class="field-hint">Tick servers to include them in order. Use the arrows to reorder hops.</p></div>
      <span class="chip chip-type" id="chain-count">${currentIds.length} hops</span>
    </div>
    ${ordered.length
      ? `<div class="chain-list" id="chain-list">${ordered.map((s) => {
          const checked = currentIds.includes(s.id);
          const order = checked ? currentIds.indexOf(s.id) + 1 : "";
          return `<div class="chain-item ${checked ? "is-checked" : ""}" data-chain-id="${esc(s.id)}">
            <span class="chain-order" data-chain-order>${order}</span>
            <label class="chain-label">
              <input type="checkbox" name="chainIds" value="${esc(s.id)}" ${checked ? "checked" : ""}>
              <span class="chain-name">${esc(s.flag)} ${esc(s.remark)} <span class="muted">· ${esc(PROTOCOLS[s.protocol]?.label || s.protocol)}</span></span>
            </label>
            <span class="chain-move">
              <button type="button" class="icon-btn tiny subtle" data-action="chain-move-up" aria-label="Move hop up">${icon("chevronUp", 15)}</button>
              <button type="button" class="icon-btn tiny subtle" data-action="chain-move-down" aria-label="Move hop down">${icon("chevronDown", 15)}</button>
            </span>
          </div>`;
        }).join("")}</div>`
      : `<p class="field-hint">No other servers are available to chain. Add another config first.</p>`}
  </div>`;
}

export function refreshChainUI(list) {
  if (!list) return;
  let order = 1;
  qsa(".chain-item", list).forEach((item) => {
    const box = qs('input[type="checkbox"]', item);
    const badge = qs("[data-chain-order]", item);
    item.classList.toggle("is-checked", Boolean(box?.checked));
    if (badge) badge.textContent = box?.checked ? String(order++) : "";
  });
  const count = qs("#chain-count");
  if (count) count.textContent = `${qsa('input[type="checkbox"]:checked', list).length} hops`;
}

function chainDraftFromList(list) {
  if (!list) return "";
  return qsa(".chain-item", list)
    .filter((item) => qs('input[type="checkbox"]', item)?.checked)
    .map((item) => item.dataset.chainId)
    .join(", ");
}

export function renderServerForm(draft, { editingId = "", groupId = "local", isNew = false } = {}) {
  return `<form class="sheet-form" id="server-form" data-form="server" data-id="${esc(editingId)}" data-group="${esc(groupId)}" novalidate>
    ${renderServerFormBody(draft, { isNew })}
    <div class="sheet-actions">
      <button type="button" class="btn btn-secondary" data-action="close-sheet">Cancel</button>
      <button type="submit" class="btn btn-primary btn-grow">${isNew ? "Add configuration" : "Save Changes"}</button>
    </div>
  </form>`;
}

export function openManualSheet(tab = "form") {
  ensureStateShape();
  if (!runtime.sheetState.manualDraft) runtime.sheetState.manualDraft = createEmptyServer("vless");
  runtime.sheetState.manualTab = tab;
  const draft = runtime.sheetState.manualDraft;
  const tabs = `<div class="sheet-tabs" role="tablist">
    <button type="button" class="sheet-tab ${tab === "form" ? "is-active" : ""}" data-action="manual-tab" data-tab="form" role="tab" aria-selected="${tab === "form"}">${icon("sliders", 15)} Form</button>
    <button type="button" class="sheet-tab ${tab === "raw" ? "is-active" : ""}" data-action="manual-tab" data-tab="raw" role="tab" aria-selected="${tab === "raw"}">${icon("terminal", 15)} Raw JSON / URI</button>
  </div>`;
  let body;
  if (tab === "raw") {
    const value = runtime.sheetState.manualRaw || "";
    body = `${tabs}
      <div class="sheet-form">
        <p class="field-hint">Paste a share link (vless://, vmess://, trojan://, ss://, hy2://, wireguard://, ssh://, socks://, http://, pingtunnel://, dnstt://, masterdns://, chain://) or a v2ray JSON config. Multiple lines are imported together.</p>
        ${rawEditorHtml({ value, placeholder: "vless://uuid@example.com:443?type=tcp&security=reality#Tokyo" })}
        <div class="sheet-actions">
          <button type="button" class="btn btn-secondary" data-action="close-sheet">Cancel</button>
          <button type="button" class="btn btn-primary btn-grow" data-action="raw-save-new">${icon("plus", 16)} Add config</button>
        </div>
      </div>`;
  } else {
    body = `${tabs}${renderServerForm(draft, { isNew: true, groupId: "local" })}`;
  }
  openSheet({ title: "Add manual config", subtitle: "Build a config with the form or paste a raw link / JSON.", body, className: "sheet-tall" });
  requestAnimationFrame(() => wireRawEditorIfAny());
}

export function handleServerProtocolChange(select) {
  const form = select.closest("form");
  if (!form) return;
  const newProtocol = select.value;
  const chainIds = chainDraftFromList(qs("#chain-list", form));
  const fd = new FormData(form);
  const draft = { ...createEmptyServer(newProtocol), protocol: newProtocol };
  for (const [k, v] of fd.entries()) {
    if (k === "chainIds" || k === "protocol") continue;
    draft[k] = typeof v === "string" ? v : v;
  }
  draft.protocol = newProtocol;
  if (chainIds) draft.chainIds = chainIds;
  if (!form.dataset.id) runtime.sheetState.manualDraft = draft;
  updateSheet({
    body: renderServerForm(draft, {
      editingId: form.dataset.id || "",
      groupId: form.dataset.group || "local",
      isNew: !form.dataset.id,
    }),
  });
  return draft;
}

function serverDraftFromForm(form) {
  const protocol = qs('[name="protocol"]', form)?.value || "vless";
  const base = createEmptyServer(protocol);
  const fd = new FormData(form);
  const draft = { ...base };
  for (const [k, v] of fd.entries()) {
    if (k === "chainIds") continue;
    draft[k] = typeof v === "string" ? v : v;
  }
  draft.protocol = protocol;
  draft.port = Number(draft.port) || base.port;
  if (protocol === "chain") {
    draft.chainIds = fd.getAll("chainIds").join(", ");
  } else {
    delete draft.chainIds;
  }
  const flag = qs('[name="flag"]', form)?.value;
  draft.flag = flag || guessFlag(draft.remark || "");
  const prev = form.dataset.id ? serverById(form.dataset.id) : null;
  draft.ping = prev ? prev.ping : null;
  draft.pingAt = prev ? prev.pingAt : undefined;
  draft.createdAt = prev ? prev.createdAt : Date.now();
  delete draft.id;
  delete draft.groupId;
  delete draft.selected;
  return draft;
}

export function captureServerDraft(form) {
  return serverDraftFromForm(form);
}

export function submitServerForm(form) {
  const editingId = form.dataset.id || "";
  const editing = editingId ? serverById(editingId) : null;
  const prevDraft = !editingId ? runtime.sheetState.manualDraft : null;
  const draft = serverDraftFromForm(form);
  if (prevDraft?.id) draft.id = prevDraft.id;
  if (!String(draft.remark || "").trim()) {
    showToast("Remarks cannot be empty", { type: "error" });
    return;
  }
  let normalized;
  try {
    normalized = normalizeServer(draft, editing ? { groupId: editing.groupId } : { groupId: form.dataset.group || "local" });
  } catch (err) {
    showToast(String(err.message || "Configuration is invalid or misconfigured"), { type: "error" });
    return;
  }
  const saved = addOrUpdateServer(normalized, {
    editingId: editingId || null,
    groupId: form.dataset.group || "local",
    announce: editing ? "Configuration saved." : "Imported successfully",
    keepPing: editing || null,
  });
  if (!saved) return;
  runtime.sheetState.manualDraft = null;
  closeSheet();
  if (editing && editing.selected && runtime.connected) {
    showToast("Reloading VPN config...", { type: "info", iconName: "refresh" });
  }
  render();
}

export function openEditServer(serverId) {
  const server = serverById(serverId);
  if (!server) return;
  const group = groupById(server.groupId);
  if (group?.locked) {
    showToast("This subscription is locked and cannot be modified.", { type: "error" });
    return;
  }
  openSheet({
    title: "Edit configuration",
    subtitle: `${server.flag} ${server.remark}`,
    body: renderServerForm(server, { editingId: server.id, groupId: server.groupId, isNew: false }),
    className: "sheet-tall",
  });
}

/* ------------------------------- raw editor -------------------------------- */

export function rawEditorHtml({ value = "", placeholder = "" } = {}) {
  return `<div class="raw-editor-wrap">
    <div class="raw-status-row">
      <span id="raw-validity" class="validity-chip ${value.trim() ? "" : "is-neutral"}">${value.trim() ? "" : "PASTE OR TYPE A CONFIG"}</span>
      <span class="field-hint inline" id="raw-kind">URI or v2ray JSON</span>
    </div>
    <textarea id="raw-editor" class="input textarea mono raw-textarea" data-raw-editor rows="11" spellcheck="false" autocomplete="off" autocapitalize="off" placeholder="${esc(placeholder)}">${esc(value)}</textarea>
    <p class="field-hint raw-error" id="raw-error"></p>
    <div class="btn-row">
      <button type="button" class="btn btn-soft btn-small" data-action="raw-paste">${icon("clipboard", 15)} PASTE</button>
      <button type="button" class="btn btn-secondary btn-small" data-action="raw-validate">${icon("check", 15)} Validate</button>
    </div>
  </div>`;
}

export function wireRawEditorIfAny() {
  const ta = qs("#raw-editor");
  if (ta && !ta.dataset.wired) {
    ta.dataset.wired = "1";
    ta.addEventListener("input", () => updateRawEditorUI());
    updateRawEditorUI();
  }
}

export function updateRawEditorUI() {
  const ta = qs("#raw-editor");
  if (!ta) return null;
  const chip = qs("#raw-validity");
  const errEl = qs("#raw-error");
  const kindEl = qs("#raw-kind");
  const value = ta.value;
  const result = validateRawInput(value);
  if (chip) {
    if (!value.trim()) {
      chip.className = "validity-chip is-neutral";
      chip.textContent = "PASTE OR TYPE A CONFIG";
    } else if (result.valid) {
      chip.className = "validity-chip is-valid";
      chip.textContent = "✓ VALID";
    } else {
      chip.className = "validity-chip is-invalid";
      chip.textContent = "☓ INVALID";
    }
  }
  if (kindEl) {
    const trimmed = value.trim();
    if (!trimmed) kindEl.textContent = "URI or v2ray JSON";
    else if (trimmed.startsWith("{") || trimmed.startsWith("[")) kindEl.textContent = `v2ray JSON · ${result.valid ? `${result.servers.length} config${result.servers.length === 1 ? "" : "s"}` : "invalid"}`;
    else if (result.valid) kindEl.textContent = `${result.servers[0] ? PROTOCOLS[result.servers[0].protocol]?.label || result.servers[0].protocol : "URI"} link · valid`;
    else kindEl.textContent = "Share link · invalid";
  }
  if (errEl) {
    errEl.textContent = !value.trim() ? "" : result.valid ? `${result.servers.length} configuration${result.servers.length === 1 ? "" : "s"} detected` : result.error || "Configuration is invalid or misconfigured";
    errEl.classList.toggle("is-error", Boolean(value.trim()) && !result.valid);
  }
  return result;
}

export function openRawConfigSheet(serverId) {
  const server = serverById(serverId);
  if (!server) return;
  const group = groupById(server.groupId);
  if (group?.locked) {
    showToast("This subscription is locked and cannot be modified.", { type: "error" });
    return;
  }
  runtime.sheetState.rawEditId = serverId;
  const value = JSON.stringify(serverToJsonObject(server), null, 2);
  const body = `<div class="sheet-form">
    <p class="field-hint">Edit the raw v2ray JSON configuration. Validity is checked live as you type.</p>
    ${rawEditorHtml({ value, placeholder: "{ }" })}
    <div class="sheet-actions">
      <button type="button" class="btn btn-secondary" data-action="close-sheet">Cancel</button>
      <button type="button" class="btn btn-primary btn-grow" data-action="raw-save-edit">${icon("check", 16)} Save Changes</button>
    </div>
  </div>`;
  openSheet({ title: "Custom JSON Config", subtitle: `${server.flag} ${server.remark}`, body, className: "sheet-tall" });
  requestAnimationFrame(() => wireRawEditorIfAny());
}

export function saveRawNew() {
  const ta = qs("#raw-editor");
  if (!ta) return;
  const result = validateRawInput(ta.value);
  if (!result.valid) {
    if (!ta.value.trim()) showToast("Clipboard is empty!", { type: "error" });
    else showToast(result.kind === "json" ? "Wrong v2ray json!" : "Wrong v2ray uri!", { type: "error" });
    return;
  }
  const added = addImportedServers(result.servers, { groupId: "local", announce: false });
  runtime.sheetState.manualRaw = "";
  runtime.sheetState.manualDraft = null;
  closeSheet();
  showToast(added.length === 1 ? "Imported successfully" : "Configs Imported.", { type: "success" });
  render();
}

export function saveRawEdit() {
  const serverId = runtime.sheetState.rawEditId;
  const ta = qs("#raw-editor");
  const existing = serverId ? serverById(serverId) : null;
  if (!ta || !existing) return;
  const value = ta.value.trim();
  if (!value) {
    showToast("Wrong v2ray json!", { type: "error" });
    return;
  }
  let parsed;
  try {
    const servers = parseImportedText(value);
    if (!servers.length) throw new Error("Wrong v2ray json!");
    parsed = servers[0];
  } catch (err) {
    showToast("Wrong v2ray json!", { type: "error" });
    return;
  }
  if (!String(parsed.remark || "").trim()) {
    showToast("Remarks cannot be empty", { type: "error" });
    return;
  }
  try {
    parsed = normalizeServer(parsed, { groupId: existing.groupId });
  } catch (err) {
    showToast(String(err.message || "Configuration is invalid or misconfigured"), { type: "error" });
    return;
  }
  const draft = {
    ...parsed,
    ping: existing.ping,
    pingAt: existing.pingAt,
    createdAt: existing.createdAt,
    selected: existing.selected,
    groupId: existing.groupId,
  };
  delete draft.id;
  const saved = addOrUpdateServer(draft, { editingId: serverId, announce: "Configuration saved." });
  if (!saved) return;
  closeSheet();
  if (existing.selected && runtime.connected) {
    showToast("Reloading VPN config...", { type: "info", iconName: "refresh" });
  }
  render();
}

/* ------------------------------ detail sheets ------------------------------ */

function detailRow(label, value, mono = false) {
  return `<div class="detail-row"><span class="detail-key">${esc(label)}</span><span class="detail-val ${mono ? "mono" : ""}">${esc(value)}</span></div>`;
}

function detailFields(server) {
  const rows = [];
  const labels = {
    uuid: "UUID", flow: "Flow", alterId: "Alter ID", method: "Method", password: "Password", obfs: "Obfuscation",
    obfsPassword: "Obfs Password", portHopping: "Port Hopping", portHoppingInterval: "Port Hopping Interval",
    privateKey: "WARP Private Key", peerPublicKey: "Peer Public Key", presharedKey: "Preshared Key",
    localAddress: "Local Address", mtu: "MTU", reserved: "Reserved", username: "Username", key: "Key",
    udpGatewayPort: "UDP Gateway Port", mode: "Mode", domain: "Domain", publicKey: "Public Key",
    encryptionKey: "Encryption Key", resolvers: "Resolvers", clientKey: "Client Key", config: "Config (JSON or TOML)",
    network: "Network", security: "Security", sni: "SNI", host: "Host", path: "Path", alpn: "ALPN",
    fingerprint: "Fingerprint", headerType: "Header Type", serviceName: "gRPC Service Name", xhttpMode: "XHTTP Mode",
    fakeSni: "Fake SNI", connectIp: "Connect IP", chainIds: "Server chain",
  };
  const secretKeys = new Set(["password", "obfsPassword", "privateKey", "presharedKey", "encryptionKey", "clientKey", "key"]);
  for (const [key, label] of Object.entries(labels)) {
    let value = server[key];
    if (value === undefined || value === null || value === "") continue;
    if (key === "chainIds") {
      value = String(value).split(",").map((id) => serverById(id.trim())?.remark || id.trim()).filter(Boolean).join(" → ");
    }
    if (secretKeys.has(key)) value = maskValue(value);
    if (key === "mode" && server.protocol !== "pingtunnel") continue;
    rows.push(detailRow(label, String(value), ["uuid", "privateKey", "peerPublicKey", "presharedKey", "publicKey", "encryptionKey", "key", "connectIp", "domain", "path", "sni", "host"].includes(key)));
  }
  return rows.length ? rows.join("") : `<p class="field-hint">No additional parameters.</p>`;
}

export function openServerDetail(serverId) {
  const server = serverById(serverId);
  if (!server) return;
  const group = groupById(server.groupId);
  const locked = Boolean(group?.locked);
  const pinging = Boolean(runtime.pinging[server.id]);
  const quickAction = (action, iconName, label, extra = "") => `<button type="button" class="detail-action ${extra}" data-action="${action}" data-id="${esc(server.id)}">${icon(iconName, 17)}<span>${esc(label)}</span></button>`;
  const body = `
    <div class="detail-hero">
      <span class="detail-flag">${esc(server.flag || "🌐")}</span>
      <div class="detail-hero-copy">
        <h2>${esc(server.remark)}</h2>
        <div class="detail-hero-meta">${protocolChip(server.protocol, PROTOCOLS[server.protocol]?.label)} <span class="mono">${esc(server.address)}:${esc(server.port)}</span></div>
        <div class="detail-hero-badges">
          ${server.selected ? `<span class="chip chip-good">${icon("check", 11)} Active</span>` : `<span class="chip chip-type">Available</span>`}
          <button type="button" class="ping-btn tone-${pingTone(server.ping)}" data-action="ping-server" data-id="${esc(server.id)}">${pingBadge(server, { pinging, compact: true })}</button>
          <span class="chip chip-type">${esc(group?.name || "Custom configs")}</span>
        </div>
      </div>
    </div>
    ${locked ? infoNote("This subscription is locked and cannot be modified.", "lock", "warn") : ""}
    <div class="detail-actions-grid">
      ${server.selected ? quickAction("noop", "check", "Selected", "is-current") : quickAction("server-select", "power", "Use Server")}
      ${quickAction("ping-server", pinging ? "spinner" : "activity", pinging ? "Pinging…" : "Ping")}
      ${locked ? "" : quickAction("qr-server", "qr", "QR Code")}
      ${locked ? "" : quickAction("share-server", "share", "Share")}
      ${locked ? "" : quickAction("lock-share", "lock", "Lock & Share")}
      ${locked ? "" : quickAction("server-edit", "pencil", "Edit")}
      ${quickAction("copy-uri", "link", "Copy Uri")}
      ${quickAction("copy-json", "copy", "Copy JSON")}
      ${locked ? "" : quickAction("server-raw", "terminal", "Raw JSON")}
    </div>

    <section class="detail-section">
      <h3 class="form-section-title">${icon("server", 15)} Protocol Settings</h3>
      <div class="detail-table">
        ${detailRow("Protocol", PROTOCOLS[server.protocol]?.label || server.protocol)}
        ${detailFields(server)}
      </div>
    </section>

    <section class="detail-section">
      <h3 class="form-section-title">${icon("shield", 15)} SNI Spoofing (Experimental)</h3>
      <div class="detail-table">
        ${detailRow("Fake SNI", server.fakeSni || "Not set", true)}
        ${detailRow("Connect IP", server.connectIp || "Not set", true)}
      </div>
      <p class="field-hint">Both fields are required; spoofing is skipped if either is empty.</p>
    </section>

    ${(server.protocol === "ssh" || server.security === "tls" || server.security === "reality")
      ? `<section class="detail-section">
          <h3 class="form-section-title">${icon("lock", 15)} Certificate</h3>
          <div class="detail-table">${detailRow("Certificate Fingerprint (SHA-256)", server.certFingerprint || "Not fetched", true)}</div>
          <div class="btn-row"><button type="button" class="btn btn-secondary btn-small" data-action="server-fetch-cert" data-id="${esc(server.id)}">${icon("refresh", 15)} Fetch Certificate Fingerprint</button></div>
        </section>`
      : ""}

    ${locked ? "" : `<div class="sheet-actions in-body">
      <button type="button" class="btn btn-danger-soft" data-action="server-delete" data-id="${esc(server.id)}">${icon("trash", 16)} Delete</button>
      <button type="button" class="btn btn-primary btn-grow" data-action="server-edit" data-id="${esc(server.id)}">${icon("pencil", 16)} Edit configuration</button>
    </div>`}
  `;
  openSheet({ title: "Config Details", subtitle: locked ? "Locked subscription" : "Tap to ping, share, or edit this configuration.", body, className: "sheet-tall" });
}

const COPY_TOAST = { copied: "Copied!", uri: "Copied!", json: "V2ray json copied to clipboard", url: "Copied!", qr: "QR code copied to clipboard", share: "All Configs copied to clipboard" };

export function openShareSheet(serverId) {
  const server = serverById(serverId);
  if (!server) return;
  const group = groupById(server.groupId);
  if (group?.locked) {
    showToast("This subscription is locked and cannot be modified.", { type: "error" });
    return;
  }
  const uri = buildUri(server);
  const json = JSON.stringify(serverToJsonObject(server), null, 2);
  const row = (action, iconName, title, subtitle, extra = "") => `<button type="button" class="action-row ${extra}" data-action="${action}" data-id="${esc(server.id)}">
    <span class="tile tile-cyan">${icon(iconName, 17)}</span>
    <span class="action-row-copy"><span class="action-row-title">${esc(title)}</span>${subtitle ? `<span class="action-row-sub">${esc(subtitle)}</span>` : ""}</span>
    <span class="row-chevron">${icon("chevronRight", 16)}</span>
  </button>`;
  const body = `
    <div class="share-hero">
      <span class="detail-flag small">${esc(server.flag)}</span>
      <div><strong>${esc(server.remark)}</strong><span class="mono">${esc(server.address)}:${esc(server.port)}</span></div>
    </div>
    <div class="action-list">
      ${row("qr-server", "qr", "Show QR code", "Display a scannable QR code")}
      ${row("copy-qr", "link", "Copy QR Link", "Copy the share link embedded in the QR code", `data-value="${esc(uri)}" data-toast="${esc(COPY_TOAST.qr)}"`)}
      ${row("copy-uri", "copy", "Copy Uri Code", uri)}
      ${row("copy-json", "copy", "Copy v2ray json", "Full JSON configuration")}
      ${row("copy-url", "link", "Copy URL", "Copy the server address and port")}
      ${row("share-raw", "share", "Share", "Share the URI with another app")}
      ${row("lock-share", "lock", "Lock and Share", "Password, expiry and device lock options")}
    </div>
  `;
  openSheet({ title: "Share Configuration", subtitle: server.remark, body });
}

export function openServerMenu(serverId) {
  const server = serverById(serverId);
  if (!server) return;
  const group = groupById(server.groupId);
  if (group?.locked) {
    openSheet({
      title: server.remark,
      subtitle: "Locked subscription",
      body: `${infoNote("This subscription is locked and cannot be modified.", "lock", "warn")}
        <div class="action-list">
          <button type="button" class="action-row" data-action="server-select" data-id="${esc(server.id)}"><span class="tile tile-green">${icon("power", 17)}</span><span class="action-row-copy"><span class="action-row-title">Select server</span><span class="action-row-sub">Switch the active configuration</span></span></button>
          <button type="button" class="action-row" data-action="ping-server" data-id="${esc(server.id)}"><span class="tile tile-cyan">${icon("activity", 17)}</span><span class="action-row-copy"><span class="action-row-title">Ping</span><span class="action-row-sub">Measure latency</span></span></button>
          <button type="button" class="action-row" data-action="server-detail" data-id="${esc(server.id)}"><span class="tile tile-indigo">${icon("info", 17)}</span><span class="action-row-copy"><span class="action-row-title">View details</span><span class="action-row-sub">Read-only protocol settings</span></span></button>
        </div>`,
    });
    return;
  }
  const uri = buildUri(server);
  const json = JSON.stringify(serverToJsonObject(server), null, 2);
  const row = (action, iconName, tone, title, subtitle = "", extra = "") => `<button type="button" class="action-row ${action === "server-delete" ? "is-danger" : ""}" data-action="${action}" data-id="${esc(server.id)}" ${extra}>
    <span class="tile tile-${tone}">${icon(iconName, 17)}</span>
    <span class="action-row-copy"><span class="action-row-title">${esc(title)}</span>${subtitle ? `<span class="action-row-sub">${esc(subtitle)}</span>` : ""}</span>
    <span class="row-chevron">${icon("chevronRight", 16)}</span>
  </button>`;
  const body = `<div class="share-hero">
      <span class="detail-flag small">${esc(server.flag)}</span>
      <div><strong>${esc(server.remark)}</strong><span class="mono">${esc(PROTOCOLS[server.protocol]?.label || server.protocol)} · ${esc(server.address)}:${esc(server.port)}</span></div>
      ${pingBadge(server, { pinging: Boolean(runtime.pinging[server.id]), compact: true })}
    </div>
    <div class="action-list">
      ${row("server-detail", "info", "indigo", "View details", "Protocol settings and actions")}
      ${row("server-select", "power", "green", server.selected ? "Selected server" : "Select server", "Use this configuration")}
      ${row("server-edit", "pencil", "cyan", "Edit", "Modify settings or raw JSON")}
      ${row("qr-server", "qr", "purple", "Show QR code", "Scan from another device")}
      ${row("copy-qr", "link", "cyan", "Copy QR Link", "", `data-value="${esc(uri)}" data-toast="${esc(COPY_TOAST.qr)}"`)}
      ${row("copy-uri", "copy", "cyan", "Copy Uri Code", "", `data-value="${esc(uri)}" data-toast="Copied!"`)}
      ${row("copy-json", "copy", "cyan", "Copy v2ray json", "", `data-value="${esc(json)}" data-toast="V2ray json copied to clipboard"`)}
      ${row("copy-url", "link", "cyan", "Copy URL", "", `data-value="${esc(`${server.address}:${server.port}`)}" data-toast="Copied!"`)}
      ${row("share-server", "share", "green", "Share", "All sharing options")}
      ${row("lock-share", "lock", "amber", "Lock and Share", "Lock & Copy or export .v2box")}
      ${row("server-copy-configs", "copy", "indigo", "Copy Configs", "Copy every config in this group", `data-group="${esc(server.groupId)}"`)}
      ${row("server-delete", "trash", "red", "Delete", "Remove this configuration")}
    </div>`;
  openSheet({ title: server.remark, subtitle: "Server actions", body });
}

export { COPY_TOAST };
