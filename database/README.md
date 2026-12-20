# Database

Drizzle ORM schema for the TigerRacing Member Portal's Postgres (Supabase) database.

```
database/
├─ src/
│  ├─ drizzle.config.ts   # drizzle-kit config (reads DATABASE_URL)
│  └─ models/             # Table, enum, and relation definitions
├─ sql/                   # Run by hand in the Supabase SQL editor: sign-in token hook and its seed
└─ .env.example           # Copy to .env and set DATABASE_URL
```

## Workflow

1. Edit the schema in `src/models/`.
2. Typecheck with `bun typecheck`.
3. Open a PR. Migrations are generated in CI (`bun run build && bun db:generate`).

**Do NOT** run `bun db:push` against the production database without prior approval. See the root `README.md`.
