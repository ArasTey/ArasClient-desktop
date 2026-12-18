import qrcode from "qrcode-generator";
import { esc, qs, qsa } from "./lib/dom.js";
import { icon } from "./lib/icons.js";

let sheetEl;
let modalEl;
let toastWrap;
let sheetOnClose = null;
let modalResolve = null;
let modalKeyHandler = null;
let modalClickHandler = null;

export function initUI() {
  sheetEl = qs("#sheet");
  modalEl = qs("#modal");
  toastWrap = qs("#toasts");

  sheetEl.addEventListener("click", (event) => {
    if (event.target === sheetEl || event.target.closest("[data-sheet-close]")) {
      closeSheet();
    }
  });
  sheetEl.addEventListener("close", () => {
    document.documentElement.classList.toggle("has-dialog", Boolean(modalEl.open));
    const cb = sheetOnClose;
    sheetOnClose = null;
    if (cb) cb();
  });
  modalEl.addEventListener("close", () => {
    document.documentElement.classList.toggle("has-dialog", Boolean(sheetEl.open));
    if (modalKeyHandler) {
      modalEl.removeEventListener("keydown", modalKeyHandler);
      modalKeyHandler = null;
    }
    if (modalClickHandler) {
      modalEl.removeEventListener("click", modalClickHandler);
      modalClickHandler = null;
    }
    if (modalResolve) {
      const resolve = modalResolve;
      modalResolve = null;
      resolve(false);
    }
  });
}

export function sheetOpen() {
  return Boolean(sheetEl?.open);
}

export function openSheet({ title = "", subtitle = "", body = "", footer = "", onClose = null, className = "" }) {
  if (!sheetEl) return;
  sheetOnClose = onClose;
  sheetEl.className = `sheet ${className}`.trim();
  sheetEl.innerHTML = `
    <div class="sheet-shell">
      <div class="sheet-grab" aria-hidden="true"></div>
      <header class="sheet-head">
        <div class="sheet-heading">
          <h2 class="sheet-title">${esc(title)}</h2>
          ${subtitle ? `<p class="sheet-sub">${esc(subtitle)}</p>` : ""}
        </div>
        <button class="icon-btn subtle" type="button" data-sheet-close aria-label="Close">${icon("x", 20)}</button>
      </header>
      <div class="sheet-body">${body}</div>
      ${footer ? `<footer class="sheet-foot">${footer}</footer>` : ""}
    </div>
  `;
  if (!sheetEl.open) sheetEl.showModal();
  const bodyEl = qs(".sheet-body", sheetEl);
  if (bodyEl) bodyEl.scrollTop = 0;
  requestAnimationFrame(() => {
    const target = qs("[data-autofocus]", sheetEl) || qs(".sheet-heading", sheetEl);
    if (target) target.focus({ preventScroll: true });
  });
  document.documentElement.classList.add("has-dialog");
}

export function updateSheet({ title, subtitle, body, footer, className }) {
  if (!sheetEl?.open) return;
  if (title !== undefined) qs(".sheet-title", sheetEl).textContent = title;
  const subEl = qs(".sheet-sub", sheetEl);
  if (subtitle !== undefined) {
    if (subEl) subEl.textContent = subtitle;
    else if (subtitle) qs(".sheet-heading", sheetEl).insertAdjacentHTML("beforeend", `<p class="sheet-sub">${esc(subtitle)}</p>`);
  }
  if (body !== undefined) {
    const bodyEl = qs(".sheet-body", sheetEl);
    bodyEl.innerHTML = body;
    bodyEl.scrollTop = 0;
  }
  if (footer !== undefined) {
    const footEl = qs(".sheet-foot", sheetEl);
    if (footEl) footEl.innerHTML = footer;
    else qs(".sheet-shell", sheetEl).insertAdjacentHTML("beforeend", `<footer class="sheet-foot">${footer}</footer>`);
  }
  if (className !== undefined) sheetEl.className = `sheet ${className}`.trim();
}

export function closeSheet() {
  if (sheetEl?.open) sheetEl.close();
}

export function setSheetTitle(title, subtitle = "") {
  if (!sheetEl?.open) return;
  qs(".sheet-title", sheetEl).textContent = title;
  const subEl = qs(".sheet-sub", sheetEl);
  if (subEl) subEl.textContent = subtitle;
  else if (subtitle) qs(".sheet-heading", sheetEl).insertAdjacentHTML("beforeend", `<p class="sheet-sub">${esc(subtitle)}</p>`);
}

