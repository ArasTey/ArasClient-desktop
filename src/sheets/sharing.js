import { esc, uid, sanitizeFilename, qs, qsa } from "../lib/dom.js";
import { icon } from "../lib/icons.js";
import { infoNote } from "../lib/components.js";
import { state, serverById, groupById, serversInGroup, saveState, orderedGroups } from "../store.js";
import { PROTOCOLS, pingTone } from "../data.js";
import { runtime, render } from "../runtime.js";
import { openSheet, updateSheet, closeSheet, showToast, qrSvg, openConfirm } from "../ui.js";
import { buildUri } from "../lib/uri.js";
import {
  hwid,
  createSubscription,
  updateSubscription,
  uniqueGroupName,
  buildUriSafe,
} from "../ops.js";
import { pingBadge } from "../lib/components.js";

function actionRow({ action, iconName, tone = "cyan", title, subtitle = "", extra = "", danger = false }) {
  return `<button type="button" class="action-row ${danger ? "is-danger" : ""}" data-action="${esc(action)}" ${extra}>
    <span class="tile tile-${esc(tone)}">${icon(iconName, 17)}</span>
    <span class="action-row-copy"><span class="action-row-title">${esc(title)}</span>${subtitle ? `<span class="action-row-sub">${esc(subtitle)}</span>` : ""}</span>
    <span class="row-chevron">${icon("chevronRight", 16)}</span>
  </button>`;
}

/* ------------------------------- group menu -------------------------------- */

export function openGroupMenu(groupId) {
  const group = groupById(groupId);
  if (!group) return;
  const servers = serversInGroup(groupId);
  const locked = Boolean(group.locked);
  const rows = [];
  if (group.type === "subscription") {
    rows.push(actionRow({ action: "open-sub-edit", iconName: "pencil", tone: "cyan", title: "Edit Sub", subtitle: locked ? "View locked subscription" : "Name, URL, auto update, lock", extra: `data-id="${esc(group.id)}"` }));
    if (!locked) {
      rows.push(actionRow({ action: "update-sub", iconName: "refresh", tone: "green", title: "Update", subtitle: `Auto update ${group.autoUpdate ? `every ${group.updateHours || 12}h` : "off"}` , extra: `data-id="${esc(group.id)}"` }));
    }
    rows.push(actionRow({ action: "ping-group", iconName: "activity", tone: "purple", title: "Ping", subtitle: `${servers.length} configs in this group`, extra: `data-id="${esc(group.id)}"` }));
    rows.push(actionRow({ action: "toggle-pin-group", iconName: "pin", tone: "amber", title: group.pinned ? "Unpin" : "Pin", subtitle: group.pinned ? "Move out of pinned section" : "Keep this group at the top", extra: `data-id="${esc(group.id)}"` }));
    if (!locked) {
      rows.push(actionRow({ action: "qr-group", iconName: "qr", tone: "indigo", title: "Show QR code", subtitle: "Share the subscription link as QR", extra: `data-id="${esc(group.id)}"` }));
      rows.push(actionRow({ action: "copy-text", iconName: "link", tone: "cyan", title: "Copy URL", subtitle: group.url || "No subscription URL", extra: `data-value="${esc(group.url || "")}" data-toast="Copied!"` }));
      rows.push(actionRow({ action: "lock-share", iconName: "lock", tone: "amber", title: "Lock and Share", subtitle: "Export the whole group as a .v2box bundle", extra: `data-type="subscription" data-id="${esc(group.id)}"` }));
      rows.push(actionRow({ action: "copy-group-configs", iconName: "copy", tone: "cyan", title: "Copy Configs", subtitle: "All share links in this group", extra: `data-id="${esc(group.id)}"` }));
      if (group.supportUrl) rows.push(actionRow({ action: "open-doc", iconName: "external", tone: "indigo", title: "Support", subtitle: group.supportUrl, extra: `data-target="external" data-url="${esc(group.supportUrl)}" data-title="Support"` }));
      if (group.websiteUrl) rows.push(actionRow({ action: "open-doc", iconName: "globe", tone: "indigo", title: "Website", subtitle: group.websiteUrl, extra: `data-target="external" data-url="${esc(group.websiteUrl)}" data-title="Website"` }));
    }
    if (!locked) {
      rows.push(actionRow({ action: "remove-group", iconName: "trash", tone: "red", title: "Remove", subtitle: "Remove this group and all of its configurations", extra: `data-id="${esc(group.id)}"`, danger: true }));
    }
  } else {
    rows.push(actionRow({ action: "open-manual", iconName: "filePlus", tone: "cyan", title: "Add manual config", subtitle: "Build a config with the form or raw JSON" }));
    rows.push(actionRow({ action: "import-clipboard", iconName: "clipboard", tone: "indigo", title: "Import from clipboard", subtitle: "Share link or subscription text" }));
    rows.push(actionRow({ action: "ping-group", iconName: "activity", tone: "purple", title: "Ping", subtitle: `${servers.length} configs in this group`, extra: `data-id="${esc(group.id)}"` }));
    rows.push(actionRow({ action: "toggle-pin-group", iconName: "pin", tone: "amber", title: group.pinned ? "Unpin" : "Pin", subtitle: group.pinned ? "Move out of pinned section" : "Keep this group at the top", extra: `data-id="${esc(group.id)}"` }));
    if (!locked) {
      rows.push(actionRow({ action: "lock-share", iconName: "lock", tone: "amber", title: "Lock and Share", subtitle: "Export local configs as a .v2box bundle", extra: `data-type="group" data-id="${esc(group.id)}"` }));
      rows.push(actionRow({ action: "remove-local", iconName: "trash", tone: "red", title: "Remove Configs", subtitle: "Remove all local configurations", danger: true }));
    }
  }
  openSheet({
    title: group.name,
    subtitle: group.type === "subscription" ? "Subscription actions" : "Local group actions",
    body: `${locked ? infoNote("This subscription is locked and cannot be modified.", "lock", "warn") : ""}<div class="action-list">${rows.join("")}</div>`,
  });
}

