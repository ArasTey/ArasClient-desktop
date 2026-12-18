import { esc } from "../lib/dom.js";
import { icon } from "../lib/icons.js";
import { infoNote } from "../lib/components.js";
import { ROUTING_PRESETS } from "../data.js";

const FEATURE_PAGES = [
  {
    key: "welcome",
    title: "Welcome to V2Box",
    kicker: "Premium network utility and client proxy",
    body: "A focused workspace for your proxy profiles. Connect, switch servers, tune routing and keep every subscription in one place.",
  },
  {
    key: "protocols",
    title: "Protocol Negotiation",
    body: "One client for modern proxy protocols. Pick a profile and V2Box handles transport, TLS and negotiation details for you.",
    visual: "protocols",
  },
  {
    key: "routing",
    title: "Configuration & Routing",
    body: "Send what you choose through the proxy, keep local networks direct and block unwanted domains with ordered rules.",
    visual: "routing",
  },
  {
    key: "connection",
    title: "Network Connection",
    body: "Connect with a tap or slide. Live status shows elapsed time, transfer, memory usage and the resolved IP while you are online.",
    visual: "connection",
  },
];

function artFor(kind) {
  if (kind === "protocols") {
    return `<div class="onboard-art art-protocols" aria-hidden="true">
      <div class="proto-orbit">
        <span class="chip chip-proto">VLESS</span>
        <span class="chip chip-proto">VMess</span>
        <span class="chip chip-proto">Trojan</span>
        <span class="chip chip-proto">Hysteria2</span>
        <span class="chip chip-proto">Shadowsocks</span>
        <span class="chip chip-proto">WireGuard</span>
        <span class="chip chip-proto">SSH</span>
        <span class="chip chip-proto">DNSTT</span>
        <span class="chip chip-proto">MasterDNS</span>
      </div>
      <div class="art-core">${icon("shield", 34)}</div>
    </div>`;
  }
  if (kind === "routing") {
    return `<div class="onboard-art art-routing" aria-hidden="true">
      <div class="art-route-row"><span class="art-dot cyan"></span><span class="art-route-name">All other traffic</span><span class="art-target target-proxy">Proxy</span></div>
      <div class="art-route-row"><span class="art-dot green"></span><span class="art-route-name">Local networks</span><span class="art-target target-direct">Direct</span></div>
      <div class="art-route-row"><span class="art-dot red"></span><span class="art-route-name">Ads and trackers</span><span class="art-target target-block">Block</span></div>
      <div class="art-route-foot">${icon("route", 15)}<span>Rules are checked from top to bottom</span></div>
    </div>`;
  }
  if (kind === "connection") {
    return `<div class="onboard-art art-connection" aria-hidden="true">
      <div class="art-ring">
        <span class="art-ring-dot"></span>
        ${icon("power", 46)}
      </div>
      <div class="art-stats">
        <span>${icon("arrowUp", 14)} 1.2 MB/s</span>
        <span>${icon("arrowDown", 14)} 8.4 MB/s</span>
        <span>${icon("pulse", 14)} 42 ms</span>
      </div>
    </div>`;
  }
  return "";
}

function styleCard(style, title, image, desc, selected) {
  return `<button type="button" class="style-card ${selected ? "is-selected" : ""}" data-action="onboard-choice" data-key="navStyle" data-value="${style}" aria-pressed="${selected}">
    <span class="style-art"><img src="${image}" width="1314" height="700" alt="${esc(title)} navigation layout preview" loading="lazy"></span>
    <span class="style-copy">
      <span class="style-name">${esc(title)} ${selected ? `<span class="style-check">${icon("check", 13)}</span>` : ""}</span>
      <span class="style-desc">${esc(desc)}</span>
    </span>
  </button>`;
}

function setupPage(draft) {
  const presets = [
    ["global", "Global", "Send all traffic through the selected proxy, with a direct bypass for private networks."],
    ["iran", "White List (Iran)", "Iranian domains and IPs go direct. Everything else uses the proxy."],
    ["russia", "White List (Russia)", "Russian domains and IPs go direct. Everything else uses the proxy."],
  ];
  return `
    <div class="setup-block">
      <span class="eyebrow">${icon("sliders", 15)} Quick setup</span>
      <h1 class="onboard-title">Let's customize your experience</h1>
      <p class="onboard-lead">Pick a starting routing preset and default interface. You can change every option later in Settings.</p>

      <h2 class="setup-label">Select Default Routing Preset</h2>
      <div class="preset-list" role="radiogroup" aria-label="Default routing preset">
        ${presets
          .map(
            ([id, name, desc]) => `<button type="button" class="preset-card ${draft.routingPreset === id ? "is-selected" : ""}" role="radio" aria-checked="${draft.routingPreset === id}" data-action="onboard-choice" data-key="routingPreset" data-value="${id}">
              <span class="radio-mark" aria-hidden="true">${draft.routingPreset === id ? icon("check", 13) : ""}</span>
              <span class="preset-copy"><span class="preset-name">${esc(name)}</span><span class="preset-desc">${esc(desc)}</span></span>
            </button>`
          )
          .join("")}
      </div>

      <h2 class="setup-label">Choose Default Interface</h2>
      <div class="segmented segmented-3" role="radiogroup" aria-label="Default interface">
        ${[
          ["auto", "Auto"],
          ["wifi", "Wi-Fi"],
          ["cellular", "Cellular"],
        ]
          .map(
            ([val, text]) => `<label class="segmented-opt">
              <input type="radio" name="onboard-interface" value="${val}" data-change="onboard-interface" ${draft.interface === val ? "checked" : ""}>
              <span>${esc(text)}</span>
            </label>`
          )
          .join("")}
      </div>

      <h2 class="setup-label">Navigation Style</h2>
      <div class="style-grid">
        ${styleCard("legacy", "Legacy", "/assets/layout-legacy.png", "Connection slider and a classic three-tab bar.", draft.navStyle === "legacy")}
        ${styleCard("glassy", "Glassy", "/assets/layout-glassy.png", "Floating power button and a compact glass tab bar.", draft.navStyle === "glassy")}
      </div>
      ${infoNote("Legacy and Glassy can be switched at any time from Settings, Appearance.", "info")}
    </div>
  `;
}

