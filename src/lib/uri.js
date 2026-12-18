import { createEmptyServer, PROTOCOLS, PROTOCOL_ORDER } from "../data.js";

const REGIONAL = /\p{Regional_Indicator}{2}/u;

export function b64Encode(text) {
  const bytes = new TextEncoder().encode(String(text));
  let bin = "";
  for (const b of bytes) bin += String.fromCharCode(b);
  return btoa(bin);
}

export function b64Decode(text) {
  const bin = atob(String(text).replace(/\s+/g, "").replace(/-/g, "+").replace(/_/g, "/"));
  const bytes = Uint8Array.from(bin, (c) => c.charCodeAt(0));
  return new TextDecoder().decode(bytes);
}

export function safeDecode(value) {
  try {
    return decodeURIComponent(value);
  } catch {
    return value;
  }
}

export function uriEncodePart(value) {
  return encodeURIComponent(String(value ?? ""));
}

export function splitHostPort(hostport) {
  let host = hostport;
  let port = "";
  if (host.startsWith("[")) {
    const end = host.indexOf("]");
    host = host.slice(1, end);
    if (host.slice(end + 1).startsWith(":")) port = host.slice(end + 2);
  } else {
    const idx = host.lastIndexOf(":");
    if (idx > -1) {
      host = host.slice(0, idx);
      port = host.slice(idx + 1);
    }
  }
  return { host, port };
}

export function guessFlag(remark = "", country = "") {
  const text = `${remark} ${country}`;
  const m = text.match(REGIONAL);
  if (m) return m[0];
  const map = [
    ["iran", "🇮🇷"], ["ایران", "🇮🇷"], ["japan", "🇯🇵"], ["tokyo", "🇯🇵"], ["germany", "🇩🇪"], ["frankfurt", "🇩🇪"],
    ["singapore", "🇸🇬"], ["united states", "🇺🇸"], ["america", "🇺🇸"], ["los angeles", "🇺🇸"], ["emirates", "🇦🇪"], ["dubai", "🇦🇪"],
    ["netherlands", "🇳🇱"], ["amsterdam", "🇳🇱"], ["switzerland", "🇨🇭"], ["zurich", "🇨🇭"], ["united kingdom", "🇬🇧"], ["london", "🇬🇧"],
    ["turkey", "🇹🇷"], ["france", "🇫🇷"], ["russia", "🇷🇺"], ["china", "🇨🇳"], ["hong kong", "🇭🇰"], ["korea", "🇰🇷"], ["canada", "🇨🇦"], ["australia", "🇦🇺"],
  ];
  const lower = text.toLowerCase();
  for (const [key, flag] of map) if (lower.includes(key)) return flag;
  return "🌐";
}

function parseQuery(query) {
  const out = {};
  if (!query) return out;
  for (const part of query.split("&")) {
    if (!part) continue;
    const idx = part.indexOf("=");
    const key = idx === -1 ? part : part.slice(0, idx);
    const value = idx === -1 ? "" : part.slice(idx + 1);
    try {
      out[decodeURIComponent(key)] = decodeURIComponent(value.replace(/\+/g, " "));
    } catch {
      out[key] = value;
    }
  }
  return out;
}

