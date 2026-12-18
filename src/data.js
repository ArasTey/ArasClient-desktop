const DAY = 86400000;

export const APP_VERSION = "10.2.2";
export const STORAGE_KEY = "v2box-ui-state-v1";
export const STATE_VERSION = 3;

export const PROTOCOLS = {
  vless: { label: "VLESS", scheme: "vless", defaultPort: 443, group: "stream" },
  vmess: { label: "VMess", scheme: "vmess", defaultPort: 443, group: "stream" },
  trojan: { label: "Trojan", scheme: "trojan", defaultPort: 443, group: "stream" },
  shadowsocks: { label: "Shadowsocks", scheme: "ss", defaultPort: 443, group: "stream" },
  hysteria2: { label: "Hysteria2", scheme: "hy2", defaultPort: 443, group: "own" },
  wireguard: { label: "WireGuard", scheme: "wg", defaultPort: 51820, group: "own" },
  socks: { label: "SOCKS", scheme: "socks", defaultPort: 1080, group: "simple" },
  http: { label: "HTTP", scheme: "http", defaultPort: 8080, group: "simple" },
  ssh: { label: "SSH", scheme: "ssh", defaultPort: 22, group: "own" },
  pingtunnel: { label: "PingTunnel", scheme: "pingtunnel", defaultPort: 443, group: "own" },
  dnstt: { label: "DNSTT", scheme: "dnstt", defaultPort: 53, group: "own" },
  masterdns: { label: "MasterDNS", scheme: "masterdns", defaultPort: 443, group: "own" },
  chain: { label: "Chain", scheme: "chain", defaultPort: 443, group: "own" },
};

export const PROTOCOL_ORDER = [
  "vless",
  "vmess",
  "trojan",
  "shadowsocks",
  "hysteria2",
  "wireguard",
  "socks",
  "http",
  "ssh",
  "pingtunnel",
  "dnstt",
  "masterdns",
  "chain",
];

export const STREAM_PROTOCOLS = new Set(["vless", "vmess", "trojan", "shadowsocks"]);

export const NETWORK_OPTIONS = [
  ["tcp", "TCP (RAW)"],
  ["ws", "WebSocket"],
  ["grpc", "gRPC"],
  ["httpupgrade", "HTTPUpgrade"],
  ["xhttp", "XHTTP"],
  ["kcp", "mKCP"],
  ["http", "HTTP/2"],
];

export const SECURITY_OPTIONS = [
  ["none", "None"],
  ["tls", "TLS"],
  ["reality", "REALITY"],
];

