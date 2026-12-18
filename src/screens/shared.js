import { esc } from "../lib/dom.js";
import { icon } from "../lib/icons.js";
import { pingBadge, protocolChip, infoNote } from "../lib/components.js";
import { state, serversInGroup, orderedGroups } from "../store.js";
import { PROTOCOLS, pingTone } from "../data.js";
import { runtime } from "../runtime.js";

export function isGroupExpanded(groupId) {
  if (runtime.expandedGroups[groupId] !== undefined) return Boolean(runtime.expandedGroups[groupId]);
  if (groupId === "local") return true;
  return state.servers.some((s) => s.groupId === groupId && s.selected);
}

export function groupMeta(group) {
  const servers = serversInGroup(group.id);
  if (group.type === "local") {
    return {
      text: `${servers.length} ${servers.length === 1 ? "config" : "configs"}`,
      extra: "",
      progress: null,
    };
  }
  let expiry = "∞";
  if (group.expiresAt) {
    const left = Math.ceil((new Date(group.expiresAt).getTime() - Date.now()) / 86400000);
    if (left <= 0) expiry = "Expired";
    else expiry = `${left} ${left === 1 ? "Day left" : "Days left"}`;
  }
  const total = Number(group.trafficTotal) || 0;
  const used = Number(group.trafficUsed) || 0;
  const pct = total > 0 ? Math.max(0, Math.min(100, (used / total) * 100)) : 0;
  return {
    text: `${servers.length} configs`,
    extra: `${expiry} · ${used.toFixed(1)} / ${total.toFixed(0)} GB`,
    progress: pct,
    expired: expiry === "Expired",
  };
}

export function activeSpeedLabel() {
  const server = state.servers.find((s) => s.selected);
  if (!server) return "No Config";
  const ping = runtime.pinging[server.id] ? "…" : server.ping !== null && server.ping !== undefined ? `${server.ping}ms` : "--";
  return `HTTP: ${ping}`;
}

export function announcementCell(group) {
  if (!state.settings.showAnnouncements || !group.announcement || group.hiddenAnnouncement) return "";
  return `<div class="announce" role="note">
    <span class="announce-ico">${icon("bell", 17)}</span>
    <div class="announce-copy">
      <span class="announce-title">Announcement</span>
      <p>${esc(group.announcement)}</p>
    </div>
    <button type="button" class="icon-btn tiny subtle" data-action="dismiss-announcement" data-id="${esc(group.id)}" aria-label="Hide announcement">${icon("x", 15)}</button>
  </div>`;
}

export function serverCell(server, { compactHint = false } = {}) {
  const group = state.groups.find((g) => g.id === server.groupId);
  const locked = Boolean(group?.locked);
  const pinging = Boolean(runtime.pinging[server.id]);
  const tone = pingTone(server.ping);
  return `<div class="server-cell ${server.selected ? "is-selected" : ""} ${locked ? "is-locked" : ""}" data-action="select-server" data-id="${esc(server.id)}" role="button" tabindex="0" aria-pressed="${server.selected}">
    <span class="srv-flag" aria-hidden="true">${esc(server.flag || "🌐")}</span>
    <span class="srv-main">
      <span class="srv-name">${esc(server.remark)} ${server.selected ? `<span class="srv-active">${icon("check", 11)} Active</span>` : ""}</span>
      <span class="srv-meta">
        ${protocolChip(server.protocol, PROTOCOLS[server.protocol]?.label)}
        <span class="srv-addr">${esc(server.address)}:${esc(server.port)}</span>
      </span>
    </span>
    <span class="srv-actions">
      <button type="button" class="ping-btn tone-${tone}" data-action="ping-server" data-id="${esc(server.id)}" aria-label="Ping ${esc(server.remark)}">${pingBadge(server, { pinging, compact: true })}</button>
      ${locked
        ? `<span class="lock-mark" title="Locked subscription">${icon("lock", 16)}</span>`
        : `<button type="button" class="icon-btn subtle srv-more" data-action="server-menu" data-id="${esc(server.id)}" aria-label="Actions for ${esc(server.remark)}">${icon("more", 19)}</button>`}
    </span>
  </div>`;
}