function applyParams(server, params, protocol) {
  const p = params || {};
  if (p.type || p.network) server.network = String(p.type || p.network).toLowerCase();
  if (p.security) server.security = String(p.security).toLowerCase();
  if (p.sni || p.peer) server.sni = p.sni || p.peer;
  if (p.host) server.host = p.host;
  if (p.path) server.path = p.path;
  if (p.fp) server.fingerprint = p.fp;
  if (p.alpn) server.alpn = p.alpn;
  if (p.flow) server.flow = p.flow;
  if (p.encryption) server.encryption = p.encryption;
  if (p.headerType) server.headerType = p.headerType;
  if (p.serviceName) server.serviceName = p.serviceName;
  if (p.mode) server.mode = protocol === "xhttp" ? p.mode : p.mode || server.mode;
  if (p.obfs) server.obfs = p.obfs;
  if (p["obfs-password"] || p.obfsPassword) server.obfsPassword = p["obfs-password"] || p.obfsPassword;
  if (p.mport || p.portHopping) server.portHopping = p.mport || p.portHopping;
  if (p.portHoppingInterval) server.portHoppingInterval = p.portHoppingInterval;
  if (p.pubkey || p.peerPublicKey) server.peerPublicKey = p.pubkey || p.peerPublicKey;
  if (p.presharedKey || p.psk) server.presharedKey = p.presharedKey || p.psk;
  if (p.address || p.localAddress) server.localAddress = p.address || p.localAddress;
  if (p.mtu) server.mtu = p.mtu;
  if (p.reserved) server.reserved = p.reserved;
  if (p.domain) server.domain = p.domain;
  if (p.publicKey || p.publickey) server.publicKey = p.publicKey || p.publickey;
  if (p.encryptionKey || p.key) server.encryptionKey = p.encryptionKey || p.key;
  if (p.resolvers) server.resolvers = p.resolvers;
  if (p.key && protocol === "pingtunnel") server.key = p.key;
  if (p.udpGatewayPort) server.udpGatewayPort = p.udpGatewayPort;
  if (p.clientKey) server.clientKey = p.clientKey;
  if (p.fakeSni) server.fakeSni = p.fakeSni;
  if (p.connectIp) server.connectIp = p.connectIp;
  if (server.network === "tcp" && server.security === "none" && server.sni && !p.security) server.security = "tls";
}

export function buildUri(server) {
  const protocol = server.protocol;
  const remark = server.remark || "V2Box config";
  const host = server.address || "";
  const port = Number(server.port) || PROTOCOLS[protocol]?.defaultPort || 443;
  const auth = (value) => uriEncodePart(value ?? "");
  const makeQuery = (pairs) => {
    const params = new URLSearchParams();
    for (const [k, v] of pairs) {
      if (v !== undefined && v !== null && String(v) !== "") params.set(k, String(v));
    }
    const s = params.toString();
    return s ? `?${s}` : "";
  };

  if (protocol === "chain") {
    const ids = String(server.chainIds || "").split(",").map((x) => x.trim()).filter(Boolean);
    return `chain://${b64Encode(JSON.stringify({ remark, ids, password: server.password || "" }))}`;
  }

  if (protocol === "vmess") {
    const payload = {
      v: "2",
      ps: remark,
      add: host,
      port: String(port),
      id: server.uuid || "",
      aid: String(server.alterId || "0"),
      scy: server.method || "auto",
      net: server.network || "tcp",
      type: "none",
      host: server.host || "",
      path: server.path || "",
      tls: server.security === "tls" ? "tls" : "",
      sni: server.sni || "",
      alpn: server.alpn || "",
      fp: server.fingerprint || "",
    };
    return `vmess://${b64Encode(JSON.stringify(payload))}`;
  }

  const transport = makeQuery([
    ["type", server.network || "tcp"],
    ["security", server.security || "none"],
    ["sni", server.sni || ""],
    ["host", server.host || ""],
    ["path", server.path || ""],
    ["fp", server.fingerprint || ""],
    ["alpn", server.alpn || ""],
    ["flow", protocol === "vless" ? server.flow || "" : ""],
    ["headerType", server.headerType || ""],
    ["serviceName", server.serviceName || ""],
    ["mode", server.network === "xhttp" ? server.xhttpMode || server.mode || "" : ""],
    ["fakeSni", server.fakeSni || ""],
    ["connectIp", server.connectIp || ""],
  ]);

  if (protocol === "vless") return `vless://${auth(server.uuid)}@${host}:${port}${transport}#${auth(remark)}`;
  if (protocol === "trojan") return `trojan://${auth(server.password)}@${host}:${port}${transport}#${auth(remark)}`;
  if (protocol === "hysteria2") {
    const q = makeQuery([
      ["sni", server.sni || ""],
      ["obfs", server.obfs && server.obfs !== "none" ? server.obfs : ""],
      ["obfs-password", server.obfsPassword || ""],
      ["mport", server.portHopping || ""],
      ["portHoppingInterval", server.portHoppingInterval || ""],
      ["alpn", server.alpn || ""],
      ["fakeSni", server.fakeSni || ""],
      ["connectIp", server.connectIp || ""],
    ]);
    return `hy2://${auth(server.password)}@${host}:${port}${q}#${auth(remark)}`;
  }
  if (protocol === "shadowsocks") {
    const userinfo = b64Encode(`${server.method || "chacha20-ietf-poly1305"}:${server.password || ""}`);
    return `ss://${userinfo}@${host}:${port}${transport}#${auth(remark)}`;
  }
  if (protocol === "wireguard") {
    const q = makeQuery([
      ["publickey", server.peerPublicKey || ""],
      ["presharedKey", server.presharedKey || ""],
      ["address", server.localAddress || "172.16.0.2/32"],
      ["mtu", server.mtu || "1420"],
      ["reserved", server.reserved || ""],
      ["fakeSni", server.fakeSni || ""],
      ["connectIp", server.connectIp || ""],
    ]);
    return `wireguard://${auth(server.privateKey)}@${host}:${port}${q}#${auth(remark)}`;
  }
  if (protocol === "socks" || protocol === "http") {
    const userinfo = server.username || server.password ? b64Encode(`${server.username || ""}:${server.password || ""}`) + "@" : "";
    const q = makeQuery([["path", server.path || ""]]);
    const scheme = protocol === "socks" ? "socks" : "http";
    return `${scheme}://${userinfo}${host}:${port}${q}#${auth(remark)}`;
  }
  if (protocol === "ssh") {
    return `ssh://${auth(server.username || "root")}@${host}:${port}#${auth(remark)}`;
  }
  if (protocol === "pingtunnel") {
    const q = makeQuery([
      ["udpGatewayPort", server.udpGatewayPort || "10808"],
      ["mode", server.mode || "socks5"],
    ]);
    return `pingtunnel://${auth(server.key || "")}@${host}:${port}${q}#${auth(remark)}`;
  }
  if (protocol === "dnstt") {
    const q = makeQuery([
      ["domain", server.domain || ""],
      ["resolvers", server.resolvers || ""],
      ["clientKey", server.clientKey || ""],
    ]);
    return `dnstt://${auth(server.publicKey || "")}@${host}:${port}${q}#${auth(remark)}`;
  }
  if (protocol === "masterdns") {
    const q = makeQuery([
      ["domain", server.domain || ""],
      ["resolvers", server.resolvers || ""],
      ["config", server.config || ""],
      ["key", server.encryptionKey || ""],
    ]);
    return `masterdns://${auth(server.encryptionKey || "")}@${host}:${port}${q}#${auth(remark)}`;
  }
  return "";
}