export const PROTOCOL_FIELDS = {
  vless: [
    { key: "uuid", label: "UUID", placeholder: "00000000-0000-4000-8000-000000000000", required: true, mono: true },
    {
      key: "flow",
      label: "Flow",
      type: "select",
      options: [
        ["", "None"],
        ["xtls-rprx-vision", "xtls-rprx-vision"],
        ["xtls-rprx-vision-udp443", "xtls-rprx-vision-udp443"],
      ],
    },
  ],
  vmess: [
    { key: "uuid", label: "UUID", placeholder: "00000000-0000-4000-8000-000000000000", required: true, mono: true },
    { key: "alterId", label: "Alter ID", placeholder: "0", inputmode: "numeric" },
    {
      key: "method",
      label: "Security",
      type: "select",
      options: [
        ["auto", "Auto"],
        ["aes-128-gcm", "AES-128-GCM"],
        ["chacha20-poly1305", "ChaCha20-Poly1305"],
        ["none", "None"],
      ],
    },
  ],
  trojan: [{ key: "password", label: "Password", placeholder: "Trojan password", required: true, secret: true }],
  shadowsocks: [
    {
      key: "method",
      label: "Method",
      type: "select",
      options: [
        ["chacha20-ietf-poly1305", "ChaCha20-IETF-Poly1305"],
        ["aes-256-gcm", "AES-256-GCM"],
        ["aes-128-gcm", "AES-128-GCM"],
        ["2022-blake3-aes-128-gcm", "2022-blake3-aes-128-gcm"],
        ["2022-blake3-aes-256-gcm", "2022-blake3-aes-256-gcm"],
      ],
    },
    { key: "password", label: "Password", placeholder: "Shadowsocks password", required: true, secret: true },
  ],
  hysteria2: [
    { key: "password", label: "Password", placeholder: "Hysteria2 password", required: true, secret: true },
    {
      key: "obfs",
      label: "Obfuscation",
      type: "select",
      options: [
        ["none", "None"],
        ["salamander", "Salamander"],
      ],
    },
    { key: "obfsPassword", label: "Obfs Password", placeholder: "Salamander password", secret: true },
    { key: "portHopping", label: "Port Hopping", placeholder: "20000-30000" },
    { key: "portHoppingInterval", label: "Port Hopping Interval", placeholder: "30", inputmode: "numeric" },
  ],
  wireguard: [
    { key: "privateKey", label: "WARP Private Key", placeholder: "Private key", required: true, secret: true, mono: true },
    { key: "peerPublicKey", label: "Peer Public Key", placeholder: "Peer public key", required: true, mono: true },
    { key: "presharedKey", label: "Preshared Key", placeholder: "Optional", mono: true },
    { key: "localAddress", label: "Local Address", placeholder: "172.16.0.2/32" },
    { key: "mtu", label: "MTU", placeholder: "1420", inputmode: "numeric" },
    { key: "reserved", label: "Reserved", placeholder: "0, 0, 0" },
  ],
  socks: [
    { key: "username", label: "Username", placeholder: "Optional" },
    { key: "password", label: "Password", placeholder: "Optional", secret: true },
  ],
  http: [
    { key: "username", label: "Username", placeholder: "Optional" },
    { key: "password", label: "Password", placeholder: "Optional", secret: true },
    { key: "path", label: "Path", placeholder: "/" },
  ],
  ssh: [
    { key: "username", label: "Username", placeholder: "root", required: true },
    { key: "password", label: "Password", placeholder: "Password", secret: true },
    { key: "privateKey", label: "Private Key", placeholder: "Paste a private key or leave blank", type: "textarea", mono: true },
  ],
  pingtunnel: [
    { key: "key", label: "Key", placeholder: "0", required: true },
    { key: "udpGatewayPort", label: "UDP Gateway Port", placeholder: "10808" },
    {
      key: "mode",
      label: "Mode",
      type: "select",
      options: [
        ["socks5", "SOCKS5"],
        ["icmp", "ICMP"],
      ],
    },
  ],
  dnstt: [
    { key: "domain", label: "Domain", placeholder: "t.example.com", required: true },
    { key: "publicKey", label: "Public Key", placeholder: "Server public key", required: true, mono: true },
    { key: "resolvers", label: "Resolvers (one per line)", placeholder: "8.8.8.8\n1.1.1.1", type: "textarea" },
    { key: "clientKey", label: "Client Key", placeholder: "Optional", mono: true },
  ],
  masterdns: [
    { key: "domain", label: "Domain", placeholder: "t.example.com", required: true },
    { key: "encryptionKey", label: "Encryption Key", placeholder: "Encryption key", required: true, secret: true },
    { key: "resolvers", label: "Resolvers (one per line)", placeholder: "8.8.8.8\n1.1.1.1", type: "textarea" },
    { key: "config", label: "Config (JSON or TOML)", placeholder: "{ }", type: "textarea", mono: true },
  ],
  chain: [
    { key: "chainIds", label: "Server chain", placeholder: "Tokyo Edge 01 → Frankfurt Core", required: false },
    { key: "password", label: "Chain secret", placeholder: "Optional", secret: true },
  ],
};