/* --------------------------------- QR sheet -------------------------------- */

export function openQrSheet({ kind = "server", id = "", uri = "", title = "" } = {}) {
  let payload = String(uri || "");
  let label = title || "QR code";
  let sub = "Scan with V2Box or a compatible client";
  let lockType = "";
  let lockId = "";
  let locked = false;
  let metaChips = "";
  if (kind === "server") {
    const server = serverById(id);
    if (!server) return;
    payload = payload || buildUri(server);
    label = server.remark;
    lockType = "server";
    lockId = server.id;
    locked = Boolean(groupById(server.groupId)?.locked);
    metaChips = `<span class="chip chip-type">${esc(PROTOCOLS[server.protocol]?.label || server.protocol)}</span><span class="chip chip-type">${esc(server.flag)} ${esc(server.address)}:${esc(server.port)}</span>`;
  } else if (kind === "subscription" || kind === "group") {
    const group = groupById(id);
    if (!group) return;
    const servers = serversInGroup(id);
    payload = payload || (group.type === "subscription" && group.url ? group.url : servers.map((s) => buildUriSafe(s)).filter(Boolean).join("\n"));
    label = group.name;
    lockType = group.type === "subscription" ? "subscription" : "group";
    lockId = group.id;
    locked = Boolean(group.locked);
    sub = group.type === "subscription" ? "Subscription link QR code" : `${servers.length} share links encoded in one QR code`;
    metaChips = `<span class="chip chip-type">${icon("cloud", 11)} ${group.type === "subscription" ? "Subscription" : "Group"}</span><span class="chip chip-type">${servers.length} configs</span>`;
  }
  const display = payload.length > 180 ? `${payload.slice(0, 180)}…` : payload;
  const body = `<div class="qr-sheet">
    <div class="qr-card">${qrSvg(payload, label)}</div>
    <div class="qr-title">${esc(label)}</div>
    <p class="qr-sub">${esc(sub)}</p>
    <div class="chip-row center">${metaChips}</div>
    <div class="mono-box small mono-break">${esc(display)}</div>
    ${locked ? infoNote("This subscription is locked and cannot be modified.", "lock", "warn") : ""}
  </div>`;
  const footer = `<div class="sheet-foot-row">
    <button type="button" class="btn btn-secondary" data-action="copy-text" data-value="${esc(payload)}" data-toast="QR code copied to clipboard">${icon("copy", 16)} Copy QR Link</button>
    ${lockType && !locked ? `<button type="button" class="btn btn-primary" data-action="lock-share" data-type="${esc(lockType)}" data-id="${esc(lockId)}">${icon("lock", 16)} Lock and Share</button>` : ""}
  </div>`;
  openSheet({ title: "Show QR code", subtitle: label, body, footer, className: "sheet-center" });
}

