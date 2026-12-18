// Highmeadow's multiplayer relay.
//
// Farmers can't reach each other's computers directly (home routers stand in the way), so everyone
// connects here instead, and this passes the game's messages along. It never looks inside them.
//
//   wss://.../host?code=ABC234   the host opens their world. They get that code if it's free, or a new one.
//   wss://.../join/ABC234        a friend joins the world with that code. Up to 7 friends per world.
//
// Each world open to friends is a "room" (a Durable Object, named by its code).
// Host -> relay: binary [to][message], where to = 0 sends to every friend, 1..7 to one friend.
// Relay -> host: binary [from][message]; text {"t":"room","code"}, {"t":"join","id"}, {"t":"leave","id"}.
// The host can also send text {"t":"kick","id","text"}: the friend hears {"t":"kicked","text"} and is closed.
// Friend -> relay: binary [message]. Relay -> friend: binary [message]; text {"t":"joined","id","name","owner"},
// {"t":"error","reason":"nocode"|"full"|"signin"}, {"t":"closed"}.
//
// Playing together needs an account: /host and /join take ?token=, and the relay tells the host who
// each farmer really is ({"t":"room","code","name","owner"}, {"t":"join","id","name","owner"}), so
// names can't be faked. Accounts live in one more Durable Object, "Accounts" (see below):
//   POST /account/create   {name, password, code?}   -> {token, name, owner}
//                          (the owner's name, OWNER_NAME, can only be made with the OWNER_CODE)
//   POST /account/login    {name, password}          -> {token, name, owner}
//   POST /account/me       {token}                   -> {name, owner}
//   POST /account/logout   {token}
//   POST /account/password {token, old, password}    -> {token}
//   POST /account/claim    {token, code}             -> {owner: true}   (the secret OWNER_CODE)
//   POST /account/reset    {token, name, password}   (owner only: a new password for someone)
// Errors come back as {error: "..."} with status 400, 401, 403, 409 or 429.
//
// Friends (all POST, all with {token}):
//   /friends/sync     {token, world?, code?, after?} -> {friends, incoming, outgoing, messages}
//                     (says this farmer is online, and in which world with which join code)
//   /friends/add      {token, name}        a request, or friends at once if they asked first
//   /friends/accept   {token, name}    /friends/decline {token, name}    /friends/remove {token, name}
//   /friends/star     {token, name, star}
//   /friends/send     {token, name, text}  a private message to a friend, wherever they are
//   /friends/history  {token, name}        -> {messages}: the last 60 between the two

const ALPHABET = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
const MAX_FRIENDS = 7;

function cleanCode(text) {
  const code = (text || "").toUpperCase();
  return code.length === 6 && [...code].every((c) => ALPHABET.includes(c)) ? code : null;
}

function randomCode() {
  const bytes = crypto.getRandomValues(new Uint8Array(6));
  return [...bytes].map((b) => ALPHABET[b % ALPHABET.length]).join("");
}

function accounts(env) {
  return env.ACCOUNTS.get(env.ACCOUNTS.idFromName("all"));
}

/** A socket that says why it can't stay, then closes: how a game that isn't signed in hears it. */
function refuse(reason) {
  const [client, server] = Object.values(new WebSocketPair());
  server.accept();
  server.send(JSON.stringify({ t: "error", reason }));
  server.close(1000, reason);
  return new Response(null, { status: 101, webSocket: client });
}

/** The same request, on to a room, carrying who the farmer is. */
function toRoom(url, request, who) {
  const headers = new Headers(request.headers);
  headers.set("X-HM-Name", who.name);
  headers.set("X-HM-Owner", who.owner ? "1" : "0");
  return new Request(url, { method: request.method, headers });
}

