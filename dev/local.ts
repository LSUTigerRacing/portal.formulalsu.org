import { $, SQL } from "bun";

/**
 * `bun dev:local`: the whole portal on this computer, with its own database. It never uses the `.env` files, so nothing
 * done here can reach production. `bun dev:local --reset` starts over with fresh sample data.
 *
 *   browser :3100 ─▶ client ─▶ gateway :5196 ─▶ API :5097 ─▶ gateway :54999 ─▶ PostgREST :55433 ─▶ Postgres :55432
 *
 * The gateway stands in for Supabase. It signs every request in as the member picked in "View as", with a key made up
 * for this run. The API checks that token as it always does, against the Supabase it's set to use, so an API that was
 * somehow set to use the real one would refuse every request.
 */
import { homedir } from "node:os";
import { join } from "node:path";

const root = join(import.meta.dir, "..");
const DATABASE_URL = "postgres://postgres@127.0.0.1:55432/postgres";
const SUPABASE = "http://127.0.0.1:54999";
const API = "http://127.0.0.1:5097";
const REST = "http://127.0.0.1:55433";
const SITE = "http://127.0.0.1:3100";

const fail = (message: string): never => {
    console.error(`\n${message}`);
    process.exit(1);
};
const step = (text: string): void => console.log(`• ${text}`);

// 1. The database.
if ((await $`docker info`.quiet().nothrow()).exitCode !== 0) {
    fail("Docker isn't running. Start Docker Desktop, then run this again.");
}
const compose = ["compose", "-f", join(import.meta.dir, "compose.yaml")];
if (process.argv.includes("--reset")) {
    step("Erasing the local practice database");
    await $`docker ${compose} down --volumes`.quiet();
}
step("Starting the local database (the first time downloads it)");
await $`docker ${compose} up --detach --wait db`.quiet();
step("Applying migrations");
await $`bun db:migrate`
    .cwd(join(root, "database"))
    .env({ ...process.env, DATABASE_URL })
    .quiet();

const sql = new SQL(DATABASE_URL, { max: 1 });
const [{ empty }] = await sql`select not exists (select from "user") as empty`;
if (empty) {
    step("Adding sample members, projects and orders");
    await (await import("./seed.ts")).seed(sql);
}
await sql.close();
step("Starting PostgREST (the first time downloads it)");
// After the migrations, so it sees every table.
await $`docker ${compose} up --detach --force-recreate --no-deps rest`.quiet();

// 2. The gateway.
const keys = await crypto.subtle.generateKey({ name: "ECDSA", namedCurve: "P-256" }, true, ["sign", "verify"]);
const jwk = { ...(await crypto.subtle.exportKey("jwk", keys.publicKey)), kid: "local", alg: "ES256", use: "sig" };
const encode = (part: object): string => Buffer.from(JSON.stringify(part)).toString("base64url");

/** The same token Supabase would issue, with app access read from the `access` table like the real sign-in hook does. */
async function token(email: string): Promise<string> {
    const rows = (await (await fetch(`${REST}/access?email=eq.${encodeURIComponent(email)}`)).json()) as Array<{
        app: string;
        level: string;
    }>;
    const claims = {
        iss: `${SUPABASE}/auth/v1`,
        aud: "authenticated",
        exp: Math.floor(Date.now() / 1000) + 300,
        email,
        app_metadata: { provider: "google" },
        access: Object.fromEntries(rows.map(({ app, level }) => [app, level]))
    };
    const body = `${encode({ alg: "ES256", kid: "local", typ: "JWT" })}.${encode(claims)}`;
    const signature = await crypto.subtle.sign({ name: "ECDSA", hash: "SHA-256" }, keys.privateKey, Buffer.from(body));
    return `${body}.${Buffer.from(signature).toString("base64url")}`;
}

async function forward(
    request: Request,
    to: string,
    change: (headers: Headers) => void | Promise<void>
): Promise<Response> {
    const headers = new Headers(request.headers);
    headers.delete("host");
    headers.set("accept-encoding", "identity");
    await change(headers);
    // The API takes a few seconds to start.
    return fetch(to, {
        method: request.method,
        headers,
        body: request.body ? await request.arrayBuffer() : undefined
    }).catch(() => new Response("Not running yet", { status: 502 }));
}

const hostname = "127.0.0.1";
Bun.serve({
    hostname,
    port: 54999,
    fetch(request) {
        const { pathname, search } = new URL(request.url);
        if (pathname === "/auth/v1/.well-known/jwks.json") return Response.json({ keys: [jwk] });
        if (!pathname.startsWith("/rest/v1/")) return new Response("Not in the local setup", { status: 404 });
        return forward(request, REST + pathname.slice("/rest/v1".length) + search, headers =>
            headers.delete("authorization")
        );
    }
});
Bun.serve({
    hostname,
    port: 5196,
    fetch(request) {
        const { pathname, search } = new URL(request.url);
        return forward(request, API + pathname + search, async headers => {
            headers.set("authorization", `Bearer ${await token(headers.get("x-dev-as") ?? "avery@lsu.edu")}`);
        });
    }
});

// 3. The API and the client, with settings that win over their `.env` files.
const dotnet = Bun.which("dotnet") ?? join(homedir(), ".dotnet", "dotnet");
step("Building and starting the API");
const api = Bun.spawn(
    // Built apart from `bin/`, so an API already running from there isn't disturbed.
    [dotnet, "run", "--no-launch-profile", "--artifacts-path", join(import.meta.dir, "build")],
    {
        cwd: join(root, "api/TRFSAE.MemberPortal.API"),
        env: {
            ...process.env,
            SupabaseUrl: SUPABASE,
            SupabaseKey: "sb_secret_local",
            ASPNETCORE_ENVIRONMENT: "Development",
            ASPNETCORE_URLS: API
        },
        stdout: "ignore",
        stderr: "inherit"
    }
);
const children = [api];
const stop = (): never => {
    for (const child of children) child.kill();
    Bun.spawnSync(["docker", ...compose, "stop"]);
    process.exit();
};
process.on("SIGINT", stop);
process.on("SIGTERM", stop);

// It only answers if the API accepted this run's own key, so this also proves it isn't using the real Supabase.
const deadline = Date.now() + 120_000;
let answer: Response | undefined;
while (!answer?.ok) {
    if (api.exitCode !== null) fail("The API didn't start. The reason is above.");
    if (answer?.status === 401 || Date.now() > deadline) {
        api.kill();
        fail(
            "The API isn't using the local database, so it was stopped. Check for settings that override SupabaseUrl."
        );
    }
    await Bun.sleep(300);
    answer = await fetch("http://127.0.0.1:5196/api/season/fetch").catch(() => undefined);
    if (answer?.status === 502 || answer?.status === 500) answer = undefined;
}

children.push(
    Bun.spawn(["bun", "dev", "--port", "3100"], {
        cwd: join(root, "client"),
        // Blank settings turn sign-in off, so "View as" chooses who you are.
        env: {
            ...process.env,
            API_URL: "http://127.0.0.1:5196",
            PUBLIC_SUPABASE_URL: "",
            PUBLIC_SUPABASE_PUBLISHABLE_KEY: "",
            SUPABASE_SECRET_KEY: ""
        },
        stdout: "ignore",
        stderr: "inherit"
    })
);
console.log(
    `\nReady: ${SITE}  (local practice data, production isn't touched)\nPress Ctrl+C to stop. Your changes are kept for next time.`
);
await Promise.race(children.map(child => child.exited));
stop();
