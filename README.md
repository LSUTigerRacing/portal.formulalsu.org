<div align="center">
    <img src="./client/src/lib/img/logos/logo.webp" alt="TigerRacing Logo" style="height: 200px;">
</div>
<hr />
<div align="center">
    <img src="https://img.shields.io/badge/bun%20-%23000000.svg?style=for-the-badge&logo=bun">
    <img src="https://img.shields.io/badge/typescript-%233178C6?style=for-the-badge&logo=typescript&logoColor=white">
    <img src="https://img.shields.io/badge/svelte-%23FF3E00?style=for-the-badge&logo=svelte&logoColor=white">
    <img src="https://img.shields.io/badge/tailwind-%2306B6D4?style=for-the-badge&logo=tailwindcss&logoColor=white">
    <img src="https://img.shields.io/badge/%2Enet-%23512BD4?style=for-the-badge&logo=dotnet&logoColor=white">
    <img src="https://img.shields.io/badge/postgresql-%234169E1?style=for-the-badge&logo=postgresql&logoColor=white">
    <img src="https://img.shields.io/badge/drizzle-%23C5F74F?style=for-the-badge&logo=drizzle&logoColor=black">
    <img src="https://img.shields.io/badge/vite-%23646CFF.svg?style=for-the-badge&logo=vite&logoColor=white">
</div>
<br />
<div align="center">
    Club administration and project management portal for LSU FSAE.
</div>
<br />

## Prerequisites
 * [bun](https://bun.sh)
 * [PostgreSQL](http://postgresql.org)
 * [.NET](https://dotnet.microsoft.com)

## Installation
In the root directory, run the following command to install npm packages for all directories and subdirectories.
```
bun i
```

Populate the contents of `database/.env` as appropriate (see `database/.env.example`).
```env
# Supabase Database URL
DATABASE_URL=""
```

Populate the contents of `api/TRFSAE.MemberPortal.API/.env` as appropriate. It is loaded on startup when running from that directory. `SupabaseKey` is the project's secret (service role) key: every table has row-level security on, so any other key reads nothing.
```env
SupabaseUrl=""
SupabaseKey=""
```

Populate `client/.env` (see `client/.env.example`) with the portal's Supabase project to turn on Google sign-in. Leave it out in local development to skip sign-in and use sample data. The portal's sign-in cookie is for the portal only, so other team apps on `formulalsu.org` never receive it. They can use the same Supabase project, and so the same accounts and access list, but each needs its own sign-in. `database/sql/access.sql` explains the one-time Supabase setup. The API checks sign-in tokens against the project's published keys, so the project must use asymmetric JWT signing keys (Supabase Dashboard → Project Settings → JWT Keys).

## Development
To run everything on your own computer with a practice database, start [Docker Desktop](https://www.docker.com/products/docker-desktop/) and run the following in the root directory. Then open `http://127.0.0.1:3100`.
```sh
bun dev:local
```
It ignores the `.env` files, so it never touches production. There's no sign-in: choose who you are with "View as" in the sidebar, and the API applies that member's permissions. Your changes are kept between runs; `bun dev:local --reset` starts over with fresh sample data. The `/access` page needs real sign-in, so it doesn't work here.

The commands below use the `.env` files instead. **If those hold the production settings, every save is real.**

To run the API, run the following command in `api/TRFSAE.MemberPortal.API/`. It listens on `http://localhost:5096`.
```sh
dotnet run
```

To run the client, run the following command in the `client` directory. It is served on `http://127.0.0.1:3000` and proxies `/api` requests to the API.
```sh
bun dev
```

## Production
The portal runs with Docker Compose on a server it shares with other team sites. [`deploy/README.md`](deploy/README.md) explains how the pieces fit together and how to set it up, deploy, roll back and read logs.

To build and start the client by hand, run the following in the `client` directory. It serves its own files compressed and cached.
`ORIGIN` is the portal's public address; without it, sign-in can redirect to the wrong place. `HOST` and `PORT` default to `0.0.0.0` and `3000`.
```sh
bun run build
ORIGIN=https://portal.formulalsu.org bun run ./build/index.js
```
The client doesn't forward `/api` in production (only the dev server does), so the web server in front has to send `/api` to the API.

To apply new database migrations, navigate to the `database` directory and run the following. See `database/README.md` for the one-time setup on an existing database.
```sh
bun db:migrate
```

Be careful if doing this on the production database! Read the migration SQL first.\
**Do NOT** run this on the production database without prior approval from [liangricky7](https://github.com/liangricky7) or [DamienVesper](https://github.com/DamienVesper).

## Contributing
Please follow the conventions found in `COMMIT_FORMAT.md`. Any changes must be made through a pull request.
History rewrites are permitted on all branches except `main`. Squash / rebase as necessary to maintain a clean PR.
