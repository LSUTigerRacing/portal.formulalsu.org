# Running the portal in production

The portal runs on a DigitalOcean droplet (a rented Linux computer) at `https://portal.formulalsu.org`.

**The droplet is shared.** The team shop (`shop.formulalsu.org`) already runs there. Every step here adds something beside it, and none should stop, replace or reconfigure what's already running. If a step seems to need that, stop and ask whoever looks after it.

## How the pieces fit

```
browser
  │ https
Cloudflare             owns the domain's DNS
  │ https, port 443
droplet
  web server           picks a site by name, then an app by path
  ├─ other names ────▶ whatever was there before
  └─ portal.formulalsu.org
       ├─ /api/*   ──▶ 127.0.0.1:8302  api     .NET         ┐ Docker
       └─ the rest ──▶ 127.0.0.1:8301  client  SvelteKit    ┘ containers
                                          │
                                Supabase (sign-in and database, hosted by them)
```

**Why two apps?** The client sends pages to the browser and handles sign-in. The page then asks the API for data at `/api/...`, sending the person's sign-in token. The API checks that token on every request, so the API decides who can do what; the client only decides what to show.

**Why a web server in front?** Only one program can listen on port 443, but several sites and apps share this server. The web server takes every request and passes it on: first by the name in the address, then by the path. In development, Vite does the path part (`proxy` in `client/vite.config.ts`).

**Why can't anyone reach the apps directly?** `127.0.0.1` means "this computer". An app listening there can be reached by programs on the droplet, such as the web server, but not from the internet.

**Why Docker Compose?** One file describes both apps, and Docker restarts them after a crash or a reboot. Each app brings its own Bun or .NET, so nothing is installed that could clash with the other sites.

**Why build on your own computer?** Building takes far more memory and disk than running. Doing it on the droplet could slow down or crash the shop. So your computer builds, and the droplet only receives the result.

| File | What it does |
| --- | --- |
| `client.Dockerfile`, `api.Dockerfile` | How to turn the code into something runnable (an "image") |
| `send.sh` | Builds both images on your computer and copies them to the server |
| `guard.sh` | Deploys on the server, and undoes it if anything else there changed |
| `compose.yaml` | What runs on the server, on which ports, with which limits |
| `nginx.conf` | The portal's site, if the server already runs nginx |
| `Caddyfile` | The same, if the server has no web server |
| `../.dockerignore` | What to keep out of the images, above all `.env` files |

### Where settings live

These files exist only on the server. Git never sees them.

| Where | Names |
| --- | --- |
| `/etc/portal/api.env` | `SupabaseUrl`, `SupabaseKey` (the secret key) |
| `/etc/portal/client.env` | `PUBLIC_SUPABASE_URL`, `PUBLIC_SUPABASE_PUBLISHABLE_KEY`, `SUPABASE_SECRET_KEY` |
| `/etc/portal/certs/` | `origin.pem`, `origin.key` (the HTTPS certificate and its key) |
| `/opt/portal/deploy/.env` | `NEIGHBOR_URLS`, `VERSION` (written by `guard.sh`), and if needed `CLIENT_PORT`, `API_PORT`, `COMPOSE_PROFILES`. No secrets |

`ORIGIN` and `ASPNETCORE_ENVIRONMENT` are the same everywhere and not secret, so they're in `compose.yaml`. `ORIGIN` is the public address, used to build the link Google sends people back to. `ASPNETCORE_ENVIRONMENT=Production` turns off the API explorer.

Anything named `PUBLIC_` is sent to every visitor's browser. Never put a secret key in one.

## What keeps the portal and the shop apart

Two guards. The first is always on: the Linux kernel enforces it through the limits in `compose.yaml`.

| If the portal... | then |
| --- | --- |
| uses too much memory | at 384 MB per app, the kernel stops that app's process and Docker restarts it |
| is running when the whole server is out of memory | the kernel stops the portal first (`oom_score_adj`) |
| uses too much CPU | it's capped, and the shop goes first when both want it |
| starts endless processes, or fills the disk | it can't: there's a process limit, and it can't write to the disk |
| is broken into | the attacker has no extra rights and is inside a container without the shop's files |

The second is `guard.sh`, which does every deploy and rollback. Before starting, it refuses if a port belongs to another program, if memory or disk is short, or if the shop is already down. Then it notes every other open port, every other container and whether the shop answers. If any of those changed after the deploy, or the portal doesn't work, it puts the old version back.