export default {
  async fetch(request, env) {
    const url = new URL(request.url);
    if (url.pathname.startsWith("/account/") || url.pathname.startsWith("/friends/")) {
      if (request.method !== "POST") return new Response("Not found", { status: 404 });
      return accounts(env).fetch(new Request("https://accounts" + url.pathname, {
        method: "POST",
        headers: { "Content-Type": "application/json", "X-HM-Ip": request.headers.get("CF-Connecting-IP") || "" },
        body: await request.text(),
      }));
    }
    if (request.headers.get("Upgrade") !== "websocket") {
      return new Response("Highmeadow multiplayer relay. Open the game to play together.\n");
    }
    const token = url.searchParams.get("token") || "";
    const check = await accounts(env).fetch(new Request("https://accounts/verify", {
      method: "POST", body: JSON.stringify({ token }),
    }));
    if (!check.ok) return refuse("signin");
    const who = await check.json();
    if (url.pathname === "/host") {
      let code = cleanCode(url.searchParams.get("code"));
      for (let attempt = 0; attempt < 10; attempt++) {
        if (!code || attempt > 0) code = randomCode();
        const room = env.ROOMS.get(env.ROOMS.idFromName(code));
        const answer = await room.fetch(toRoom(`https://room/host?code=${code}`, request, who));
        if (answer.status !== 409) return answer;
      }
      return new Response("Every code tried was taken. Try again.", { status: 503 });
    }
    const join = url.pathname.match(/^\/join\/([A-Za-z0-9]{6})$/);
    if (join && cleanCode(join[1])) {
      const code = join[1].toUpperCase();
      const room = env.ROOMS.get(env.ROOMS.idFromName(code));
      return room.fetch(toRoom("https://room/join", request, who));
    }
    return new Response("Not found", { status: 404 });
  },
};

export class Room {
  constructor(state) {
    this.state = state;
  }

  host() {
    return this.state.getWebSockets("host")[0] ?? null;
  }

  friends() {
    return this.state.getWebSockets("friend");
  }

  async fetch(request) {
    const url = new URL(request.url);
    const [client, server] = Object.values(new WebSocketPair());
    const name = request.headers.get("X-HM-Name") || "";
    const owner = request.headers.get("X-HM-Owner") === "1";

    if (url.pathname === "/host") {
      if (this.host()) return new Response("taken", { status: 409 });
      this.state.acceptWebSocket(server, ["host"]);
      server.serializeAttachment({ host: true, name, owner });
      server.send(JSON.stringify({ t: "room", code: url.searchParams.get("code"), name, owner }));
      return new Response(null, { status: 101, webSocket: client });
    }

    // A friend joining.
    this.state.acceptWebSocket(server, ["friend"]);
    const host = this.host();
    const used = new Set(this.friends().filter((ws) => ws !== server).map((ws) => ws.deserializeAttachment()?.id));
    let id = 0;
    for (let i = 1; i <= MAX_FRIENDS && !id; i++) if (!used.has(i)) id = i;
    if (!host || !id) {
      server.serializeAttachment({ id: 0 });
      server.send(JSON.stringify({ t: "error", reason: host ? "full" : "nocode" }));
      server.close(1000, host ? "full" : "nocode");
      return new Response(null, { status: 101, webSocket: client });
    }
    server.serializeAttachment({ id, name, owner });
    server.send(JSON.stringify({ t: "joined", id, name, owner }));
    host.send(JSON.stringify({ t: "join", id, name, owner }));
    return new Response(null, { status: 101, webSocket: client });
  }

  webSocketMessage(ws, message) {
    const who = ws.deserializeAttachment() || {};
    if (typeof message === "string") {
      // The host can send a friend home: {"t":"kick","id","text"}.
      if (!who.host) return;
      let note;
      try { note = JSON.parse(message); } catch { return; }
      if (note?.t !== "kick") return;
      for (const friend of this.friends()) {
        if (friend.deserializeAttachment()?.id !== note.id) continue;
        try {
          friend.send(JSON.stringify({ t: "kicked", text: String(note.text || "").slice(0, 200) }));
          friend.close(1000, "kicked");
        } catch {}
      }
      return;
    }
    const bytes = new Uint8Array(message);
    if (who.host) {
      if (bytes.length < 1) return;
      const to = bytes[0];
      const body = bytes.subarray(1);
      for (const friend of this.friends()) {
        const id = friend.deserializeAttachment()?.id;
        if (id && (to === 0 || to === id)) send(friend, body);
      }
    } else if (who.id) {
      const host = this.host();
      if (!host) return;
      const out = new Uint8Array(bytes.length + 1);
      out[0] = who.id;
      out.set(bytes, 1);
      send(host, out);
    }
  }