export function openConfirm({
  title,
  message,
  confirmLabel = "Confirm",
  cancelLabel = "Cancel",
  tone = "danger",
  iconName = "warning",
}) {
  return new Promise((resolve) => {
    if (!modalEl) {
      resolve(false);
      return;
    }
    if (modalEl.open) modalEl.close();
    modalResolve = resolve;
    modalEl.innerHTML = `
      <div class="modal-card">
        <div class="modal-icon tone-${esc(tone)}">${icon(iconName, 26)}</div>
        <h2 class="modal-title">${esc(title)}</h2>
        <p class="modal-text">${esc(message)}</p>
        <div class="modal-actions">
          <button class="btn btn-secondary" type="button" data-modal-cancel>${esc(cancelLabel)}</button>
          <button class="btn ${tone === "danger" ? "btn-danger" : "btn-primary"}" type="button" data-modal-confirm>${esc(confirmLabel)}</button>
        </div>
      </div>
    `;
    modalEl.showModal();
    document.documentElement.classList.add("has-dialog");
    const cancelBtn = qs("[data-modal-cancel]", modalEl);
    const confirmBtn = qs("[data-modal-confirm]", modalEl);
    const finish = (value) => {
      if (!modalEl.open) return;
      if (modalResolve) {
        const r = modalResolve;
        modalResolve = null;
        modalEl.close();
        r(value);
      }
    };
    cancelBtn.addEventListener("click", () => finish(false));
    confirmBtn.addEventListener("click", () => finish(true));
    modalClickHandler = (event) => {
      if (event.target === modalEl) finish(false);
    };
    modalEl.addEventListener("click", modalClickHandler);
    modalKeyHandler = (event) => {
      if (event.key === "Escape") {
        event.preventDefault();
        finish(false);
      }
      if (event.key === "Tab") {
        const items = [cancelBtn, confirmBtn];
        const idx = items.indexOf(document.activeElement);
        if (event.shiftKey && idx <= 0) {
          event.preventDefault();
          confirmBtn.focus();
        } else if (!event.shiftKey && idx === items.length - 1) {
          event.preventDefault();
          cancelBtn.focus();
        }
      }
    };
    modalEl.addEventListener("keydown", modalKeyHandler);
    requestAnimationFrame(() => cancelBtn.focus({ preventScroll: true }));
  });
}

export function showToast(message, { type = "success", iconName = null, duration = 2600 } = {}) {
  if (!toastWrap) return;
  // The reference app keeps a single shared toast item; a new toast replaces the previous one.
  for (const child of [...toastWrap.children]) {
    child.dataset.stale = "1";
    child.classList.remove("is-in");
    setTimeout(() => child.remove(), 220);
  }
  const chosen = iconName || (type === "error" ? "error" : type === "info" ? "info" : "success");
  const el = document.createElement("div");
  el.className = `toast toast-${type}`;
  el.setAttribute("role", type === "error" ? "alert" : "status");
  el.innerHTML = `<span class="toast-ico">${icon(chosen, 18)}</span><span class="toast-text"></span>`;
  qs(".toast-text", el).textContent = message;
  toastWrap.appendChild(el);
  requestAnimationFrame(() => el.classList.add("is-in"));
  const remove = () => {
    el.classList.remove("is-in");
    setTimeout(() => el.remove(), 220);
  };
  const timer = setTimeout(remove, duration);
  el.addEventListener("click", () => {
    clearTimeout(timer);
    remove();
  });
}

export async function copyText(text, okMessage = "Copied!") {
  const value = String(text ?? "");
  let ok = false;
  try {
    if (navigator.clipboard?.writeText) {
      await navigator.clipboard.writeText(value);
      ok = true;
    }
  } catch {
    ok = false;
  }
  if (!ok) {
    try {
      const ta = document.createElement("textarea");
      ta.value = value;
      ta.setAttribute("readonly", "");
      ta.style.position = "fixed";
      ta.style.opacity = "0";
      document.body.appendChild(ta);
      ta.select();
      ok = document.execCommand("copy");
      ta.remove();
    } catch {
      ok = false;
    }
  }
  if (ok) showToast(okMessage, { type: "success" });
  else showToast("Could not access the clipboard.", { type: "error" });
  return ok;
}

export function downloadText(filename, text, mime = "application/json") {
  try {
    const blob = new Blob([text], { type: `${mime};charset=utf-8` });
    const url = URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = url;
    a.download = filename;
    document.body.appendChild(a);
    a.click();
    a.remove();
    setTimeout(() => URL.revokeObjectURL(url), 1500);
    return true;
  } catch {
    showToast("Export failed!", { type: "error" });
    return false;
  }
}

export function readFileText(file) {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => resolve(String(reader.result || ""));
    reader.onerror = () => reject(new Error("read"));
    reader.readAsText(file);
  });
}

export function readFileDataURL(file) {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => resolve(String(reader.result || ""));
    reader.onerror = () => reject(new Error("read"));
    reader.readAsDataURL(file);
  });
}

export function qrSvg(text, label = "QR code") {
  let svg = "";
  try {
    const qr = qrcode(0, "M");
    qr.addData(String(text));
    qr.make();
    svg = qr.createSvgTag({ cellSize: 8, margin: 12, scalable: true, alt: label });
  } catch {
    svg = `<svg viewBox="0 0 100 100" role="img" aria-label="${esc(label)}"><rect width="100" height="100" fill="#fff"/><text x="50" y="54" text-anchor="middle" font-size="8" fill="#000">QR unavailable</text></svg>`;
  }
  return `<div class="qr-frame" role="img" aria-label="${esc(label)}">${svg}</div>`;
}

export function closeAllDialogs() {
  closeSheet();
  if (modalEl?.open) modalEl.close();
}
