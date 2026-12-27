# Running the portal in production

Everything runs on one DigitalOcean droplet (a rented Linux computer) at `https://portal.formulalsu.org`.

## How the pieces fit

```
browser
  │ https
Cloudflare             owns the domain's DNS, hides the droplet's address
  │ https, port 443
DigitalOcean firewall  drops everything except Cloudflare (443) and you (22)
  │
droplet ── Docker ─────────────────────────────────
  │
  web (Caddy)          the only container with an open port
  ├─ /api/*  ─▶ api     .NET, port 8080 ───┐
  └─ the rest ─▶ client SvelteKit, port 3000 ┤
                                           ▼
                                  Supabase (sign-in and database, hosted by them)
```

**Why two apps?** The client sends pages to the browser and handles sign-in. The page then asks the API for data at `/api/...`, sending the person's sign-in token. The API checks that token on every request, so the API decides who can do what; the client only decides what to show.

**Why a web server in front?** The browser needs one address, but two programs are answering. Caddy reads each path and picks one. In development, Vite does the same job (`proxy` in `client/vite.config.ts`). Because both share an address, the browser treats them as one site.

**Why can't anyone reach the apps directly?** `compose.yaml` gives a port to `web` only. The other two sit on a private network that Docker makes, where containers find each other by name (`api:8080`). Port 8080 exists inside that network and nowhere else.

**Why Docker Compose?** One file describes all three programs, and Docker restarts them after a crash or a reboot. The server needs nothing but Docker: the exact Bun and .NET versions come from the Dockerfiles, so your computer and the server run the same thing.

| File | What it does |
| --- | --- |
| `compose.yaml` | What runs, how it's connected, what restarts |
| `Caddyfile` | Which app gets which path, and the HTTPS certificate |
| `client.Dockerfile`, `api.Dockerfile` | How to turn the code into something runnable |
| `../.dockerignore` | What to keep out of those builds, above all `.env` files |

### Where settings live

Secrets stay on the server in `/etc/portal`, outside the repository, so Git can't pick them up. Docker hands them to each app as environment variables when it starts. Neither app gets the other's file.

| Where | Names |
| --- | --- |
| `/etc/portal/api.env` | `SupabaseUrl`, `SupabaseKey` (the secret key) |
| `/etc/portal/client.env` | `PUBLIC_SUPABASE_URL`, `PUBLIC_SUPABASE_PUBLISHABLE_KEY`, `SUPABASE_SECRET_KEY` |
| `/etc/portal/certs/` | `origin.pem`, `origin.key` (the HTTPS certificate and its key) |
| `compose.yaml` | `ORIGIN`, `ASPNETCORE_ENVIRONMENT`. Not secret, so they're in Git |

Anything named `PUBLIC_` is sent to every visitor's browser. Never put a secret key in one.

`ASPNETCORE_ENVIRONMENT=Production` turns off the API explorer. `ORIGIN` tells the client its public address, which it uses to build the link Google sends people back to.

## First setup

Do these in order. Nothing changes for visitors until step 6.

### 1. Droplet and firewall