The other way round, the shop has its own 512 MB limit, set by whoever runs it.

**What this can't stop:**

- Anyone signed in as `root`, or able to run `docker`, can change or delete anything. Use `guard.sh`, not `docker compose up`.
- Both share one computer. If the droplet, Docker or nginx goes down, both go down.
- They share a sign-in cookie. The portal sets it for all of `.formulalsu.org`, so that one sign-in works in every team app. That means the browser also sends it to the shop, and code on the shop's pages could read it.

Separate droplets would fix the first two. Only changing the cookie fixes the third.

## First setup

Do these in order. Commands run on the droplet as `root` unless it says otherwise. Visitors see nothing until step 7.

### 1. Look before touching anything

On 2026-12-27 the droplet had Ubuntu 24.04, 1 CPU, 2 GB of memory (1.3 GB available) and 43 GB of free disk. nginx had ports 80 and 443, and the shop ran in a container on `127.0.0.1:3000`. Docker was installed, but not Docker Compose. Check that this is still true. These commands only read:

```sh
ss -tlnp                       # what's listening, and which program
docker ps
free -h                        # look at "available"
df -h /                        # look at "Avail"
```

Write down:

- **Who has port 443?** That decides step 6. `docker-proxy` means it's a web server inside a container.
- **Are 8301 and 8302 free?** If not, pick two other ports and use them everywhere below.
- **Is there room?** The portal normally uses about 200 MB of memory, and is stopped from passing 384 MB for each app. Have at least 1 GB available and 3 GB of free disk. If there's less, get a bigger droplet or a separate one rather than squeezing the shop.
- **What does the shop look like?** Open it now, so you know what "still working" looks like. Check it again after steps 2, 6 and 7.

Take a droplet snapshot in DigitalOcean (**Backups & Snapshots**) before continuing. It's the way back if something goes badly wrong.

### 2. Docker

Docker is there already. Don't reinstall or upgrade it: that restarts every container, including the shop. Only Compose is missing. Look at what installing it would do first:

```sh
apt-get install -s docker-compose-v2    # -s only simulates
```

It should say `0 upgraded, 1 newly installed`. If it wants to upgrade or remove anything, stop. Otherwise:

```sh
apt-get install docker-compose-v2
```

`systemctl is-enabled docker` should say `enabled`. That's what brings the portal back after a reboot.

### 3. Code and settings

```sh
git clone https://github.com/LSUTigerRacing/portal.formulalsu.org.git /opt/portal
umask 077
mkdir -p /etc/portal/certs
nano /etc/portal/api.env
nano /etc/portal/client.env
```

Write one `NAME=value` per line, using the names in the table above. The values are in Supabase under **Project Settings → API Keys**. `umask 077` makes new files readable by `root` only.

Don't run `docker compose config` while sharing your screen or pasting output: it prints every value.

### 4. Certificate

Cloudflare and the droplet need HTTPS between them too. Cloudflare issues a free certificate for exactly that.

1. In Cloudflare, go to **SSL/TLS → Origin Server → Create Certificate** and make one for `portal.formulalsu.org`. The key is shown only once, so keep the page open.
2. Paste each part into its file:

   ```sh
   nano /etc/portal/certs/origin.pem
   nano /etc/portal/certs/origin.key
   ```

Write down when it expires: Cloudflare doesn't send reminders.

### 5. Send the apps and start them

**On your own computer**, with Docker Desktop running and the latest `main` checked out:

```sh
deploy/send.sh root@<droplet address>
```

It ends by printing a version. **On the droplet**, create `/opt/portal/deploy/.env` with the sites that must keep working, separated by spaces:

```sh
NEIGHBOR_URLS="https://shop.formulalsu.org/"
# Only if 8301 or 8302 is taken:
# CLIENT_PORT=8301
# API_PORT=8302
```

Then look, and deploy:

```sh
cd /opt/portal/deploy
./guard.sh              # only looks, and lists what it will protect
./guard.sh <version>
```

It ends with `Deployed`, or says why it refused or undid it. If the portal isn't answering, [read its logs](#reading-logs).

### 6. Add the portal to the web server

Use the one that matches what you found on port 443.

#### nginx

Back up, add the portal's own file, and test before loading it:

```sh
cp -a /etc/nginx "/root/nginx-backup-$(date +%F-%H%M)"
cp /opt/portal/deploy/nginx.conf /etc/nginx/sites-available/portal.formulalsu.org
# If you changed the ports, change them in that copy too.
ln -s /etc/nginx/sites-available/portal.formulalsu.org /etc/nginx/sites-enabled/zz-portal.formulalsu.org
nginx -t && systemctl reload nginx
```

- `&&` means the reload only happens if the test passes. A reload keeps current visitors connected; don't use `restart`.
- The `zz-` matters. When a request matches no site, nginx uses the first one it read, in alphabetical order. Going last means that doesn't become the portal.
- No `sites-enabled` folder? Copy the file to `/etc/nginx/conf.d/zz-portal.conf` instead.

To undo it: `rm /etc/nginx/sites-enabled/zz-portal.formulalsu.org && nginx -t && systemctl reload nginx`.

#### Caddy

Back up `/etc/caddy/Caddyfile`, then add this to the end:

```
portal.formulalsu.org {
	tls /etc/portal/certs/origin.pem /etc/portal/certs/origin.key
	handle /api/* {
		reverse_proxy 127.0.0.1:8302
	}
	handle {
		reverse_proxy 127.0.0.1:8301
	}
}
```

Caddy runs as its own user, so let it read the certificate, then test and load:

```sh
chgrp caddy /etc/portal /etc/portal/certs /etc/portal/certs/*
chmod 750 /etc/portal /etc/portal/certs
chmod 640 /etc/portal/certs/*
sudo -u caddy caddy validate --config /etc/caddy/Caddyfile && systemctl reload caddy
```

To undo it, remove that block, then validate and reload again.

#### Nothing is on port 443

Use the portal's own Caddy. Add `COMPOSE_PROFILES=web` to `/opt/portal/deploy/.env` and run `./guard.sh <version>` again. This takes port 443, so any site added to this server later has to go through it.

#### Anything else

For Apache, the portal needs its own `VirtualHost` with the same two rules: `/api/` to port 8302, the rest to 8301, with the original `Host` kept.

If the web server is **inside a container**, `127.0.0.1` means that container, so it can't see the portal's ports. It has to join the portal's network (`portal_default`) and use `api:8080` and `client:3000`. That's a change to someone else's setup, so agree on it with them first.

#### Check

These ask the droplet directly, before Cloudflare is involved. `-k` skips the certificate check, since only Cloudflare trusts this one.

```sh
check() { curl -sk -o /dev/null -w "$1 %{http_code}\n" --resolve portal.formulalsu.org:443:127.0.0.1 "https://portal.formulalsu.org$1"; }
check /login               # 200: the client answers
check /api/season/fetch    # 401: the API answers, and refuses anyone not signed in
check /scalar              # 404: the API explorer is off
```

### 7. Point the domain at it

On 2026-12-26 this address redirected to `app.formulalsu.org`. Find that redirect in Cloudflare (**Rules**, or a DNS record pointing at another host) and note it down before removing it, so you can put it back.

1. **Firewall:** see whether the droplet has one in DigitalOcean (**Networking → Firewalls**). If it does, it must allow port 443 in. Don't add or tighten one just for the portal: it applies to the whole droplet and could cut off the shop. The portal's app ports are closed either way.
2. **DNS:** an `A` record named `portal` with the droplet's address, **Proxied** (orange cloud).
3. **Encryption mode:** Full (strict), so Cloudflare checks the certificate from step 4. The main SSL/TLS setting covers every `formulalsu.org` site, so set it for this one only: **Rules → Configuration Rules**, hostname equals `portal.formulalsu.org`, SSL → Full (strict).
4. **HTTP to HTTPS:** add a redirect rule for this hostname in Cloudflare, unless **Always Use HTTPS** is already on.

### 8. Supabase and Google sign-in

Signing in goes portal → Supabase → Google → Supabase → portal, and each hop only returns to addresses it was told about. Most sign-in problems are a missing address.

