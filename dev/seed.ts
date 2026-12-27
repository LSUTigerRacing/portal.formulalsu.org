import { sampleColumns, sampleOrders, sampleProjects, sampleUsers } from "$lib/sample";

import type { SQL } from "bun";

import { ProjectStatus } from "@/common/config/enums.ts";

const DAY = 86_400_000;
const daysAgo = (days: number): Date => new Date(Date.now() - days * DAY);
/** Sample IDs are short ("7"); the database wants UUIDs. */
const uuid = (id: string): string => `00000000-0000-4000-8000-${id.padStart(12, "0")}`;

/** Fills an empty local database with the people, projects, and orders from the client's sample data. */
export async function seed(sql: SQL): Promise<void> {
    await sql.begin(async tx => {
        await tx`insert into apps ${tx({ key: "portal", name: "Member portal", url: "http://127.0.0.1:3100" })}`;
        await tx`insert into "user" ${tx(
            sampleUsers.map(u => ({
                id: uuid(u.id),
                name: u.name,
                email: u.email,
                role: u.role,
                sid: u.sid,
                system: u.system,
                subsystem: u.subsystem,
                shirtSize: u.shirtSize,
                hazingStatus: u.hazingStatus,
                feeStatus: u.feeStatus,
                gradYear: u.gradYear,
                canCreateProjects: u.canCreateProjects,
                // Activity is worked out from dates, so set them from today for the marks to come out as in the sample data.
                createdAt: u.activity === "Active" ? daysAgo(0) : daysAgo(90),
                lastSeenAt: u.activity === "Inactive" ? u.lastSeenAt && daysAgo(80) : daysAgo(1)
            }))
        )}`;
        await tx`insert into access ${tx(sampleUsers.map(u => ({ email: u.email, app: "portal", granted_by: "seed" })))}`;

        for (const p of sampleProjects) {
            await tx`insert into project ${tx({
                id: p.id,
                title: p.title,
                subsystem: p.subsystem,
                priority: p.priority,
                status: p.status,
                onRoadmap: p.onRoadmap,
                authorId: p.users[0] ? uuid(p.users[0].id) : null,
                startDate: new Date(Date.parse(p.deadline) - 60 * DAY),
                deadline: p.deadline
            })}`;
            if (p.users.length) {
                await tx`insert into project_user ${tx(p.users.map(u => ({ projectId: p.id, userId: uuid(u.id) })))}`;
            }
            // Only the first sample project has tasks. The rest get the same columns, empty.
            for (const [position, column] of sampleColumns.entries()) {
                const [{ id: columnId }] =
                    await tx`insert into project_column ${tx({ projectId: p.id, title: column.title, color: column.color, position })} returning id`;
                const tasks = p.id === 1 ? column.tasks : [];
                for (const t of tasks) {
                    const [{ id: taskId }] = await tx`insert into project_task ${tx({
                        projectId: p.id,
                        columnId,
                        authorId: uuid("1"),
                        title: t.title,
                        priority: t.priority,
                        completed: t.completed,
                        deadline: t.deadline ?? null
                    })} returning id`;
                    if (t.assignees.length) {
                        await tx`insert into project_task_user ${tx(t.assignees.map(a => ({ taskId, userId: uuid(a.id) })))}`;
                    }
                }
                // Progress is finished tasks over all tasks, so a finished project needs one.
                if (p.status === ProjectStatus.Completed && position === sampleColumns.length - 1) {
                    await tx`insert into project_task ${tx({ projectId: p.id, columnId, title: "Build and check it", completed: true })}`;
                }
            }
        }
        await tx`select setval(pg_get_serial_sequence('project', 'id'), (select max(id) from project))`;

        // Oldest first: order numbers count orders by creation date.
        for (const [i, o] of sampleOrders.toReversed().entries()) {
            const [{ id: orderId }] = await tx`insert into "order" ${tx({
                requesterId: uuid(o.requesterId),
                name: o.name,
                subsystem: o.subsystem,
                status: o.status,
                deadline: o.deadline,
                notes: o.notes ?? null,
                createdAt: daysAgo(sampleOrders.length - i)
            })} returning id`;
            await tx`insert into order_item ${tx(o.items!.map(({ name, partNumber, supplier, url, quantity, price }) => ({ orderId, name, partNumber, supplier, url, quantity, price })))}`;
            if (o.reviews.length) {
                await tx`insert into order_review ${tx(o.reviews.map(r => ({ orderId, userId: uuid(r.userId), value: r.value })))}`;
            }
        }
    });
}