/* ------------------------------ Lock & Share ------------------------------- */

export function openLockShareSheet({ type = "server", id = "" } = {}) {
  let name = "v2box";
  let itemCount = 1;
  if (type === "server") {
    const server = serverById(id);
    if (!server) return;
    const group = groupById(server.groupId);
    if (group?.locked) {
      showToast("This subscription is locked and cannot be modified.", { type: "error" });
      return;
    }
    name = server.remark;
    itemCount = 1;
  } else {
    const group = groupById(id);
    if (!group) return;
    if (group.locked) {
      showToast("This subscription is locked and cannot be modified.", { type: "error" });
      return;
    }
    name = group.name;
    itemCount = serversInGroup(id).length;
  }
  const baseName = sanitizeFilename(`${name.toLowerCase().replace(/\s+/g, "-")}-v2box`);
  const today = new Date();
  const minDate = `${today.getFullYear()}-${String(today.getMonth() + 1).padStart(2, "0")}-${String(today.getDate()).padStart(2, "0")}`;
  const body = `<form class="sheet-form" id="lock-share-form" data-form="lock-share" data-type="${esc(type)}" data-id="${esc(id)}" data-mode="file" novalidate>
    <div class="segmented" role="radiogroup" aria-label="Share mode">
      <label class="segmented-opt"><input type="radio" name="shareMode" value="copy"><span>${icon("copy", 14)} Lock &amp; Copy</span></label>
      <label class="segmented-opt"><input type="radio" name="shareMode" value="file" checked><span>${icon("fileExport", 14)} Export File (.v2box)</span></label>
    </div>
    <p class="field-hint">${type === "server" ? "Lock this configuration before sharing it." : `Export ${itemCount} configuration${itemCount === 1 ? "" : "s"} in a single .v2box file.`}</p>

    <div class="field">
      <label class="field-label" for="ls-filename">Export File Name</label>
      <div class="input-with-suffix">
        <input id="ls-filename" class="input mono" type="text" name="filename" value="${esc(baseName)}" autocomplete="off" spellcheck="false">
        <span class="input-suffix">.v2box</span>
      </div>
    </div>

    <div class="lock-toggle-row">
      <div class="setting-copy">
        <div class="setting-title">Lock configuration</div>
        <p class="setting-desc">Protect with password, expiry, allowed devices, and a note.</p>
      </div>
      <label class="switch"><input class="switch-input" type="checkbox" id="lock-config-toggle" name="lock" checked><span class="switch-track"><span class="switch-thumb"></span></span></label>
    </div>

    <div id="lock-fields" class="form-section compact">
      <div class="field">
        <label class="field-label" for="ls-password">Password Protection (Optional)</label>
        <input id="ls-password" class="input" type="password" name="password" placeholder="Leave blank for no password" autocomplete="new-password">
        <p class="field-hint">Leave blank for no password.</p>
      </div>
      <div class="field">
        <label class="field-label" for="ls-expiry">Set Expiration Date</label>
        <input id="ls-expiry" class="input" type="date" name="expiresAt" min="${minDate}">
        <p class="field-hint">The file cannot be imported after this date.</p>
      </div>
      <div class="field">
        <label class="field-label" for="ls-devices">Allowed Device IDs (Comma-separated, optional)</label>
        <input id="ls-devices" class="input mono" type="text" name="allowedDevices" placeholder="V2B-XXXX-XXXX-XXXX-XXXX" autocomplete="off" spellcheck="false">
        <p class="field-hint">Only these Device IDs can open the file.</p>
      </div>
      <div class="field">
        <label class="field-label" for="ls-note">Optional Note/Message for Users</label>
        <textarea id="ls-note" class="input textarea" name="note" rows="2" placeholder="Leave blank for no note"></textarea>
      </div>
    </div>

    <div class="form-section compact">
      <div class="field">
        <label class="field-label" for="ls-recipients">Recipient public keys (Optional)</label>
        <textarea id="ls-recipients" class="input textarea mono" name="recipientKeys" rows="3" placeholder="One key per line. Only these phones can open the file." spellcheck="false"></textarea>
        <p class="field-hint">One key per line. Only these phones can open the file. Requires the new file format.</p>
      </div>
      <div class="lock-toggle-row">
        <div class="setting-copy">
          <div class="setting-title">Compatible with older apps</div>
          <p class="setting-desc">Old file format, so older app versions can open it. Its expiry and device limits are easier to remove, and recipient keys can't be used.</p>
        </div>
        <label class="switch"><input class="switch-input" type="checkbox" id="legacy-format-toggle" name="legacyFormat"><span class="switch-track"><span class="switch-thumb"></span></span></label>
      </div>
    </div>

    <div class="target-device-box">
      <div class="field-head-row"><span class="field-label">Target Device ID</span><span class="chip chip-type">${itemCount} config${itemCount === 1 ? "" : "s"}</span></div>
      <div class="mono-box small mono-break">${esc(hwid())}</div>
      <div class="btn-row"><button type="button" class="btn btn-soft btn-small" data-action="copy-text" data-value="${esc(hwid())}" data-toast="Copied!">${icon("copy", 14)} Copy Device ID</button></div>
      <p class="field-hint">Share this Device ID with the sender so they can allow your device, or find it under Settings → Device.</p>
    </div>
  </form>`;
  const footer = `<div class="sheet-foot-row">
    <button type="button" class="btn btn-secondary" data-action="close-sheet">Cancel</button>
    <button type="submit" form="lock-share-form" id="lock-submit" class="btn btn-primary btn-grow">${icon("fileExport", 16)} <span id="lock-submit-label">Export .v2box File</span></button>
  </div>`;
  openSheet({ title: "Lock & Share", subtitle: name, body, footer, className: "sheet-tall" });
  requestAnimationFrame(() => wireLockShareSheet());
}

