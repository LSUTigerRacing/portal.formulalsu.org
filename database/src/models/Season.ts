import { pgTable } from "drizzle-orm/pg-core";

/** A phase of the season, e.g. Design. Projects and milestones fall in the phase their date is in. */
export interface SeasonPhase {
    name: string;
    summary: string;
    /** ISO dates, inclusive. The API writes them with a midnight time part. */
    start: string;
    end: string;
}

/** A team-wide dated checkpoint, e.g. "Critical design review". */
export interface SeasonMilestone {
    title: string;
    /** ISO date. The API writes it with a midnight time part. */
    date: string;
    done: boolean;
}

/**
 * One row per season. The current season is the one with the latest competition date; older rows are the
 * archive. Phases and milestones live on the row as JSON, so an edit saves the whole season at once.
 * Leads and admins edit it on the roadmap page.
 */
export const Season = pgTable.withRLS("season", t => ({
    id: t.uuid().primaryKey().defaultRandom(),
    name: t.text().notNull(),
    competitionName: t.text().notNull(),
    competitionDate: t.date().notNull(),
    phases: t.jsonb().$type<SeasonPhase[]>().notNull().default([]),
    milestones: t.jsonb().$type<SeasonMilestone[]>().notNull().default([]),
    /** How the season ended, saved by rollover: roadmap projects, roster with roles, order totals. Null while current. */
    archive: t.jsonb(),

    createdAt: t.timestamp({ withTimezone: true }).notNull().defaultNow(),
    updatedAt: t.timestamp({ withTimezone: true }).notNull().defaultNow()
}));