export function serverToJsonObject(server) {
  const out = {};
  const keys = [
    "remark", "protocol", "address", "port", "network", "security", "sni", "host", "path", "alpn", "fingerprint", "flow",
    "uuid", "alterId", "method", "password", "obfs", "obfsPassword", "portHopping", "portHoppingInterval",
    "privateKey", "peerPublicKey", "presharedKey", "localAddress", "mtu", "reserved", "username", "key",
    "udpGatewayPort", "mode", "domain", "publicKey", "encryptionKey", "resolvers", "clientKey", "config",
    "chainIds", "fakeSni", "connectIp", "headerType", "serviceName", "xhttpMode", "country", "flag", "xhttpOptimization",
  ];
  for (const key of keys) {
    if (server[key] !== undefined && server[key] !== null && server[key] !== "") out[key] = server[key];
  }
  out.port = Number(server.port) || 443;
  if (server.protocol === "http" || server.protocol === "socks") out.path = server.path || "";
  return out;
}

function requireField(server, fields, protocol) {
  for (const field of fields) {
    if (!String(server[field] ?? "").trim()) {
      throw new Error(`Missing ${field} for ${PROTOCOLS[protocol]?.label || protocol}`);
    }
  }
}

export function normalizeServer(raw, base = null) {
  const protocol = String(raw.protocol || "vless").toLowerCase();
  if (!PROTOCOLS[protocol]) throw new Error(`Unsupported protocol: ${protocol}`);
  const server = { ...createEmptyServer(protocol), ...(base || {}), ...raw, protocol };
  server.port = Number(server.port) || PROTOCOLS[protocol].defaultPort;
  if (!Number.isFinite(server.port) || server.port < 1 || server.port > 65535) throw new Error("Invalid port");
  server.address = String(server.address || "").trim();
  if (protocol === "chain" && !server.address) server.address = "chain.local";
  if (!server.address) throw new Error("Address is required");
  server.remark = String(server.remark || "").trim() || `${PROTOCOLS[protocol].label} config`;
  server.flag = server.flag || guessFlag(server.remark, server.country);
  if (protocol === "vless") requireField(server, ["uuid"], protocol);
  if (protocol === "vmess") requireField(server, ["uuid"], protocol);
  if (protocol === "trojan" || protocol === "shadowsocks" || protocol === "hysteria2") requireField(server, ["password"], protocol);
  if (protocol === "wireguard") requireField(server, ["privateKey", "peerPublicKey"], protocol);
  if (protocol === "ssh") requireField(server, ["username"], protocol);
  if (protocol === "pingtunnel") requireField(server, ["key"], protocol);
  if (protocol === "dnstt") requireField(server, ["domain", "publicKey"], protocol);
  if (protocol === "masterdns") requireField(server, ["domain", "encryptionKey"], protocol);
  return server;
}