  webSocketClose(ws) {
    this.gone(ws);
  }

  webSocketError(ws) {
    this.gone(ws);
  }

  gone(ws) {
    const who = ws.deserializeAttachment() || {};
    if (who.host) {
      for (const friend of this.friends()) {
        send(friend, JSON.stringify({ t: "closed" }));
        try { friend.close(1000, "The host closed their world"); } catch {}
      }
    } else if (who.id) {
      const host = this.host();
      if (host) send(host, JSON.stringify({ t: "leave", id: who.id }));
    }
    try { ws.close(1000, "bye"); } catch {}
  }
}

function send(ws, data) {
  try {
    ws.send(data);
  } catch {
    // Already closing: nothing to do.
  }
}

// ───────────────────────── Accounts ─────────────────────────

const NAME = /^[A-Za-z0-9_-]{3,16}$/;
const ITERATIONS = 20000;

function hex(bytes) {
  return [...new Uint8Array(bytes)].map((b) => b.toString(16).padStart(2, "0")).join("");
}

async function hashPassword(password, saltHex) {
  const key = await crypto.subtle.importKey("raw", new TextEncoder().encode(password), "PBKDF2", false, ["deriveBits"]);
  const salt = Uint8Array.from(saltHex.match(/../g).map((h) => parseInt(h, 16)));
  return hex(await crypto.subtle.deriveBits({ name: "PBKDF2", hash: "SHA-256", salt, iterations: ITERATIONS }, key, 256));
}

/** Compares two strings without giving away, by how long it takes, how much of them matched. */
function same(a, b) {
  if (typeof a !== "string" || typeof b !== "string" || a.length !== b.length) return false;
  let diff = 0;
  for (let i = 0; i < a.length; i++) diff |= a.charCodeAt(i) ^ b.charCodeAt(i);
  return diff === 0;
}

function reply(body, status = 200) {
  return new Response(JSON.stringify(body), { status, headers: { "Content-Type": "application/json" } });
}

/**
 * Every account, in one Durable Object with its own little SQL database. Passwords are kept only as
 * salted PBKDF2 hashes. A name is taken whatever its capitals. Wrong passwords slow the next tries
 * down, more each time. Sessions are random tokens, forgotten when the password changes.
 */
export class Accounts {
  constructor(state, env) {
    this.state = state;
    this.env = env;
    this.sql = state.storage.sql;
    this.sql.exec(`CREATE TABLE IF NOT EXISTS accounts (
      key TEXT PRIMARY KEY, name TEXT NOT NULL, salt TEXT NOT NULL, hash TEXT NOT NULL,
      owner INTEGER NOT NULL DEFAULT 0, created INTEGER NOT NULL, fails INTEGER NOT NULL DEFAULT 0, locked INTEGER NOT NULL DEFAULT 0)`);
    this.sql.exec(`CREATE TABLE IF NOT EXISTS sessions (token TEXT PRIMARY KEY, key TEXT NOT NULL, created INTEGER NOT NULL)`);
    // One row each way per friendship; a request is one row in requests until it's answered.
    this.sql.exec(`CREATE TABLE IF NOT EXISTS friends (me TEXT NOT NULL, them TEXT NOT NULL, star INTEGER NOT NULL DEFAULT 0, since INTEGER NOT NULL, PRIMARY KEY (me, them))`);
    this.sql.exec(`CREATE TABLE IF NOT EXISTS requests (asker TEXT NOT NULL, asked TEXT NOT NULL, sent INTEGER NOT NULL, PRIMARY KEY (asker, asked))`);
    this.sql.exec(`CREATE TABLE IF NOT EXISTS presence (key TEXT PRIMARY KEY, seen INTEGER NOT NULL, world TEXT NOT NULL DEFAULT '', code TEXT NOT NULL DEFAULT '')`);
    this.sql.exec(`CREATE TABLE IF NOT EXISTS messages (id INTEGER PRIMARY KEY AUTOINCREMENT, sender TEXT NOT NULL, receiver TEXT NOT NULL, text TEXT NOT NULL, sent INTEGER NOT NULL)`);
    this.sql.exec(`CREATE INDEX IF NOT EXISTS messages_to ON messages (receiver, id)`);
  }

