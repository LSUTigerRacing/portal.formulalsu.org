# Database

Drizzle ORM schema for the TigerRacing Member Portal's Postgres (Supabase) database.

```
database/
├─ src/
│  ├─ drizzle.config.ts   # drizzle-kit config (reads DATABASE_URL)
│  └─ models/             # Table, enum, and relation definitions
├─ drizzle/               # Migrations, one folder each. Generated, committed, never edited after merge
├─ sql/                   # Run by hand in the Supabase SQL editor: sign-in token hook and its seed
└─ .env.example           # Copy to .env and set DATABASE_URL
```

## Workflow

1. Edit the schema in `src/models/`.
2. Run `bun db:generate` and commit the new folder in `drizzle/` with the schema change. CI fails if they don't match.
3. For anything Drizzle can't describe (triggers, functions), run `bun db:generate --custom --name <what>` and write the SQL yourself.
4. Open a PR. After merge, a maintainer runs `bun db:migrate` against production. It runs only the migrations the database hasn't seen yet, all in one transaction.

The `db:push` script was removed on purpose. Don't run `drizzle-kit push` against production: it changes the database without keeping a record, so the next person can't tell what's live.

## Row-level security

Every table has RLS on with no policies for `anon` or `authenticated`. The browser holds the publishable key, and Supabase serves every `public` table over its REST API, so without RLS that key alone could read and edit every table. Only server-side code with the secret key (the API, the portal's server) can reach the data, and that key skips RLS.

The API's `SupabaseKey` must therefore be the **secret** (service role) key.

## Setting up a database

Production was rebuilt from these migrations on 2026-12-26, starting with `20261220224153_baseline`. `drizzle.__drizzle_migrations` records what has run, so there's no baseline to record by hand: new migrations only need `bun db:migrate`.

For a new, empty Supabase project:

1. Set `DATABASE_URL` in `.env` and run `bun db:migrate`. It creates everything, including the 2026–27 season.
2. Run `sql/access.sql` in the Supabase SQL editor, then turn on the hook it installs (Authentication → Hooks → Custom Access Token).
3. Add the first person by hand: the `apps` and `access` rows in `sql/seed-access.sql`, and a `user` row with the role `Superadmin`. They can add everyone else on `/members`.