function wireLockShareSheet() {
  const form = qs("#lock-share-form");
  if (!form) return;
  const label = qs("#lock-submit-label");
  const toggle = qs("#lock-config-toggle");
  const fields = qs("#lock-fields");
  const legacy = qs("#legacy-format-toggle");
  const recipients = qs("#ls-recipients");
  const radios = qsa('input[name="shareMode"]', form);
  const syncMode = () => {
    const mode = radios.find((r) => r.checked)?.value || "file";
    form.dataset.mode = mode;
    if (label) label.textContent = mode === "copy" ? "Copy Lock & Share" : "Export .v2box File";
  };
  radios.forEach((r) => r.addEventListener("change", syncMode));
  syncMode();
  const syncLock = () => {
    if (fields) fields.style.display = toggle?.checked ? "" : "none";
  };
  toggle?.addEventListener("change", syncLock);
  syncLock();
  const syncLegacy = () => {
    if (recipients) {
      recipients.disabled = Boolean(legacy?.checked);
      recipients.closest(".field")?.classList.toggle("is-disabled", Boolean(legacy?.checked));
    }
  };
  legacy?.addEventListener("change", syncLegacy);
  syncLegacy();
}

/* -------------------------------- Sort sheet ------------------------------- */

const SORT_OPTIONS = [
  ["default", "Default"],
  ["ping", "Ping"],
  ["name", "Name"],
  ["created", "Newest"],
];

export function openSortSheet() {
  const sortBy = state.settings.sortBy;
  const groups = state.groups;
  const body = `
    ${infoNote("Sort and Group controls how subscriptions and servers are ordered across Home and Configs.", "sliders")}
    <div class="sheet-section">
      <h3 class="form-section-title">Sort By</h3>
      <div class="sort-options">
        ${SORT_OPTIONS.map(([val, label]) => `<button type="button" class="sort-option ${sortBy === val ? "is-active" : ""}" data-action="sort-set" data-value="${val}">
          <span class="radio-mark ${sortBy === val ? "is-on" : ""}" aria-hidden="true">${sortBy === val ? icon("check", 12) : ""}</span>
          <span>${esc(label)}</span>
        </button>`).join("")}
      </div>
    </div>
    <div class="sheet-section">
      <h3 class="form-section-title">Groups &amp; Pins</h3>
      <p class="field-hint">Pinned groups stay at the top. Use the arrows to reorder groups when sorting by Default.</p>
      <div class="sort-group-list">
        ${groups.map((g, index) => `<div class="sort-group-row">
          <span class="sort-group-order">${index + 1}</span>
          <span class="sort-group-copy">
            <span class="sort-group-name">${esc(g.name)} ${g.locked ? icon("lock", 12) : ""}</span>
            <span class="sort-group-sub">${g.type === "subscription" ? "Subscription" : "Local"} · ${serversInGroup(g.id).length} configs</span>
          </span>
          <button type="button" class="icon-btn tiny subtle ${g.pinned ? "is-active" : ""}" data-action="group-toggle-pin" data-id="${esc(g.id)}" aria-label="${g.pinned ? "Unpin" : "Pin"} ${esc(g.name)}">${icon("pin", 16)}</button>
          <button type="button" class="icon-btn tiny subtle" data-action="sort-group-up" data-id="${esc(g.id)}" ${index === 0 ? "disabled" : ""} aria-label="Move group up">${icon("chevronUp", 16)}</button>
          <button type="button" class="icon-btn tiny subtle" data-action="sort-group-down" data-id="${esc(g.id)}" ${index === groups.length - 1 ? "disabled" : ""} aria-label="Move group down">${icon("chevronDown", 16)}</button>
        </div>`).join("")}
      </div>
    </div>
  `;
  openSheet({
    title: "Sort and Group",
    subtitle: "Order subscriptions, pins, and servers",
    body,
    footer: `<button type="button" class="btn btn-primary btn-block" data-action="close-sheet">Done</button>`,
    onClose: () => render(),
  });
}

