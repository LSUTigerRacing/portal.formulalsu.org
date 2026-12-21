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

## One-time: adopting migrations on an existing database

Production was built with `drizzle-kit push`, so it already has the tables `20261220224153_baseline` creates. Before the first `bun db:migrate`:

1. Make sure production matches the baseline. `bunx --bun drizzle-kit pull --config src/drizzle.config.ts --out /tmp/prod` and compare, or check that the last `push` was from this schema. Older constraint names (`_fk`, `_pk`, `_unique`) are fine: `adopt_constraint_names` renames them.
2. Record the baseline as applied, so `migrate` skips it:

```sql
create schema if not exists drizzle;
create table if not exists drizzle.__drizzle_migrations (
  id serial primary key, hash text not null, created_at bigint, name text, applied_at timestamptz default now()
);
insert into drizzle.__drizzle_migrations (hash, created_at, name) values
  ('6d9b9730abf41f3f8bf1eb1cece152946bc8d33fc67ac8e5512e7ce22f8dd184', 1797806513000, '20261220224153_baseline');
```

3. Look for rows the new checks reject. If any exist, `db:migrate` fails and changes nothing until they're fixed:

```sql
select * from order_item where quantity <= 0 or price < 0;
select * from project where deadline < "startDate";
```

4. Run `bun db:migrate`. It applies everything after the baseline.