export function groupBodyHtml(group, { context = "configs" } = {}) {
  const servers = serversInGroup(group.id);
  return `${announcementCell(group)}
      ${servers.length
        ? `<div class="server-list">${servers.map((s) => serverCell(s)).join("")}</div>`
        : `<div class="group-empty">
            <span class="group-empty-ico">${icon("server", 22)}</span>
            <p>No configurations yet. Use Import from clipboard, add a manual config, or scan a QR code.</p>
            ${context === "configs" ? `<div class="group-empty-actions"><button type="button" class="btn btn-soft btn-small" data-action="open-manual">${icon("plus", 15)} Add manual config</button><button type="button" class="btn btn-soft btn-small" data-action="import-clipboard">${icon("clipboard", 15)} Import from clipboard</button></div>` : ""}
          </div>`}`;
}

export function groupSection(group, { context = "configs" } = {}) {
  const servers = serversInGroup(group.id);
  const expanded = isGroupExpanded(group.id);
  const meta = groupMeta(group);
  const pingingGroup = servers.length > 0 && servers.every((s) => runtime.pinging[s.id]);
  return `<section class="group-card ${expanded ? "is-open" : ""}" data-group="${esc(group.id)}">
    <div class="group-head-row">
      <button type="button" class="group-toggle" data-action="toggle-group" data-id="${esc(group.id)}" aria-expanded="${expanded}">
        <span class="group-chev ${expanded ? "is-open" : ""}">${icon("chevronRight", 17)}</span>
        <span class="group-titles">
          <span class="group-name-line">
            <span class="group-name">${esc(group.name)}</span>
            ${group.pinned ? `<span class="pin-mark" title="Pinned">${icon("pin", 13)}</span>` : ""}
            ${group.locked ? `<span class="pin-mark" title="Locked">${icon("lock", 13)}</span>` : ""}
            ${group.type === "subscription" ? `<span class="chip chip-type">${icon("cloud", 11)} Sub</span>` : `<span class="chip chip-type">${icon("filePlus", 11)} Local</span>`}
          </span>
          <span class="group-sub">${esc(meta.text)}${meta.extra ? ` · <span class="${meta.expired ? "text-danger" : ""}">${esc(meta.extra)}</span>` : ""}</span>
          ${meta.progress !== null ? `<span class="sub-progress" aria-hidden="true"><span style="width:${meta.progress.toFixed(1)}%"></span></span>` : ""}
        </span>
      </button>
      <div class="group-actions">
        ${servers.length && !group.locked ? `<button type="button" class="text-btn small" data-action="ping-group" data-id="${esc(group.id)}">${pingingGroup ? icon("spinner", 13, "spin") : icon("activity", 13)} Ping</button>` : ""}
        <button type="button" class="icon-btn subtle" data-action="group-menu" data-id="${esc(group.id)}" aria-label="Actions for ${esc(group.name)}">${icon("more", 19)}</button>
      </div>
    </div>
    ${expanded ? `<div class="group-body">${groupBodyHtml(group, { context })}</div>` : ""}
  </section>`;
}

export function allGroupSections(options = {}) {
  const groups = orderedGroups();
  return `<div class="group-stack">${groups.map((g) => groupSection(g, options)).join("")}</div>`;
}

export function topBar(title, { subtitle = "", right = "", back = "Back" } = {}) {
  return `<header class="subnav">
    <button type="button" class="subnav-back" data-action="nav-back" aria-label="Back">${icon("chevronLeft", 20)}<span>${esc(back)}</span></button>
    <div class="subnav-title">
      <h1>${esc(title)}</h1>
      ${subtitle ? `<p>${esc(subtitle)}</p>` : ""}
    </div>
    <div class="subnav-right">${right}</div>
  </header>`;
}

export function note(text, iconName = "info", tone = "info") {
  return infoNote(text, iconName, tone);
}

export function setPath(obj, path, value) {
  const parts = String(path).split(".");
  let cur = obj;
  for (let i = 0; i < parts.length - 1; i += 1) {
    if (!cur[parts[i]] || typeof cur[parts[i]] !== "object") cur[parts[i]] = {};
    cur = cur[parts[i]];
  }
  cur[parts[parts.length - 1]] = value;
  return value;
}

export function getPath(obj, path) {
  const parts = String(path).split(".");
  let cur = obj;
  for (const p of parts) {
    if (cur === null || cur === undefined) return undefined;
    cur = cur[p];
  }
  return cur;
}