/* ----------------------------- Auto Select sheet ---------------------------- */

export function openAutoSelectSheet(groupId = null) {
  const group = groupId ? groupById(groupId) : null;
  let pool = state.servers.filter((s) => (!group || s.groupId === group.id) && s.ping !== null && s.ping !== undefined);
  if (!pool.length) pool = state.servers.filter((s) => !group || s.groupId === group.id);
  const candidates = [...pool].sort((a, b) => (a.ping ?? 9999) - (b.ping ?? 9999)).slice(0, 10);
  const hasCandidates = candidates.length > 0;
  const best = candidates[0];
  const body = `<div class="auto-sheet">
    <div class="auto-hero">
      <span class="auto-icon">${icon("gauge", 30)}</span>
      <h2>Auto Select!</h2>
      <p>Runs all configs in the group simultaneously. Every minute, it checks them and connects to the one with the lowest ping.</p>
    </div>
    ${hasCandidates
      ? `<div class="auto-list">
          ${candidates.slice(0, 6).map((s, i) => `<div class="auto-row ${i === 0 ? "is-best" : ""}">
            <span class="auto-rank">${i === 0 ? icon("bolt", 14) : i + 1}</span>
            <span class="auto-flag">${esc(s.flag || "🌐")}</span>
            <span class="auto-name">${esc(s.remark)}<span class="muted"> · ${esc(groupById(s.groupId)?.name || "Custom")}</span></span>
            ${pingBadge(s, { compact: true })}
          </div>`).join("")}
        </div>
        <p class="field-hint center">${best ? `Fastest eligible config: ${esc(best.flag)} ${esc(best.remark)} · ${best.ping ?? "--"} ms` : ""}</p>`
      : infoNote("No valid config available for Smart Connect.", "warning", "warn")}
    ${group ? `<p class="field-hint center">Group: ${esc(group.name)}</p>` : `<p class="field-hint center">Searching all groups for the fastest config.</p>`}
  </div>`;
  const footer = `<div class="sheet-foot-row">
    <button type="button" class="btn btn-secondary" data-action="close-sheet">Cancel</button>
    <button type="button" class="btn btn-primary btn-grow" data-action="auto-select-start" data-group="${esc(groupId || "")}" ${hasCandidates ? "" : "disabled"}>${icon("bolt", 16)} Start Auto Select...</button>
  </div>`;
  openSheet({ title: "Auto Select!", subtitle: group ? group.name : "Smart Connect", body, footer });
}

/* ---------------------------- Subscription sheet --------------------------- */

function plainSwitch(name, checked, label) {
  return `<label class="switch"><input class="switch-input" type="checkbox" name="${esc(name)}" ${checked ? "checked" : ""} aria-label="${esc(label)}"><span class="switch-track"><span class="switch-thumb"></span></span></label>`;
}

