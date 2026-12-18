import { esc } from "../lib/dom.js";
import { icon } from "../lib/icons.js";
import { actionTile } from "../lib/components.js";
import { state } from "../store.js";
import { runtime } from "../runtime.js";
import { allGroupSections } from "./shared.js";

const SORT_OPTIONS = [
  ["default", "Default"],
  ["ping", "Ping"],
  ["name", "Name"],
  ["created", "Newest"],
];

export function renderConfigs() {
  const subCount = state.groups.filter((g) => g.type === "subscription").length;
  const selected = state.servers.find((s) => s.selected);
  return `
    <div class="configs-screen">
      <header class="tab-head">
        <div>
          <h1 class="page-title">Configs</h1>
          <p class="page-sub">${state.servers.length} ${state.servers.length === 1 ? "configuration" : "configurations"} · ${subCount} ${subCount === 1 ? "subscription" : "subscriptions"}</p>
        </div>
        <div class="head-actions">
          <button type="button" class="icon-btn surface" data-action="open-sort" aria-label="Sort and Group">${icon("sliders", 19)}</button>
          <button type="button" class="btn btn-primary btn-small" data-action="open-subscription">${icon("plus", 16)} Add Subscription</button>
        </div>
      </header>

      <section class="import-card">
        <div class="import-grid">
          ${actionTile({ action: "open-manual", iconName: "filePlus", label: "Add manual config", hint: "Build a config or paste JSON", tone: "cyan" })}
          ${actionTile({ action: "import-clipboard", iconName: "clipboard", label: "Import from clipboard", hint: "Share link or subscription text", tone: "indigo" })}
          ${actionTile({ action: "import-file", iconName: "fileImport", label: "Import .v2box file", hint: "Open a locked or shared file", tone: "green" })}
          ${actionTile({ action: "open-scanner", iconName: "scan", label: "Scan or select from photos", hint: "Read QR from image or content", tone: "amber" })}
          ${actionTile({ action: "open-subscription", iconName: "link", label: "Add Subscription", hint: "Clash or v2rayN subscription link", tone: "purple" })}
          ${actionTile({ action: "open-sort", iconName: "tag", label: "Sort and Group", hint: "Pin groups and reorder list", tone: "pink" })}
        </div>
      </section>

      <div class="sort-bar">
        <span class="sort-label">SORT BY:</span>
        <div class="sort-chips" role="radiogroup" aria-label="Sort by">
          ${SORT_OPTIONS.map(
            ([val, label]) => `<label class="sort-chip ${state.settings.sortBy === val ? "is-active" : ""}">
              <input type="radio" name="sort-by" value="${val}" data-change="settings.sortBy" ${state.settings.sortBy === val ? "checked" : ""}>
              <span>${esc(label)}</span>
            </label>`
          ).join("")}
        </div>
      </div>

      ${selected ? `<div class="active-config-strip" data-action="open-server" data-id="${esc(selected.id)}" role="button" tabindex="0">
        <span class="tile tile-green">${icon("shield", 17)}</span>
        <span class="active-copy">
          <span class="active-label">Active configuration</span>
          <span class="active-name">${esc(selected.flag)} ${esc(selected.remark)} <span class="muted">· ${esc(selected.address)}:${esc(selected.port)}</span></span>
        </span>
        <span class="active-chev">${icon("chevronRight", 17)}</span>
      </div>` : ""}

      ${allGroupSections({ context: "configs" })}

      <div class="configs-foot-actions">
        <button type="button" class="btn btn-secondary" data-action="update-all-subs">${icon("refresh", 16)} Update all subscriptions</button>
        <button type="button" class="btn btn-secondary" data-action="ping-all" ${runtime.pingAll ? "disabled" : ""}>${runtime.pingAll ? icon("spinner", 16, "spin") : icon("activity", 16)} ${runtime.pingAll ? "Pinging…" : "Ping All"}</button>
      </div>
      <div class="configs-foot-actions">
        <button type="button" class="btn btn-soft" data-action="remove-local">${icon("trash", 16)} Remove local configs</button>
      </div>
    </div>
  `;
}