export function renderOnboarding() {
  const runtime = window.__v2boxRuntime;
  const step = Math.max(0, Math.min(4, runtime.onboardStep || 0));
  const draft = runtime.onboardDraft || { routingPreset: "global", interface: "auto", navStyle: "glassy" };
  if (step === 4) {
    const preset = ROUTING_PRESETS[draft.routingPreset] || ROUTING_PRESETS.global;
    return `<div class="onboarding">
      <div class="onboard-top">
        <span class="onboard-step-label">Step ${step} of 4</span>
        <button type="button" class="text-btn" data-action="onboard-skip">Skip setup</button>
      </div>
      <div class="onboard-scroll" id="onboard-scroll">
        <div class="onboard-inner">
          ${setupPage(draft)}
          <p class="setup-summary">Starting with <strong>${esc(preset.name)}</strong>. You can import configs or a subscription right after setup.</p>
        </div>
      </div>
      <div class="onboard-dots" aria-hidden="true">${[0, 1, 2, 3, 4].map((i) => `<span class="dot ${i === step ? "is-active" : ""}"></span>`).join("")}</div>
      <footer class="onboard-footer">
        <button type="button" class="btn btn-secondary" data-action="onboard-back">${icon("chevronLeft", 17)} Back</button>
        <button type="button" class="btn btn-primary btn-grow" data-action="onboard-finish">Start Using V2Box</button>
      </footer>
    </div>`;
  }

  const page = FEATURE_PAGES[step];
  if (step === 0) {
    return `<div class="onboarding">
      <div class="onboard-top">
        <span class="onboard-step-label">V2BOX ${esc("10.2.2")}</span>
        <button type="button" class="text-btn" data-action="onboard-skip">Skip setup</button>
      </div>
      <div class="onboard-scroll" id="onboard-scroll">
        <div class="onboard-inner onboard-welcome">
          <img class="welcome-icon" src="/assets/${draft.navStyle === "legacy" ? "icon-v2box.png" : "icon-v2box.png"}" width="112" height="112" alt="V2Box app icon" fetchpriority="high">
          <span class="eyebrow">${icon("shield", 15)} Premium network utility</span>
          <h1 class="onboard-title onboard-title-lg">${esc(page.title)}</h1>
          <p class="onboard-lead">${esc(page.body)}</p>
          <div class="welcome-list">
            ${[
              ["shield", "Protocol Negotiation", "VLESS, VMess, Trojan, Shadowsocks, Hysteria2, WireGuard, SSH and DNS tunnels."],
              ["route", "Configuration & Routing", "Subscriptions, manual profiles and ordered routing rules with Geo assets."],
              ["power", "Network Connection", "One-tap control, live transfer stats and quick server switching."],
            ]
              .map(
                ([ic, title, text]) => `<div class="welcome-item">
                  <span class="tile tile-cyan">${icon(ic, 19)}</span>
                  <span><span class="welcome-item-title">${esc(title)}</span><span class="welcome-item-text">${esc(text)}</span></span>
                </div>`
              )
              .join("")}
          </div>
        </div>
      </div>
      <div class="onboard-dots" aria-hidden="true">${[0, 1, 2, 3, 4].map((i) => `<span class="dot ${i === step ? "is-active" : ""}"></span>`).join("")}</div>
      <footer class="onboard-footer">
        <button type="button" class="btn btn-primary btn-grow" data-action="onboard-next">Get Started</button>
      </footer>
    </div>`;
  }

  return `<div class="onboarding">
    <div class="onboard-top">
      <button type="button" class="icon-btn subtle" data-action="onboard-back" aria-label="Previous step">${icon("chevronLeft", 20)}</button>
      <span class="onboard-step-label">Step ${step} of 4</span>
      <button type="button" class="text-btn" data-action="onboard-skip">Skip setup</button>
    </div>
    <div class="onboard-scroll" id="onboard-scroll">
      <div class="onboard-inner">
        ${artFor(page.visual)}
        <span class="eyebrow">${icon("compass", 15)} Feature ${step} of 3</span>
        <h1 class="onboard-title">${esc(page.title)}</h1>
        <p class="onboard-lead">${esc(page.body)}</p>
      </div>
    </div>
    <div class="onboard-dots" aria-hidden="true">${[0, 1, 2, 3, 4].map((i) => `<span class="dot ${i === step ? "is-active" : ""}"></span>`).join("")}</div>
    <footer class="onboard-footer">
      <button type="button" class="btn btn-secondary" data-action="onboard-back">Back</button>
      <button type="button" class="btn btn-primary btn-grow" data-action="onboard-next">Continue</button>
    </footer>
  </div>`;
}