export const ROUTING_PRESETS = {
  iran: {
    name: "White List (Iran)",
    description: "Route Iranian domains and IPs directly and send everything else through the proxy.",
    rules: [
      { type: "domain", values: ["geosite:category-ads-all"], tag: "block", enabled: true },
      { type: "domain", values: ["geosite:ir", "domain:example.ir"], tag: "direct", enabled: true },
      { type: "ip", values: ["geoip:ir", "geoip:private"], tag: "direct", enabled: true },
    ],
  },
  russia: {
    name: "White List (Russia)",
    description: "Route Russian domains and IPs directly and send everything else through the proxy.",
    rules: [
      { type: "domain", values: ["geosite:category-ads-all"], tag: "block", enabled: true },
      { type: "domain", values: ["geosite:category-ru", "domain:example.ru"], tag: "direct", enabled: true },
      { type: "ip", values: ["geoip:ru", "geoip:private"], tag: "direct", enabled: true },
    ],
  },
  whitelist: {
    name: "White List",
    description: "A compact list for direct access to local and private destinations.",
    rules: [
      { type: "domain", values: ["geosite:private", "geosite:category-ads-all"], tag: "direct", enabled: true },
      { type: "ip", values: ["geoip:private"], tag: "direct", enabled: true },
    ],
  },
  black: {
    name: "Black",
    description: "Send only the listed domains and addresses directly.",
    rules: [
      { type: "domain", values: ["domain:example.com"], tag: "proxy", enabled: true },
      { type: "ip", values: ["geoip:private"], tag: "direct", enabled: true },
    ],
  },
  global: {
    name: "Global",
    description: "Send all traffic through the selected proxy with a private-network bypass.",
    rules: [{ type: "ip", values: ["geoip:private"], tag: "direct", enabled: true }],
  },
};

export const PROTOCOL_SCHEMES = [
  "vless://",
  "vmess://",
  "trojan://",
  "ss://",
  "socks://",
  "http://",
  "hy2://",
  "hysteria2://",
  "wireguard://",
  "ssh://",
  "pingtunnel://",
  "dnstt://",
  "masterdns://",
];

export const GEO_ASSETS = [
  {
    id: "geoip",
    fileName: "geoip.dat",
    displayName: "GeoIP Database",
    detail: "IP ranges by country and region",
    source: "https://github.com/v2fly/geoip/releases/latest/download/geoip.dat",
    size: "21.4 MB",
    updated: "2026-10-19",
    kind: "builtin",
  },
  {
    id: "geosite",
    fileName: "geosite.dat",
    displayName: "GeoSite Database",
    detail: "Domain lists grouped by service and region",
    source: "https://github.com/v2fly/domain-list-community/releases/latest/download/dlc.dat",
    size: "2.3 MB",
    updated: "2026-10-19",
    kind: "builtin",
  },
  {
    id: "iran",
    fileName: "iran.dat",
    displayName: "Iran Domains",
    detail: "Iranian domain and advertising lists",
    source: "https://github.com/bootmortis/iran-hosted-domains/releases/latest/download/iran.dat",
    size: "3.5 MB",
    updated: "2026-10-19",
    kind: "builtin",
  },
];