  account(key) {
    return this.sql.exec("SELECT * FROM accounts WHERE key = ?", key).toArray()[0] ?? null;
  }

  bySession(token) {
    if (typeof token !== "string" || token.length !== 64) return null;
    const row = this.sql.exec("SELECT key FROM sessions WHERE token = ?", token).toArray()[0];
    return row ? this.account(row.key) : null;
  }

  newSession(key) {
    const token = hex(crypto.getRandomValues(new Uint8Array(32)));
    this.sql.exec("INSERT INTO sessions (token, key, created) VALUES (?, ?, ?)", token, key, Date.now());
    return token;
  }

  async setPassword(key, password) {
    const salt = hex(crypto.getRandomValues(new Uint8Array(16)));
    const hash = await hashPassword(password, salt);
    this.sql.exec("UPDATE accounts SET salt = ?, hash = ?, fails = 0, locked = 0 WHERE key = ?", salt, hash, key);
    this.sql.exec("DELETE FROM sessions WHERE key = ?", key);
  }

  async fetch(request) {
    const path = new URL(request.url).pathname;
    let body = {};
    try { body = await request.json(); } catch {}
    if (path.startsWith("/friends/")) return this.friends(path, body);
    const password = typeof body.password === "string" ? body.password : "";
    const goodPassword = password.length >= 6 && password.length <= 64;

    switch (path) {
      case "/verify": {
        const a = this.bySession(body.token);
        return a ? reply({ name: a.name, owner: !!a.owner }) : reply({ error: "signin" }, 401);
      }
      case "/account/create": {
        const name = typeof body.name === "string" ? body.name.trim() : "";
        if (!NAME.test(name)) return reply({ error: "A name is 3 to 16 letters, numbers, - or _." }, 400);
        if (!goodPassword) return reply({ error: "A password is 6 to 64 characters." }, 400);
        const key = name.toLowerCase();
        if (this.account(key)) return reply({ error: "That name is taken. Try another." }, 409);
        const code = String(body.code || "").trim();
        const owner = !!code && !!this.env.OWNER_CODE && same(code, this.env.OWNER_CODE);
        if (code && !owner) return reply({ error: "That isn't the owner code." }, 403);
        if (!owner && key === String(this.env.OWNER_NAME || "").toLowerCase()) return reply({ error: "That name is taken. Try another." }, 409);
        const salt = hex(crypto.getRandomValues(new Uint8Array(16)));
        const hash = await hashPassword(password, salt);
        this.sql.exec("INSERT INTO accounts (key, name, salt, hash, owner, created) VALUES (?, ?, ?, ?, ?, ?)", key, name, salt, hash, owner ? 1 : 0, Date.now());
        return reply({ token: this.newSession(key), name, owner });
      }
      case "/account/login": {
        const name = typeof body.name === "string" ? body.name.trim() : "";
        const a = this.account(name.toLowerCase());
        if (!a) return reply({ error: "No account with that name." }, 401);
        const now = Date.now();
        if (a.locked > now) return reply({ error: `Too many tries. Wait ${Math.ceil((a.locked - now) / 1000)} seconds.` }, 429);
        if (!same(await hashPassword(password, a.salt), a.hash)) {
          const fails = a.fails + 1;
          const locked = fails >= 5 ? now + Math.min(3600, 30 * 2 ** (fails - 5)) * 1000 : 0;
          this.sql.exec("UPDATE accounts SET fails = ?, locked = ? WHERE key = ?", fails, locked, a.key);
          return reply({ error: "Wrong password." }, 401);
        }
        this.sql.exec("UPDATE accounts SET fails = 0, locked = 0 WHERE key = ?", a.key);
        return reply({ token: this.newSession(a.key), name: a.name, owner: !!a.owner });
      }
      case "/account/me": {
        const a = this.bySession(body.token);
        return a ? reply({ name: a.name, owner: !!a.owner }) : reply({ error: "Signed out. Sign in again." }, 401);
      }
      case "/account/logout":
        if (typeof body.token === "string") this.sql.exec("DELETE FROM sessions WHERE token = ?", body.token);
        return reply({ ok: true });
      case "/account/password": {
        const a = this.bySession(body.token);
        if (!a) return reply({ error: "Signed out. Sign in again." }, 401);
        if (!same(await hashPassword(typeof body.old === "string" ? body.old : "", a.salt), a.hash)) return reply({ error: "The old password is wrong." }, 401);
        if (!goodPassword) return reply({ error: "A password is 6 to 64 characters." }, 400);
        await this.setPassword(a.key, password);
        return reply({ token: this.newSession(a.key) });
      }
      case "/account/claim": {
        const a = this.bySession(body.token);
        if (!a) return reply({ error: "Signed out. Sign in again." }, 401);
        const code = this.env.OWNER_CODE;
        if (!code || !same(String(body.code || "").trim(), code)) return reply({ error: "That isn't the owner code." }, 403);
        this.sql.exec("UPDATE accounts SET owner = 1 WHERE key = ?", a.key);
        return reply({ owner: true });
      }
      case "/account/reset": {
        const a = this.bySession(body.token);
        if (!a || !a.owner) return reply({ error: "Only the owner can do that." }, 403);
        const b = this.account(String(body.name || "").trim().toLowerCase());
        if (!b) return reply({ error: "No account with that name." }, 404);
        if (!goodPassword) return reply({ error: "A password is 6 to 64 characters." }, 400);
        await this.setPassword(b.key, password);
        return reply({ ok: true });
      }
    }
    return reply({ error: "Not found" }, 404);
  }

