import { DurableObject } from "cloudflare:workers";

const SESSION_TTL_MS = 5 * 60 * 1000;

export class PresenceRoom extends DurableObject {
  constructor(ctx, env) {
    super(ctx, env);
    this.ctx.blockConcurrencyWhile(async () => {
      this.ctx.storage.sql.exec(`
        CREATE TABLE IF NOT EXISTS sessions (
          id TEXT PRIMARY KEY,
          expires_at INTEGER NOT NULL
        )
      `);
    });
  }

  prune(now) {
    this.ctx.storage.sql.exec("DELETE FROM sessions WHERE expires_at <= ?", now);
  }

  countActive() {
    const row = this.ctx.storage.sql.exec("SELECT COUNT(*) AS cnt FROM sessions").one();
    return Number(row?.cnt ?? 0);
  }

  async fetch(request) {
    const url = new URL(request.url);
    if (url.pathname !== "/v1/online") {
      return Response.json({ error: "Not found" }, { status: 404 });
    }

    const now = Date.now();
    this.prune(now);

    const sessionId = (request.headers.get("X-Kyze-Session") || "").trim().slice(0, 128);

    if (request.method === "POST") {
      if (sessionId) {
        this.ctx.storage.sql.exec(
          "INSERT INTO sessions (id, expires_at) VALUES (?, ?) ON CONFLICT(id) DO UPDATE SET expires_at = excluded.expires_at",
          sessionId,
          now + SESSION_TTL_MS
        );
      }
      return Response.json({ active: this.countActive() });
    }

    if (request.method === "GET") {
      return Response.json({ active: this.countActive() });
    }

    if (request.method === "DELETE") {
      if (sessionId) {
        this.ctx.storage.sql.exec("DELETE FROM sessions WHERE id = ?", sessionId);
      }
      return new Response(null, { status: 204 });
    }

    return Response.json({ error: "Method not allowed" }, { status: 405 });
  }
}

export default {
  async fetch(request, env) {
    const url = new URL(request.url);
    if (url.pathname !== "/v1/online") {
      return Response.json({ ok: true, service: "kyze-presence" }, { status: 200 });
    }
    const stub = env.PRESENCE.getByName("global");
    return stub.fetch(request);
  }
};
