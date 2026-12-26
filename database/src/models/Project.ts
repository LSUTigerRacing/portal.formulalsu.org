import { sql } from "drizzle-orm";
import { check, index, pgTable, primaryKey } from "drizzle-orm/pg-core";

import { projectPriority, projectStatus, subsystems, projectTaskPriority } from "./_enums.ts";
import { User } from "./User.ts";

import { ProjectStatus, ProjectTaskPriority } from "@/common/config/enums.ts";

export const Project = pgTable.withRLS(
    "project",
    t => ({
        id: t.serial().primaryKey(),
        /** Null once the creator is removed from the team: their work stays. */
        authorId: t.uuid().references(() => User.id, { onDelete: "set null" }),

        title: t.text().notNull().default("Untitled"),
        description: t.text(),
        subsystem: subsystems().notNull(),
        priority: projectPriority().notNull(),
        status: projectStatus().notNull().default(ProjectStatus.Draft),
        /** Whether the project shows on the season roadmap. The creator unticks it for projects that aren't about the car. */
        onRoadmap: t.boolean().notNull().default(true),

        startDate: t.timestamp({ withTimezone: true }).notNull(),
        deadline: t.timestamp({ withTimezone: true }).notNull(),

        createdAt: t.timestamp({ withTimezone: true }).notNull().defaultNow(),
        updatedAt: t.timestamp({ withTimezone: true }).notNull().defaultNow()
    }),
    t => [index().on(t.authorId), check("project_deadline_after_start", sql`${t.deadline} >= ${t.startDate}`)]
);

export const ProjectColumn = pgTable.withRLS(
    "project_column",
    t => ({
        id: t.uuid().primaryKey().defaultRandom(),
        projectId: t
            .integer()
            .notNull()
            .references(() => Project.id, { onDelete: "cascade" }),
        title: t.text().notNull().default("Untitled"),
        color: t.integer().notNull().default(0),
        /** Left-to-right order on the board. The last column is "done": marking a task done moves it there. */
        position: t.integer().notNull().default(0)
    }),
    t => [index().on(t.projectId)]
);

export const ProjectTask = pgTable.withRLS(
    "project_task",
    t => ({
        id: t.uuid().primaryKey().defaultRandom(),
        projectId: t
            .integer()
            .notNull()
            .references(() => Project.id, { onDelete: "cascade" }),
        columnId: t
            .uuid()
            .notNull()
            .references(() => ProjectColumn.id, { onDelete: "cascade" }),
        /** Null once the creator is removed from the team: their work stays. */
        authorId: t.uuid().references(() => User.id, { onDelete: "set null" }),

        title: t.text().notNull().default("Untitled"),
        description: t.text(),
        priority: projectTaskPriority().notNull().default(ProjectTaskPriority.Medium),
        completed: t.boolean().notNull().default(false),
        deadline: t.timestamp({ withTimezone: true }),

        createdAt: t.timestamp({ withTimezone: true }).notNull().defaultNow(),
        updatedAt: t.timestamp({ withTimezone: true }).notNull().defaultNow()
    }),
    t => [index().on(t.projectId), index().on(t.columnId), index().on(t.authorId)]
);

export const ProjectUser = pgTable.withRLS(
    "project_user",
    t => ({
        projectId: t
            .integer()
            .notNull()
            .references(() => Project.id, { onDelete: "cascade" }),
        userId: t
            .uuid()
            .notNull()
            .references(() => User.id, { onDelete: "cascade" })
    }),
    t => [primaryKey({ columns: [t.projectId, t.userId] }), index().on(t.userId)]
);

export const ProjectTaskUser = pgTable.withRLS(
    "project_task_user",
    t => ({
        taskId: t
            .uuid()
            .notNull()
            .references(() => ProjectTask.id, { onDelete: "cascade" }),
        userId: t
            .uuid()
            .notNull()
            .references(() => User.id, { onDelete: "cascade" })
    }),
    t => [primaryKey({ columns: [t.taskId, t.userId] }), index().on(t.userId)]
);
