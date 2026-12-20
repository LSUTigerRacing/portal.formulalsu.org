import { sql } from "drizzle-orm";
import { check, pgPolicy, pgTable, primaryKey } from "drizzle-orm/pg-core";
import { supabaseAuthAdminRole } from "drizzle-orm/supabase";

/**
 * Shared sign-in and permissions for every TigerRacing app (see `database/sql/access.sql` for the token hook).
 * RLS is on with no policies for `anon`/`authenticated`: only the portal's server (secret key) reads or writes these.
 */

/** One row per team app. Drives the admin grid's columns and the dashboard's links. */
export const Apps = pgTable.withRLS("apps", t => ({
    /** The key each app looks for in the sign-in token's `access` claim, e.g. `slop`. */
    key: t.text().primaryKey(),
    name: t.text().notNull(),
    url: t.text().notNull()
}));

/** Who may use which app. No row means no access. */
export const Access = pgTable.withRLS(
    "access",
    t => ({
        email: t.text().notNull(),
        app: t
            .text()
            .notNull()
            .references(() => Apps.key, { onDelete: "cascade" }),
        /** Meaning is up to each app. The portal uses `member` and `admin`. */
        level: t.text().notNull().default("member"),
        granted_by: t.text().notNull(),
        granted_at: t.timestamp({ withTimezone: true }).notNull().defaultNow()
    }),
    t => [
        primaryKey({ columns: [t.email, t.app] }),
        check("access_email_lowercase", sql`${t.email} = lower(${t.email})`),
        // The token hook runs as supabase_auth_admin and reads every row.
        pgPolicy("auth_hook_reads", { for: "select", to: supabaseAuthAdminRole, using: sql`true` })
    ]
);