function parseVmess(rest) {
  const payload = safeDecode(rest.split("#")[0]);
  let json;
  try {
    json = JSON.parse(b64Decode(payload));
  } catch {
    throw new Error("Wrong v2ray uri!");
  }
  const server = createEmptyServer("vmess");
  server.remark = json.ps || "VMess config";
  server.address = json.add || "";
  server.port = Number(json.port) || 443;
  server.uuid = json.id || "";
  server.alterId = String(json.aid ?? "0");
  server.method = json.scy || "auto";
  server.network = json.net || "tcp";
  server.host = json.host || "";
  server.path = json.path || "";
  server.sni = json.sni || "";
  server.alpn = json.alpn || "";
  server.fingerprint = json.fp || "chrome";
  server.security = json.tls === "tls" || json.tls === "reality" ? json.tls : json.tls || "none";
  return server;
}

export function parseUri(text) {
  const trimmed = String(text || "").trim();
  const m = trimmed.match(/^([a-z][a-z0-9+.-]*):\/\/([\s\S]*)$/i);
  if (!m) throw new Error("Wrong v2ray uri!");
  const scheme = m[1].toLowerCase();
  const rest = m[2];

  let protocol = null;
  if (scheme === "vless") protocol = "vless";
  else if (scheme === "vmess") protocol = "vmess";
  else if (scheme === "trojan") protocol = "trojan";
  else if (scheme === "ss") protocol = "shadowsocks";
  else if (scheme === "hy2" || scheme === "hysteria2") protocol = "hysteria2";
  else if (scheme === "wireguard" || scheme === "wg") protocol = "wireguard";
  else if (scheme === "socks" || scheme === "socks5") protocol = "socks";
  else if (scheme === "http" || scheme === "https") protocol = "http";
  else if (scheme === "ssh") protocol = "ssh";
  else if (scheme === "pingtunnel") protocol = "pingtunnel";
  else if (scheme === "dnstt") protocol = "dnstt";
  else if (scheme === "masterdns") protocol = "masterdns";
  else if (scheme === "chain") protocol = "chain";
  if (!protocol) throw new Error("Wrong v2ray uri!");

  if (protocol === "vmess") {
    const server = parseVmess(rest);
    return normalizeServer(server);
  }
  if (protocol === "chain") {
    let data;
    try {
      data = JSON.parse(b64Decode(rest.split("#")[0]));
    } catch {
      throw new Error("Wrong v2ray uri!");
    }
    const base = createEmptyServer("chain");
    base.remark = data.remark || "Chain config";
    base.chainIds = Array.isArray(data.ids) ? data.ids.join(", ") : "";
    base.password = data.password || "";
    return normalizeServer(base);
  }

  const [beforeHash, hash = ""] = rest.split("#");
  const [beforeQuery, query = ""] = beforeHash.split("?");
  const params = parseQuery(query);
  let authority = beforeQuery.replace(/\/+$/, "");
  let extraPath = "";
  if (protocol === "http" || protocol === "socks") {
    const slash = beforeQuery.indexOf("/");
    if (slash > -1) {
      authority = beforeQuery.slice(0, slash);
      extraPath = beforeQuery.slice(slash);
    }
  }
  const at = authority.lastIndexOf("@");
  const userinfo = at > -1 ? authority.slice(0, at) : "";
  const hostport = at > -1 ? authority.slice(at + 1) : authority;
  const { host, port } = splitHostPort(hostport);
  const server = createEmptyServer(protocol);
  server.remark = safeDecode(hash) || params.remarks || params.remark || `${PROTOCOLS[protocol].label} config`;
  server.address = safeDecode(host);
  server.port = Number(port) || PROTOCOLS[protocol].defaultPort;
  server.network = "tcp";
  server.security = "none";
  applyParams(server, params, protocol);
  if (extraPath && !server.path) server.path = safeDecode(extraPath);

  const decodedUser = safeDecode(userinfo);
  if (protocol === "vless") server.uuid = decodedUser;
  else if (protocol === "trojan" || protocol === "hysteria2") server.password = decodedUser;
  else if (protocol === "shadowsocks") {
    let creds = decodedUser;
    if (!creds.includes(":")) {
      try {
        creds = b64Decode(creds);
      } catch {
        throw new Error("Wrong v2ray uri!");
      }
    }
    const idx = creds.indexOf(":");
    if (idx === -1) throw new Error("Wrong v2ray uri!");
    server.method = creds.slice(0, idx);
    server.password = creds.slice(idx + 1);
  } else if (protocol === "wireguard") server.privateKey = decodedUser;
  else if (protocol === "socks" || protocol === "http") {
    if (userinfo) {
      let creds = decodedUser;
      if (!creds.includes(":")) {
        try {
          creds = b64Decode(creds);
          if (!creds.includes(":")) creds = `:${decodedUser}`;
        } catch {
          creds = `:${decodedUser}`;
        }
      }
      const idx = creds.indexOf(":");
      server.username = creds.slice(0, idx);
      server.password = creds.slice(idx + 1);
    }
  } else if (protocol === "ssh") server.username = decodedUser || "root";
  else if (protocol === "pingtunnel") server.key = decodedUser;
  else if (protocol === "dnstt") server.publicKey = decodedUser;
  else if (protocol === "masterdns") server.encryptionKey = decodedUser;
  // Query based credentials
  if (protocol === "wireguard" && params.publickey) server.peerPublicKey = params.publickey;
  return normalizeServer(server);
}