1. Create an Ubuntu LTS droplet with at least 2 GB of memory and sign in with an SSH key, not a password. The running portal uses little memory; building it is what needs the room.
2. In DigitalOcean, go to **Networking → Firewalls**, create a firewall with only these inbound rules, and apply it to the droplet:

   | Port | Allowed from |
   | --- | --- |
   | 22 (SSH) | your own IP address |
   | 443 (HTTPS) | every range on [cloudflare.com/ips](https://www.cloudflare.com/ips/) |

   Use this firewall, not `ufw` on the droplet: ports opened by Docker skip `ufw`'s rules.
3. Connect with `ssh root@<droplet address>` and install Docker by following [Docker's Ubuntu instructions](https://docs.docker.com/engine/install/ubuntu/) (the `apt` repository). It sets Docker to start on boot, which is what brings the portal back after a reboot.

### 2. Code

```sh
git clone https://github.com/LSUTigerRacing/portal.formulalsu.org.git /opt/portal
```

### 3. Certificate

Cloudflare and the droplet need HTTPS between them too. Cloudflare issues a free certificate for exactly that.

1. In Cloudflare, go to **SSL/TLS → Origin Server → Create Certificate**. Keep the defaults, with `portal.formulalsu.org` covered by the hostnames. The key is shown only once, so keep the page open.
2. On the droplet, make the folder and paste each part into its file:

   ```sh
   umask 077
   mkdir -p /etc/portal/certs
   nano /etc/portal/certs/origin.pem
   nano /etc/portal/certs/origin.key
   ```

Write down when it expires: Cloudflare doesn't send reminders.

### 4. Settings

```sh
umask 077
nano /etc/portal/api.env
nano /etc/portal/client.env
```

Write one `NAME=value` per line, using the names in the table above. The values are in Supabase under **Project Settings → API Keys**. `umask 077` makes new files readable by root only.

Don't run `docker compose config` while sharing your screen or pasting output: it prints every value.

### 5. Start it and test on the droplet

```sh
cd /opt/portal/deploy
docker compose up -d --build
docker compose ps
```

All three should say `Up`. If one says `Restarting`, [read its logs](#reading-logs).

These checks talk to Caddy directly, before Cloudflare is involved. `-k` skips the certificate check, since only Cloudflare trusts this one.

```sh
check() { curl -sk -o /dev/null -w "$1 %{http_code}\n" --resolve portal.formulalsu.org:443:127.0.0.1 "https://portal.formulalsu.org$1"; }
check /login               # 200: the client answers
check /api/season/fetch    # 401: the API answers, and refuses anyone not signed in
check /scalar              # 404: the API explorer is off
```

### 6. Point the domain at it

On 2026-12-26 this address redirected to `app.formulalsu.org`. Find that redirect in Cloudflare (**Rules**, or a DNS record pointing at another host) and note it down before removing it, so you can put it back.

1. **DNS:** an `A` record named `portal` with the droplet's address, **Proxied** (orange cloud).
2. **Encryption mode:** Full (strict), so Cloudflare checks the certificate from step 3. The main SSL/TLS setting covers every `formulalsu.org` site, so set it for this one only: **Rules → Configuration Rules**, hostname equals `portal.formulalsu.org`, SSL → Full (strict).
3. **HTTP to HTTPS:** the droplet has nothing on port 80, so Cloudflare must do this redirect. If **Always Use HTTPS** is off, add a redirect rule for this hostname.

### 7. Supabase and Google sign-in

Signing in goes portal → Supabase → Google → Supabase → portal, and each hop only returns to addresses it was told about. Most sign-in problems are a missing address.

1. **Supabase → Authentication → URL Configuration → Redirect URLs** includes `https://portal.formulalsu.org/auth/callback**`. Keep the `**`: the portal adds `?next=...` to remember where you were headed. Leave the other team apps' entries, and the Site URL they share, alone.
2. **Supabase → Authentication → Sign In / Providers → Google** is on.
3. **Google Cloud → the OAuth client → Authorized redirect URIs** includes `https://<project ref>.supabase.co/auth/v1/callback`. That's Supabase's address, not the portal's.
4. **Google Cloud → OAuth consent screen** is published. In testing mode, only listed test users can sign in.
5. **Supabase → Authentication → Hooks → Custom Access Token** is set to `custom_access_token_hook`. Without it nobody has portal access.
6. **Supabase → Project Settings → JWT Keys** uses an asymmetric signing key. Otherwise the API answers 401 to everyone.

### 8. Check it for real

From your own computer:

- `https://portal.formulalsu.org/api/season/fetch` answers 401, and `http://portal.formulalsu.org` moves to `https`.
- `curl -k --connect-timeout 5 https://<droplet address>` times out. So do ports 3000 and 8080.
- Open a private window, go to `/members`, and sign in with Google. You should land on `/members` with real data. That one test covers the redirect, the cookie, the token and the database.
- An account without portal access is refused.
- Run `reboot` on the droplet, wait a minute, and load the portal again.

## Deploying a new version

If the release has new folders in `database/drizzle`, get approval and run the migrations first (see the main [README](../README.md#production)). Deploying never touches the database.

```sh
cd /opt/portal/deploy
git log -1 --oneline    # note this: it's what you'd roll back to
git switch main
git pull --ff-only
docker compose up -d --build
docker compose ps
```

Docker builds first and replaces the running apps only if the build works, so a failed build leaves the old version up. If a build is killed for lack of memory, run `docker compose build client`, then `docker compose build api`, then the `up` command again. Expect a few seconds of errors during the swap. Then run the checks from step 5.

Old builds pile up. If `df -h /` shows the disk filling, run `docker system prune`, which deletes only what's unused.

After changing a file in `/etc/portal`:

- `*.env`: `docker compose up -d`
- the certificate: `docker compose restart web`

## Rolling back

```sh
cd /opt/portal/deploy
git switch --detach <commit you noted>
docker compose up -d --build
```

This rolls back the code, not the database. If the bad release came with a migration, check that the older code works with the changed tables first. The next deploy's `git switch main` brings you back to normal.

## Reading logs

```sh
cd /opt/portal/deploy
docker compose logs -f --tail 100          # everything, live (Ctrl+C to stop)
docker compose logs --since 1h api         # one app: web, client or api
```

| What you see | Where to look |
| --- | --- |
| Cloudflare error 521 or 522 | Cloudflare can't connect. Is `web` up? Is the firewall letting Cloudflare in? |
| Cloudflare error 525 or 526 | The certificate is missing, expired, or for the wrong name. `logs web` |
| A plain 502 | Caddy is up but the app behind it isn't. `logs api` or `logs client` |
| "Sign-in isn't configured." | A name is missing from `client.env` |
| `api` keeps restarting | Usually a missing `SupabaseUrl`, or `SupabaseKey` isn't the secret key. The log says which |
| Signed in, but every `/api` call is 401 or 403 | 401: `SupabaseUrl` or the JWT keys. 403: no portal access, or the token hook is off |

## Keeping it patched

The versions are written in the Dockerfiles and `compose.yaml`, so they change only when someone changes them. When .NET, Bun or Caddy releases a security fix, raise the number in a pull request and deploy. .NET must stay at **10.0.16 or later** (CVE-2026-128145). To see what's running:

```sh
docker compose exec api dotnet --list-runtimes
```