export function createDefaultSettings() {
  return {
    smartConnect: true,
    stopOnSleep: true,
    preferIpv6: false,
    mux: true,
    xudp: true,
    xhttpOptimization: "normal",
    memoryLimit: 256,
    killSwitch: false,
    enforceRoutes: false,
    includeAllNetworks: false,
    includeLocalNetworks: true,
    includeAPNs: false,
    includeCellularServices: false,
    useXrayTun: true,
    persistTunnel: true,
    onDemand: false,
    onDemandRules: [],
    showAnnouncements: true,
    sendHwid: true,
    lanSharing: false,
    shareProxy: false,
    socksPort: 10808,
    httpPort: 10807,
    proxyInterface: "en0",
    combineWifiCellular: false,
    combineMode: "auto",
    wifiRatio: 60,
    autoSync: false,
    syncServers: false,
    speedTest: {
      timeout: 10,
      endpoint: "speed.cloudflare.com",
      concurrency: 4,
      method: "connection",
    },
    sortBy: "default",
    routing: {
      enabled: true,
      domainStrategy: "IPIfNonMatch",
      defaultTag: "proxy",
      routeOnly: true,
      fragment: false,
      appleOnDirect: false,
      rules: [
        { id: "rule-ads", type: "domain", values: ["geosite:category-ads-all"], tag: "block", enabled: true },
        { id: "rule-private", type: "ip", values: ["geoip:private", "geoip:cn"], tag: "direct", enabled: true },
        { id: "rule-cn", type: "domain", values: ["geosite:cn", "domain:example.org"], tag: "direct", enabled: true },
        { id: "rule-ir", type: "ip", values: ["geoip:ir"], tag: "direct", enabled: true },
      ],
    },
    dns: {
      defaultDns: "cloudflare",
      disableCache: false,
      disableFallback: false,
      disableFallbackIfMatch: false,
      fakeDns: true,
      showInLogs: false,
      queryStrategy: "UseIP",
      servers: [
        {
          id: "dns-cloudflare",
          name: "Cloudflare",
          url: "https://cloudflare-dns.com/dns-query",
          ips: "1.1.1.1, 1.0.0.1",
          scope: "remote",
          ipv6: true,
        },
        {
          id: "dns-google",
          name: "Google",
          url: "https://dns.google/dns-query",
          ips: "8.8.8.8, 8.8.4.4",
          scope: "remote",
          ipv6: true,
        },
        {
          id: "dns-alidns",
          name: "AliDNS",
          url: "https://dns.alidns.com/dns-query",
          ips: "223.5.5.5, 223.6.6.6",
          scope: "domestic",
          ipv6: true,
        },
        {
          id: "dns-quad9",
          name: "Quad9",
          url: "https://dns.quad9.net/dns-query",
          ips: "9.9.9.9, 149.112.112.112",
          scope: "remote",
          ipv6: true,
        },
      ],
    },
    logLevel: "warning",
    accessLog: true,
    errorLog: true,
    dnsLog: false,
  };
}