export function parseJsonConfig(text) {
  const trimmed = String(text || "").trim();
  if (!trimmed) throw new Error("Wrong v2ray json!");
  if (!trimmed.startsWith("{") && !trimmed.startsWith("[")) {
    if (/[a-z][a-z0-9+.-]*:\/\//i.test(trimmed)) return parseUri(trimmed);
    throw new Error("Wrong v2ray json!");
  }
  let data;
  try {
    data = JSON.parse(trimmed);
  } catch {
    throw new Error("Wrong v2ray json!");
  }
  if (Array.isArray(data)) {
    if (!data.length) throw new Error("Wrong v2ray json!");
    return data.map((item) => parseJsonConfig(JSON.stringify(item)));
  }
  let raw = null;
  if (data.outbounds && Array.isArray(data.outbounds)) {
    const outbound = data.outbounds.find((o) => o && o.protocol && !["freedom", "blackhole", "dns"].includes(String(o.protocol).toLowerCase()));
    if (outbound) {
      const protocol = String(outbound.protocol).toLowerCase();
      const settings = outbound.settings || {};
      const stream = outbound.streamSettings || {};
      const base = createEmptyServer(protocol === "shadowsocks" ? "shadowsocks" : protocol);
      base.remark = data.remarks || data.remark || outbound.tag || "Imported config";
      base.protocol = protocol;
      if (Array.isArray(settings.vnext) && settings.vnext[0]) {
        const vnext = settings.vnext[0];
        base.address = vnext.address || "";
        base.port = Number(vnext.port) || 443;
        const user = (vnext.users && vnext.users[0]) || {};
        if (user.id) base.uuid = user.id;
        if (user.alterId !== undefined) base.alterId = String(user.alterId);
        if (user.flow) base.flow = user.flow;
        if (user.security) base.method = user.security;
      } else if (Array.isArray(settings.servers) && settings.servers[0]) {
        const srv = settings.servers[0];
        base.address = srv.address || "";
        base.port = Number(srv.port) || 443;
        if (srv.method) base.method = srv.method;
        if (srv.password) base.password = srv.password;
        if (Array.isArray(srv.users) && srv.users[0]) {
          base.username = srv.users[0].user || "";
          base.password = srv.users[0].pass || base.password || "";
        }
      } else if (settings.address) {
        base.address = settings.address;
        base.port = Number(settings.port) || 443;
        if (settings.password) base.password = settings.password;
        if (settings.id) base.uuid = settings.id;
      }
      base.network = String(stream.network || "tcp").toLowerCase();
      const security = String(stream.security || "none").toLowerCase();
      base.security = ["tls", "reality", "none"].includes(security) ? security : "none";
      const tls = stream.tlsSettings || {};
      const reality = stream.realitySettings || {};
      const ws = stream.wsSettings || {};
      const grpc = stream.grpcSettings || {};
      const xhttp = stream.xhttpSettings || {};
      const tcp = stream.tcpSettings || {};
      base.sni = tls.serverName || reality.serverName || "";
      base.fingerprint = tls.fingerprint || reality.fingerprint || "chrome";
      base.alpn = Array.isArray(tls.alpn) ? tls.alpn.join(", ") : tls.alpn || "";
      base.host = ws.headers?.Host || tcp.header?.request?.headers?.Host?.[0] || "";
      base.path = ws.path || xhttp.path || "";
      base.serviceName = grpc.serviceName || "";
      raw = base;
    }
  }
  if (!raw) {
    if (!data || typeof data !== "object" || (!data.address && !data.add)) throw new Error("Wrong v2ray json!");
    raw = { ...data };
    if (data.add && !data.address) {
      raw.address = data.add;
      raw.remark = data.ps || data.remark;
      raw.protocol = "vmess";
    }
  }
  return normalizeServer(raw);
}

export function parseImportedText(text) {
  let trimmed = String(text ?? "").replace(/^\uFEFF/, "").trim();
  if (!trimmed) return [];
  if (trimmed.startsWith("{") || trimmed.startsWith("[")) {
    const parsed = parseJsonConfig(trimmed);
    return Array.isArray(parsed) ? parsed : [parsed];
  }
  // Whole-file base64 subscription
  if (!/[a-z][a-z0-9+.-]*:\/\//i.test(trimmed) && /^[A-Za-z0-9+/=_\-\s]{24,}$/.test(trimmed)) {
    try {
      const decoded = b64Decode(trimmed);
      if (/[a-z][a-z0-9+.-]*:\/\//i.test(decoded)) trimmed = decoded.trim();
    } catch {
      // not base64; fall through
    }
  }
  const schemeRe = /^[a-z][a-z0-9+.-]*:\/\//i;
  const candidates = trimmed
    .split(/\r?\n/)
    .flatMap((line) => line.split(/\s+/))
    .map((line) => line.trim())
    .filter(Boolean);
  const uriLines = candidates.filter((line) => schemeRe.test(line));
  const jsonLines = candidates.filter((line) => line.startsWith("{"));
  if (!uriLines.length && !jsonLines.length) throw new Error("Wrong v2ray uri!");
  const servers = [];
  for (const line of [...uriLines, ...jsonLines]) {
    if (line.startsWith("{")) servers.push(parseJsonConfig(line));
    else servers.push(parseUri(line));
  }
  return servers;
}

export function validateRawInput(text) {
  const trimmed = String(text ?? "").trim();
  if (!trimmed) return { valid: false, kind: "empty", error: "", servers: [] };
  const looksJson = trimmed.startsWith("{") || trimmed.startsWith("[");
  try {
    const servers = parseImportedText(trimmed);
    return { valid: servers.length > 0, kind: looksJson ? "json" : "uri", error: "", servers };
  } catch (err) {
    return { valid: false, kind: looksJson ? "json" : "uri", error: String(err.message || "Invalid config"), servers: [] };
  }
}

export function protocolFieldsWithExtras(protocol) {
  return { order: PROTOCOL_ORDER, meta: PROTOCOLS[protocol] || null };
}
