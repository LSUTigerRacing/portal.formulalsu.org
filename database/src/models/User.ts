import { pgTable } from "drizzle-orm/pg-core";

import { roles, shirtSizes, subsystems, systems } from "./_enums.ts";

import { Role } from "@/common/config/enums.ts";

export const User = pgTable.withRLS("user", t => ({
    id: t.uuid().primaryKey().defaultRandom(),
    name: t.text().notNull(),
    email: t.text().unique().notNull(),
    role: roles().notNull().default(Role.Member),

    /**
     * This is the student's 89 number.
     */
    sid: t.integer().notNull(),
    /**
     * Null until an admin places them: people imported from the interest form haven't picked one.
     */
    system: systems(),
    subsystem: subsystems(),

    shirtSize: shirtSizes(),
    hazingStatus: t.boolean().notNull().default(false),
    feeStatus: t.boolean().notNull().default(false),
    gradYear: t.integer().notNull(),
    /**
     * Lets a Member create projects. Leads and admins can by role; admins grant this to senior members.
     */
    canCreateProjects: t.boolean().notNull().default(false),
    /**
     * Set when season rollover archives a graduate, or when someone who has filed orders is removed. Archived members
     * keep their record and the role they held, but leave the roster and lose team-app access (graduates keep the wiki).
     */
    archivedAt: t.timestamp({ withTimezone: true }),

    /**
     * Last time they opened the portal, to within a day. Null if they never have.
     */
    lastSeenAt: t.timestamp({ withTimezone: true }),
    /**
     * Last time they changed a project, task, order, or the season. Null if they never have.
     */
    lastContributedAt: t.timestamp({ withTimezone: true }),
    /**
     * When an admin last chose to keep them after reviewing their activity, or restored them. Pauses the activity marks.
     */
    keptAt: t.timestamp({ withTimezone: true }),

    createdAt: t.timestamp({ withTimezone: true }).notNull().defaultNow(),
    updatedAt: t.timestamp({ withTimezone: true }).notNull().defaultNow()
}));