function seedServers(now) {
  return [
    {
      id: "jp-tokyo",
      groupId: "aurora",
      remark: "Tokyo Edge 01",
      flag: "🇯🇵",
      country: "Japan",
      protocol: "vless",
      address: "jp1.aurora.example",
      port: 443,
      uuid: "11111111-2222-4333-8444-555555555555",
      flow: "xtls-rprx-vision",
      network: "tcp",
      security: "reality",
      sni: "www.example.com",
      fingerprint: "chrome",
      host: "",
      path: "",
      alpn: "",
      ping: 42,
      fakeSni: "",
      connectIp: "",
      selected: true,
      createdAt: now - 42 * DAY,
    },
    {
      id: "de-frankfurt",
      groupId: "aurora",
      remark: "Frankfurt Core",
      flag: "🇩🇪",
      country: "Germany",
      protocol: "trojan",
      address: "de1.aurora.example",
      port: 443,
      password: "aurora-demo-password",
      network: "ws",
      security: "tls",
      sni: "de1.aurora.example",
      host: "de1.aurora.example",
      path: "/aurora",
      alpn: "h2, http/1.1",
      fingerprint: "chrome",
      ping: 68,
      createdAt: now - 40 * DAY,
    },
    {
      id: "sg-singapore",
      groupId: "aurora",
      remark: "Singapore Relay",
      flag: "🇸🇬",
      country: "Singapore",
      protocol: "vmess",
      address: "sg1.aurora.example",
      port: 8443,
      uuid: "22222222-3333-4444-8555-666666666666",
      alterId: "0",
      method: "auto",
      network: "ws",
      security: "tls",
      sni: "sg1.aurora.example",
      host: "sg1.aurora.example",
      path: "/relay",
      fingerprint: "chrome",
      ping: 118,
      createdAt: now - 37 * DAY,
    },
    {
      id: "us-losangeles",
      groupId: "aurora",
      remark: "Los Angeles",
      flag: "🇺🇸",
      country: "United States",
      protocol: "shadowsocks",
      address: "us1.aurora.example",
      port: 443,
      method: "chacha20-ietf-poly1305",
      password: "aurora-ss-demo",
      network: "tcp",
      security: "none",
      ping: 186,
      createdAt: now - 33 * DAY,
    },
    {
      id: "ae-dubai",
      groupId: "atlas",
      remark: "Dubai Transit",
      flag: "🇦🇪",
      country: "United Arab Emirates",
      protocol: "hysteria2",
      address: "ae1.atlas.example",
      port: 443,
      password: "atlas-hy2-demo",
      obfs: "salamander",
      obfsPassword: "atlas-obfs",
      portHopping: "20000-30000",
      portHoppingInterval: "30",
      ping: 96,
      createdAt: now - 22 * DAY,
    },
    {
      id: "nl-amsterdam",
      groupId: "atlas",
      remark: "Amsterdam Relay",
      flag: "🇳🇱",
      country: "Netherlands",
      protocol: "wireguard",
      address: "nl1.atlas.example",
      port: 51820,
      privateKey: "demo-private-key-not-a-real-secret",
      peerPublicKey: "demo-peer-public-key-not-a-real-key",
      presharedKey: "",
      localAddress: "172.16.0.2/32",
      mtu: "1420",
      reserved: "0, 0, 0",
      ping: 154,
      createdAt: now - 20 * DAY,
    },
    {
      id: "ch-zurich",
      groupId: "local",
      remark: "Zurich Lab",
      flag: "🇨🇭",
      country: "Switzerland",
      protocol: "vless",
      address: "ch1.local.example",
      port: 443,
      uuid: "33333333-4444-4555-8666-777777777777",
      flow: "xtls-rprx-vision",
      network: "tcp",
      security: "reality",
      sni: "www.example.com",
      fingerprint: "chrome",
      ping: 74,
      createdAt: now - 10 * DAY,
    },
    {
      id: "gb-london",
      groupId: "local",
      remark: "London SSH",
      flag: "🇬🇧",
      country: "United Kingdom",
      protocol: "ssh",
      address: "uk1.local.example",
      port: 22,
      username: "demo",
      password: "",
      ping: 132,
      createdAt: now - 6 * DAY,
    },
  ];
}

function seedLogs(now) {
  return {
    access: [
      { ts: now - 47000, text: "accepted tcp:jp1.aurora.example:443 [proxy -> direct]" },
      { ts: now - 43000, text: "accepted udp:1.1.1.1:443 [dns -> proxy]" },
      { ts: now - 38000, text: "accepted tcp:www.example.org:443 [proxy -> jp-tokyo]" },
      { ts: now - 29000, text: "accepted tcp:update.example.net:443 [direct]" },
    ],
    error: [
      { ts: now - 342000, text: "proxy/de-frankfurt: context deadline exceeded, retrying handshake" },
      { ts: now - 305000, text: "app/dns: fallback resolver returned SERVFAIL, using cached answer" },
    ],
    dns: [
      { ts: now - 44000, text: "A www.example.org -> 203.0.113.24 (cache miss, 12ms)" },
      { ts: now - 41000, text: "AAAA www.example.org -> 2001:db8::24 (cache miss, 18ms)" },
      { ts: now - 36000, text: "A cdn.example.net -> 198.51.100.8 (cache hit, 0ms)" },
    ],
  };
}

