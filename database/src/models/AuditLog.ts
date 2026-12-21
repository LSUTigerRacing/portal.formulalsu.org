import { index, pgTable } from "drizzle-orm/pg-core";

/**
 * Who changed what, and when. One row per recorded change: order status changes and reviews, member record
 * changes, team-app access changes, and project deletions. Written by the API and by the portal's App access
 * page after the change succeeds. Rows are never updated or deleted.
 */
export const AuditLog = pgTable.withRLS(
    "audit_log",
    t => ({
        id: t.uuid().primaryKey().defaultRandom(),
        at: t.timestamp({ withTimezone: true }).notNull().defaultNow(),
        /** Sign-in email of whoever made the change. */
        actor: t.text().notNull(),
        /** What happened, e.g. `order.status`, `member.update`, `access.set`, `project.delete`. */
        action: t.text().notNull(),
        /** What it happened to, e.g. `order:<id>`, `member:<id>`, `access:<email>/<app>`. */
        target: t.text().notNull(),
        /** The record before the change (null when it's new). */
        before: t.jsonb(),
        /** The record after the change (null when it's deleted). */
        after: t.jsonb()
    }),
    t => [index().on(t.at), index().on(t.target)]
);