  // ───────────────────────── Friends ─────────────────────────

  name(key) {
    return this.account(key)?.name ?? key;
  }

  areFriends(a, b) {
    return this.sql.exec("SELECT 1 FROM friends WHERE me = ? AND them = ?", a, b).toArray().length > 0;
  }

  befriend(a, b) {
    const now = Date.now();
    this.sql.exec("INSERT OR IGNORE INTO friends (me, them, since) VALUES (?, ?, ?)", a, b, now);
    this.sql.exec("INSERT OR IGNORE INTO friends (me, them, since) VALUES (?, ?, ?)", b, a, now);
    this.sql.exec("DELETE FROM requests WHERE (asker = ? AND asked = ?) OR (asker = ? AND asked = ?)", a, b, b, a);
  }

  async friends(path, body) {
    const me = this.bySession(body.token);
    if (!me) return reply({ error: "Signed out. Sign in again." }, 401);
    const other = String(body.name || "").trim().toLowerCase();
    const them = other ? this.account(other) : null;
    const now = Date.now();
    switch (path) {
      case "/friends/sync": {
        const world = String(body.world || "").slice(0, 40), code = String(body.code || "").slice(0, 8);
        this.sql.exec("INSERT INTO presence (key, seen, world, code) VALUES (?, ?, ?, ?) ON CONFLICT(key) DO UPDATE SET seen = excluded.seen, world = excluded.world, code = excluded.code",
          me.key, now, world, code);
        const friends = this.sql.exec(`SELECT f.them, f.star, a.name, p.seen, p.world, p.code FROM friends f
          JOIN accounts a ON a.key = f.them LEFT JOIN presence p ON p.key = f.them WHERE f.me = ?`, me.key).toArray()
          .map((r) => {
            const online = r.seen != null && now - r.seen < 75000;
            return { name: r.name, star: !!r.star, online, world: online ? r.world : "", code: online ? r.code : "" };
          });
        const incoming = this.sql.exec("SELECT a.name FROM requests r JOIN accounts a ON a.key = r.asker WHERE r.asked = ?", me.key).toArray().map((r) => r.name);
        const outgoing = this.sql.exec("SELECT a.name FROM requests r JOIN accounts a ON a.key = r.asked WHERE r.asker = ?", me.key).toArray().map((r) => r.name);
        const after = Number.isFinite(body.after) ? body.after : 0;
        const messages = this.sql.exec(`SELECT m.id, a.name AS sender, m.text, m.sent FROM messages m JOIN accounts a ON a.key = m.sender
          WHERE m.receiver = ? AND m.id > ? ORDER BY m.id LIMIT 50`, me.key, after).toArray();
        return reply({ friends, incoming, outgoing, messages });
      }
      case "/friends/add": {
        if (!them) return reply({ error: "No account with that name." }, 404);
        if (them.key === me.key) return reply({ error: "That's you!" }, 400);
        if (this.areFriends(me.key, them.key)) return reply({ error: `${them.name} is already your friend.` }, 409);
        const asked = this.sql.exec("SELECT 1 FROM requests WHERE asker = ? AND asked = ?", them.key, me.key).toArray().length > 0;
        if (asked) {
          this.befriend(me.key, them.key);
          return reply({ friends: true, name: them.name });
        }
        const waiting = this.sql.exec("SELECT COUNT(*) AS n FROM requests WHERE asker = ?", me.key).one().n;
        if (waiting >= 50) return reply({ error: "Too many requests waiting for an answer." }, 429);
        this.sql.exec("INSERT OR IGNORE INTO requests (asker, asked, sent) VALUES (?, ?, ?)", me.key, them.key, now);
        return reply({ friends: false, name: them.name });
      }
      case "/friends/accept": {
        if (!them) return reply({ error: "No account with that name." }, 404);
        const asked = this.sql.exec("SELECT 1 FROM requests WHERE asker = ? AND asked = ?", them.key, me.key).toArray().length > 0;
        if (!asked) return reply({ error: "They haven't asked." }, 404);
        this.befriend(me.key, them.key);
        return reply({ ok: true, name: them.name });
      }
      case "/friends/decline":
        if (them) this.sql.exec("DELETE FROM requests WHERE (asker = ? AND asked = ?) OR (asker = ? AND asked = ?)", them.key, me.key, me.key, them.key);
        return reply({ ok: true });
      case "/friends/remove":
        if (them) this.sql.exec("DELETE FROM friends WHERE (me = ? AND them = ?) OR (me = ? AND them = ?)", me.key, them.key, them.key, me.key);
        return reply({ ok: true });
      case "/friends/star":
        if (them) this.sql.exec("UPDATE friends SET star = ? WHERE me = ? AND them = ?", body.star ? 1 : 0, me.key, them.key);
        return reply({ ok: true });
      case "/friends/send": {
        if (!them || !this.areFriends(me.key, them.key)) return reply({ error: "You can only write to friends." }, 403);
        const text = String(body.text || "").replace(/[\u0000-\u001f]/g, "").trim().slice(0, 120);
        if (!text) return reply({ error: "Nothing to send." }, 400);
        // A little limit, against a stuck key: 20 a minute.
        const recent = this.sql.exec("SELECT COUNT(*) AS n FROM messages WHERE sender = ? AND sent > ?", me.key, now - 60000).one().n;
        if (recent >= 20) return reply({ error: "Slow down a little." }, 429);
        this.sql.exec("INSERT INTO messages (sender, receiver, text, sent) VALUES (?, ?, ?, ?)", me.key, them.key, text, now);
        // Old messages fade away: a month is kept.
        this.sql.exec("DELETE FROM messages WHERE sent < ?", now - 30 * 86400000);
        return reply({ ok: true, sent: now });
      }
      case "/friends/history": {
        if (!them || !this.areFriends(me.key, them.key)) return reply({ messages: [] });
        const messages = this.sql.exec(`SELECT m.id, a.name AS sender, m.text, m.sent FROM messages m JOIN accounts a ON a.key = m.sender
          WHERE (m.sender = ? AND m.receiver = ?) OR (m.sender = ? AND m.receiver = ?) ORDER BY m.id DESC LIMIT 60`,
          me.key, them.key, them.key, me.key).toArray().reverse();
        return reply({ messages });
      }
    }
    return reply({ error: "Not found" }, 404);
  }
}