export function openAddSubscription(id = "") {
  const editing = Boolean(id);
  const group = editing ? groupById(id) : null;
  if (editing && !group) return;
  if (editing && group.locked) {
    openSheet({
      title: "Edit subscription",
      subtitle: group.name,
      body: `${infoNote("This subscription is locked and cannot be modified.", "lock", "warn")}
        <div class="card pad-card">
          <div class="field"><span class="field-label">Name</span><div class="mono-box small">${esc(group.name)}</div></div>
          <div class="field"><span class="field-label">URL</span><div class="mono-box small mono-break">${esc(group.url || "—")}</div></div>
        </div>`,
      footer: `<button type="button" class="btn btn-secondary btn-block" data-action="close-sheet">Close</button>`,
    });
    return;
  }
  const body = `<form class="sheet-form" id="sub-form" data-form="subscription" data-id="${esc(id || "")}" novalidate>
    <div class="field">
      <label class="field-label" for="sub-name">Name</label>
      <input id="sub-name" class="input" type="text" name="name" value="${esc(group?.name || "")}" placeholder="Aurora Network" required autocomplete="off">
    </div>
    <div class="field">
      <label class="field-label" for="sub-url">URL</label>
      <input id="sub-url" class="input mono" type="url" name="url" value="${esc(group?.url || "")}" placeholder="https://sub.example.com/link" required autocomplete="off" spellcheck="false">
      <p class="field-hint">${icon("link", 13)} Clash or v2rayN subscription link</p>
    </div>
    <div class="lock-toggle-row">
      <div class="setting-copy"><div class="setting-title">Auto Update</div><p class="setting-desc">Refresh this subscription automatically every 12 hours.</p></div>
      ${plainSwitch("autoUpdate", group ? group.autoUpdate : true, "Auto Update")}
    </div>
    ${editing ? `<div class="lock-toggle-row lock-warn-row">
      <div class="setting-copy"><div class="setting-title">${icon("lock", 14)} Lock Subscription</div><p class="setting-desc">Once enabled, this subscription, its URL, and all configurations inside it will be locked. You will not be able to edit, share, or export them.</p></div>
      ${plainSwitch("lockToggle", false, "Lock Subscription")}
    </div>
    ${infoNote("Lock Subscription Warning: Once enabled, this subscription, its URL, and all configurations inside it will be locked. You will not be able to edit, share, or export them.", "warning", "warn")}` : ""}
    ${infoNote("Clash or v2rayN subscription link. Subscription responses are parsed locally in this UI-only build.", "info")}
  </form>`;
  const footer = `<div class="sheet-foot-row">
    <button type="button" class="btn btn-secondary" data-action="close-sheet">Cancel</button>
    <button type="submit" form="sub-form" class="btn btn-primary btn-grow">${editing ? "Save Changes" : `${icon("plus", 16)} Add Subscription`}</button>
  </div>`;
  openSheet({ title: editing ? "Edit subscription" : "Add Subscription", subtitle: "Clash or v2rayN subscription link", body, footer, className: "sheet-tall" });
}

export async function submitSubscriptionForm(form) {
  const id = form.dataset.id || "";
  const fd = new FormData(form);
  const name = String(fd.get("name") || "").trim();
  const url = String(fd.get("url") || "").trim();
  const autoUpdate = Boolean(fd.get("autoUpdate"));
  let validUrl = false;
  try {
    const parsed = new URL(url);
    validUrl = parsed.protocol === "http:" || parsed.protocol === "https:";
  } catch {
    validUrl = false;
  }
  if (!name || !validUrl) {
    showToast("Adding Subscription failed!", { type: "error" });
    return;
  }
  if (id) {
    const group = groupById(id);
    if (!group) return;
    if (group.locked) {
      showToast("This subscription is locked and cannot be modified.", { type: "error" });
      return;
    }
    const wantLock = Boolean(fd.get("lockToggle"));
    if (wantLock) {
      const ok = await openConfirm({
        title: "Lock Subscription Warning",
        message: "Once enabled, this subscription, its URL, and all configurations inside it will be locked. You will not be able to edit, share, or export them.",
        confirmLabel: "Lock Subscription",
        tone: "danger",
        iconName: "lock",
      });
      if (!ok) return;
    }
    group.name = uniqueGroupName(name) === name ? name : name;
    group.url = url;
    group.autoUpdate = autoUpdate;
    if (wantLock) group.locked = true;
    group.updatedAt = Date.now();
    saveState();
    closeSheet();
    showToast(wantLock ? "Subscription locked." : "Subscription updated", { type: "success" });
    render();
    return;
  }
  const group = createSubscription({ name, url, autoUpdate, count: 5, announce: false });
  if (!group) {
    showToast("Adding Subscription failed!", { type: "error" });
    return;
  }
  closeSheet();
  showToast("Updating subscriptions...", { type: "info", iconName: "refresh" });
  setTimeout(() => {
    if (groupById(group.id)) {
      showToast("Subscription added successfully", { type: "success" });
      render();
    }
  }, 380);
  render();
}

export { actionRow };