export function createDefaultState() {
  const now = Date.now();
  return {
    version: STATE_VERSION,
    onboarded: false,
    prefs: {
      theme: "system",
      navStyle: "glassy",
      legacySlider: true,
      appIcon: "v2box",
      fabSize: "medium",
      fabFixed: true,
      fabOnlyHome: false,
      proUnlocked: true,
    },
    settings: createDefaultSettings(),
    groups: [
      {
        id: "aurora",
        name: "Aurora Network",
        type: "subscription",
        url: "https://sub.aurora.example/api/v1/client/subscribe?token=demo",
        autoUpdate: true,
        updateHours: 6,
        pinned: true,
        locked: false,
        expiresAt: now + 18 * DAY,
        trafficUsed: 42.6,
        trafficTotal: 100,
        announcement:
          "Scheduled maintenance on Friday, 02:00 to 04:00 UTC. Backup routes keep every region available.",
        hiddenAnnouncement: false,
        supportUrl: "https://t.me/example",
        websiteUrl: "https://example.com",
        createdAt: now - 42 * DAY,
        updatedAt: now - 2 * 3600000,
      },
      {
        id: "atlas",
        name: "Atlas VPN",
        type: "subscription",
        url: "https://sub.atlas.example/subscribe/demo-atlas-token",
        autoUpdate: true,
        updateHours: 12,
        pinned: false,
        locked: false,
        expiresAt: now + 3 * DAY,
        trafficUsed: 88.4,
        trafficTotal: 100,
        announcement: "Atlas traffic is nearing its monthly cap. Auto-update will pause when the cap is reached.",
        hiddenAnnouncement: false,
        supportUrl: "https://t.me/example",
        websiteUrl: "https://example.com",
        createdAt: now - 22 * DAY,
        updatedAt: now - 5 * 3600000,
      },
      {
        id: "local",
        name: "Custom configs",
        type: "local",
        pinned: false,
        locked: false,
        createdAt: now - 10 * DAY,
        updatedAt: now - 6 * DAY,
      },
    ],
    servers: seedServers(now),
    backups: [],
    logs: seedLogs(now),
    geoCustom: [],
  };
}

export function createEmptyServer(protocol = "vless") {
  const now = Date.now();
  return {
    id: `server-${now.toString(36)}`,
    groupId: "local",
    remark: "",
    flag: "🌐",
    country: "Custom",
    protocol,
    address: "",
    port: PROTOCOLS[protocol]?.defaultPort || 443,
    uuid: "",
    flow: "",
    alterId: "0",
    method: protocol === "shadowsocks" ? "chacha20-ietf-poly1305" : "auto",
    password: "",
    obfs: "none",
    obfsPassword: "",
    portHopping: "",
    portHoppingInterval: "30",
    privateKey: "",
    peerPublicKey: "",
    presharedKey: "",
    localAddress: "172.16.0.2/32",
    mtu: "1420",
    reserved: "0, 0, 0",
    username: "",
    key: "",
    udpGatewayPort: "10808",
    mode: "socks5",
    domain: "",
    publicKey: "",
    encryptionKey: "",
    resolvers: "",
    clientKey: "",
    config: "",
    chainIds: "",
    network: "tcp",
    security: protocol === "vless" ? "reality" : "tls",
    sni: "",
    host: "",
    path: "",
    alpn: "",
    fingerprint: "chrome",
    fakeSni: "",
    connectIp: "",
    ping: null,
    createdAt: now,
  };
}

export function protocolLabel(protocol) {
  return PROTOCOLS[protocol]?.label || protocol;
}

export function pingTone(ping) {
  if (ping === null || ping === undefined) return "unknown";
  if (ping <= 100) return "good";
  if (ping <= 200) return "fair";
  return "bad";
}

export function isSecretKey(key) {
  return /password|privateKey|presharedKey|encryptionKey|publicKey|uuid|secret/i.test(key);
}

export function maskValue(value) {
  const text = String(value ?? "");
  if (!text) return "";
  if (text.length <= 6) return "••••••";
  return `${text.slice(0, 3)}••••••${text.slice(-3)}`;
}