1. **Supabase → Authentication → URL Configuration → Redirect URLs** includes `https://portal.formulalsu.org/auth/callback**`. Keep the `**`: the portal adds `?next=...` to remember where you were headed. Leave the other team apps' entries, and the Site URL they share, alone.
2. **Supabase → Authentication → Sign In / Providers → Google** is on.
3. **Google Cloud → the OAuth client → Authorized redirect URIs** includes `https://<project ref>.supabase.co/auth/v1/callback`. That's Supabase's address, not the portal's.
4. **Google Cloud → OAuth consent screen** is published. In testing mode, only listed test users can sign in.
5. **Supabase → Authentication → Hooks → Custom Access Token** is set to `custom_access_token_hook`. Without it nobody has portal access.
6. **Supabase → Project Settings → JWT Keys** uses an asymmetric signing key. Otherwise the API answers 401 to everyone.

### 9. Check it for real

From your own computer:

- `https://portal.formulalsu.org/api/season/fetch` answers 401, and `http://portal.formulalsu.org` moves to `https`.
- `curl --connect-timeout 5 http://<droplet address>:8301` fails to connect. So does 8302.
- Open a private window, go to `/members`, and sign in with Google. You should land on `/members` with real data. That one test covers the redirect, the cookie, the token and the database.
- An account without portal access is refused.
- The shop works as it did in step 1.

The next time the droplet is rebooted, check that the portal came back. Don't reboot it just to test this without agreeing on a time: it takes the shop down too.

## Deploying a new version

If the release has new folders in `database/drizzle`, get approval and run the migrations first (see the main [README](../README.md#production)). Deploying never touches the database.

1. **On your computer:** `git switch main && git pull`, then `deploy/send.sh root@<droplet address>`. The portal keeps running the old version meanwhile.
2. **On the droplet:**

   ```sh
   cd /opt/portal/deploy
   git pull --ff-only   # for changes to compose.yaml
   ./guard.sh <version>
   ```

3. Run the checks from step 6. Expect a few seconds of errors during the swap.

If `nginx.conf` or `Caddyfile` changed, repeat the backup, copy, test and reload from step 6. For the portal's own Caddy, run `docker compose up -d --force-recreate web`.

After changing `api.env` or `client.env`, run `./guard.sh` with the version that's already running (`grep VERSION .env`). After replacing the certificate, reload the web server.

**Cleaning up:** each version takes up to about 700 MB. List them with `docker image ls 'portal-*'` and remove old ones by name: `docker image rm portal-client:<old> portal-api:<old>`. Keep the previous version. Don't use `docker system prune` here: it also deletes other people's stopped containers.

## Rolling back

The previous version is still on the droplet, so this takes seconds:

```sh
cd /opt/portal/deploy
docker image ls portal-api    # the versions you can go back to
./guard.sh <older version>
```

If a deploy fails, `guard.sh` does this by itself. If `compose.yaml` changed too, run `git switch --detach <that version>` first, and `git switch main` before the next deploy.

This rolls back the code, not the database. If the bad release came with a migration, check that the older code works with the changed tables first.

To take the portal off the server entirely, undo step 6 and run `docker compose down`. That stops the portal's containers and nothing else.

## Reading logs

```sh
cd /opt/portal/deploy
docker compose logs -f --tail 100          # everything, live (Ctrl+C to stop)
docker compose logs --since 1h api         # one app: client or api (or web, if you use the portal's own Caddy)
```

The existing web server keeps its own logs, usually in `/var/log/nginx` or `journalctl -u caddy`.

| What you see | Where to look |
| --- | --- |
| Cloudflare error 521 or 522 | Cloudflare can't connect. Is the web server up? Does the firewall allow 443? |
| Cloudflare error 525 or 526 | The certificate is missing, expired, or for the wrong name |
| A plain 502 | The web server is up but the app behind it isn't. Do the ports match `.env`? Then `docker compose logs` |
| "Sign-in isn't configured." | A name is missing from `client.env` |
| `api` keeps restarting | Usually a missing `SupabaseUrl`, or `SupabaseKey` isn't the secret key. The log says which |
| Signed in, but every `/api` call is 401 or 403 | 401: `SupabaseUrl` or the JWT keys. 403: no portal access, or the token hook is off |

## Keeping it patched

The versions of .NET, Bun and the portal's own Caddy are written in the Dockerfiles and `compose.yaml`, so they change only when someone changes them. When .NET, Bun or Caddy releases a security fix, raise the number in a pull request and deploy. .NET must stay at **10.0.16 or later** (CVE-2026-128145). To see what's running:

```sh
cd /opt/portal/deploy
docker compose exec api dotnet --list-runtimes
```
