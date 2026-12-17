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
// Friend -> relay: binary [message]. Relay -> friend: binary [message]; text {"t":"joined","id"},
// {"t":"error","reason":"nocode"|"full"}, {"t":"closed"}.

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

export default {
  async fetch(request, env) {
    const url = new URL(request.url);
    if (request.headers.get("Upgrade") !== "websocket") {
      return new Response("Highmeadow multiplayer relay. Open the game to play together.\n");
    }
    if (url.pathname === "/host") {
      let code = cleanCode(url.searchParams.get("code"));
      for (let attempt = 0; attempt < 10; attempt++) {
        if (!code || attempt > 0) code = randomCode();
        const room = env.ROOMS.get(env.ROOMS.idFromName(code));
        const answer = await room.fetch(new Request(`https://room/host?code=${code}`, request));
        if (answer.status !== 409) return answer;
      }
      return new Response("Every code tried was taken. Try again.", { status: 503 });
    }
    const join = url.pathname.match(/^\/join\/([A-Za-z0-9]{6})$/);
    if (join && cleanCode(join[1])) {
      const code = join[1].toUpperCase();
      const room = env.ROOMS.get(env.ROOMS.idFromName(code));
      return room.fetch(new Request("https://room/join", request));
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

    if (url.pathname === "/host") {
      if (this.host()) return new Response("taken", { status: 409 });
      this.state.acceptWebSocket(server, ["host"]);
      server.serializeAttachment({ host: true });
      server.send(JSON.stringify({ t: "room", code: url.searchParams.get("code") }));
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
    server.serializeAttachment({ id });
    server.send(JSON.stringify({ t: "joined", id }));
    host.send(JSON.stringify({ t: "join", id }));
    return new Response(null, { status: 101, webSocket: client });
  }

  webSocketMessage(ws, message) {
    if (typeof message === "string") return;
    const who = ws.deserializeAttachment() || {};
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
