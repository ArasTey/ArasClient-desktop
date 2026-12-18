import { esc, uid } from "./dom.js";
import { icon } from "./icons.js";
import { pingTone } from "../data.js";

export function switchControl({
  checked,
  change,
  label,
  disabled = false,
  value = "",
  checkedValue = "",
  uncheckedValue = "",
}) {
  const dataValue = checkedValue || value;
  return `<label class="switch${disabled ? " is-disabled" : ""}">
    <input class="switch-input" type="checkbox" data-change="${esc(change)}" ${dataValue !== "" ? `data-value="${esc(dataValue)}"` : ""} ${uncheckedValue !== "" ? `data-unchecked="${esc(uncheckedValue)}"` : ""} ${checked ? "checked" : ""} ${disabled ? "disabled" : ""} aria-label="${esc(label)}">
    <span class="switch-track" aria-hidden="true"><span class="switch-thumb"></span></span>
  </label>`;
}

export function iconTile(name, tone = "cyan", size = 18) {
  return `<span class="tile tile-${esc(tone)}">${icon(name, size)}</span>`;
}

export function field({
  label,
  name,
  value = "",
  type = "text",
  placeholder = "",
  hint = "",
  mono = false,
  required = false,
  autofocus = false,
  inputmode = "",
  rows = 4,
  options = null,
  disabled = false,
  min = null,
  max = null,
  step = null,
}) {
  const id = uid("field");
  const common = `id="${id}" name="${esc(name)}" ${required ? "required" : ""} ${disabled ? "disabled" : ""} ${autofocus ? "data-autofocus" : ""}`;
  let control = "";
  if (type === "textarea") {
    control = `<textarea class="input textarea ${mono ? "mono" : ""}" ${common} rows="${rows}" placeholder="${esc(placeholder)}" spellcheck="false">${esc(value)}</textarea>`;
  } else if (type === "select") {
    const opts = (options || [])
      .map(([val, text]) => `<option value="${esc(val)}" ${String(val) === String(value) ? "selected" : ""}>${esc(text)}</option>`)
      .join("");
    control = `<select class="input select" ${common}>${opts}</select>`;
  } else {
    control = `<input class="input ${mono ? "mono" : ""}" ${common} type="${esc(type)}" value="${esc(value)}" placeholder="${esc(placeholder)}" ${inputmode ? `inputmode="${esc(inputmode)}"` : ""} ${min !== null ? `min="${min}"` : ""} ${max !== null ? `max="${max}"` : ""} ${step !== null ? `step="${step}"` : ""} autocomplete="off" spellcheck="false">`;
  }
  return `<div class="field">
    <label class="field-label" for="${id}">${esc(label)}${required ? `<span class="field-req" aria-hidden="true"> *</span>` : ""}</label>
    ${control}
    ${hint ? `<p class="field-hint">${esc(hint)}</p>` : ""}
  </div>`;
}

export function segmented({ name, options, value, change, label = "" }) {
  return `<div class="segmented" role="radiogroup" ${label ? `aria-label="${esc(label)}"` : ""}>
    ${options
      .map(
        ([val, text]) => `<label class="segmented-opt">
          <input type="radio" name="${esc(name)}" value="${esc(val)}" data-change="${esc(change)}" ${String(val) === String(value) ? "checked" : ""}>
          <span>${esc(text)}</span>
        </label>`
      )
      .join("")}
  </div>`;
}

export function pingBadge(server, { pinging = false, compact = false } = {}) {
  if (pinging) {
    return `<span class="ping-badge tone-pending ${compact ? "is-compact" : ""}">${icon("spinner", 12, "spin")}<span>Pinging</span></span>`;
  }
  const ping = server.ping;
  if (ping === null || ping === undefined) {
    return `<span class="ping-badge tone-unknown ${compact ? "is-compact" : ""}">${icon("activity", 12)}<span>Ping</span></span>`;
  }
  const tone = pingTone(ping);
  return `<span class="ping-badge tone-${tone} ${compact ? "is-compact" : ""}">${icon("activity", 12)}<span>${ping} ms</span></span>`;
}

export function protocolChip(protocol, label) {
  return `<span class="chip chip-proto">${esc(label || protocol)}</span>`;
}

export function sectionHeader(title, action = "", subtitle = "") {
  return `<div class="section-head">
    <div>
      <h2 class="section-title">${esc(title)}</h2>
      ${subtitle ? `<p class="section-sub">${esc(subtitle)}</p>` : ""}
    </div>
    ${action ? `<div class="section-action">${action}</div>` : ""}
  </div>`;
}

export function emptyState({ iconName = "info", title, text = "", action = "" }) {
  return `<div class="empty-state">
    <div class="empty-icon">${icon(iconName, 26)}</div>
    <h3>${esc(title)}</h3>
    ${text ? `<p>${esc(text)}</p>` : ""}
    ${action}
  </div>`;
}

export function infoNote(text, iconName = "info", tone = "info") {
  return `<div class="note note-${esc(tone)}"><span class="note-ico">${icon(iconName, 17)}</span><p>${text}</p></div>`;
}

export function actionTile({ action, iconName, label, hint = "", tone = "cyan", wide = false }) {
  return `<button class="quick-tile ${wide ? "is-wide" : ""}" type="button" data-action="${esc(action)}">
    ${iconTile(iconName, tone, 19)}
    <span class="quick-text"><span class="quick-label">${esc(label)}</span>${hint ? `<span class="quick-hint">${esc(hint)}</span>` : ""}</span>
  </button>`;
}

export function listRow({ iconName = null, tileTone = "cyan", title, subtitle = "", trailing = "", action = "", danger = false, disabled = false, chevron = false, meta = "" }) {
  const tag = action ? "button" : "div";
  const attrs = action ? `type="button" data-action="${esc(action)}"` : "";
  return `<${tag} class="row ${danger ? "is-danger" : ""} ${disabled ? "is-disabled" : ""}" ${attrs} ${disabled ? "disabled" : ""}>
    ${iconName ? iconTile(iconName, tileTone, 17) : ""}
    <span class="row-main">
      <span class="row-title">${esc(title)} ${meta}</span>
      ${subtitle ? `<span class="row-sub">${esc(subtitle)}</span>` : ""}
    </span>
    <span class="row-trailing">${trailing}${chevron ? `<span class="row-chevron">${icon("chevronRight", 17)}</span>` : ""}</span>
  </${tag}>`;
}
