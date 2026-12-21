import { adminClient, isSuperadmin } from "$lib/server/supabase";
import { error, fail } from "@sveltejs/kit";

import type { TeamApp } from "../+layout.server.ts";
import type { Actions, PageServerLoad } from "./$types.js";

const LEVELS = ["member", "admin"];
const EMAIL = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

/** Every load and action re-checks the person asking. Hiding the page from the sidebar isn't enough. */
async function requireAdmin(locals: App.Locals): Promise<string> {
    if (!locals.supabase) error(503, "Sign-in isn't configured, so access can't be managed here.");
    if (!locals.member || !(await isSuperadmin(locals.member.email))) {
        error(403, "Only Superadmins can manage app access.");
    }
    return locals.member.email;
}

export const load = (async ({ locals }) => {
    await requireAdmin(locals);
    const db = adminClient();
    const [apps, rows] = await Promise.all([
        db.from("apps").select("key, name, url").order("key"),
        db.from("access").select("email, app, level").order("email")
    ]);
    if (apps.error || rows.error) error(500, "Couldn't load access. Try again in a moment.");

    const people = new Map<string, Record<string, string>>();
    for (const row of rows.data) people.set(row.email, { ...people.get(row.email), [row.app]: row.level });

    return {
        // The portal first, since everyone needs it to sign in here.
        apps: (apps.data as TeamApp[]).toSorted((a, b) => Number(b.key === "portal") - Number(a.key === "portal")),
        people: [...people].map(([email, access]) => ({ email, access }))
    };
}) satisfies PageServerLoad;

export const actions = {
    /** Set one person's level for one app. An empty level removes their access. */
    set: async ({ locals, request }) => {
        const editor = await requireAdmin(locals);
        const form = await request.formData();
        const email = String(form.get("email") ?? "")
            .trim()
            .toLowerCase();
        const app = String(form.get("app") ?? "");
        const level = String(form.get("level") ?? "");
        if (!EMAIL.test(email) || !app || (level && !LEVELS.includes(level))) {
            return fail(400, { message: "That change isn't valid." });
        }

        const db = adminClient();
        // The API keeps at least one Superadmin; refusing to cut off any Superadmin here keeps them able to sign in.
        if (app === "portal" && !level && (await isSuperadmin(email))) {
            return fail(400, { message: "That person is a Superadmin. Change their role on Members first." });
        }

        const { data: was } = await db.from("access").select("level").eq("email", email).eq("app", app).maybeSingle();
        const { error: failed } = level
            ? await db
                  .from("access")
                  .upsert({ email, app, level, granted_by: editor, granted_at: new Date().toISOString() })
            : await db.from("access").delete().eq("email", email).eq("app", app);
        if (failed) return fail(500, { message: "That change didn't save. Try again." });

        // Same audit log the API writes (`AuditService`). If this insert fails the change still stands.
        const { error: unlogged } = await db.from("audit_log").insert({
            actor: editor,
            action: "access.set",
            target: `access:${email}/${app}`,
            before: was ? { level: was.level } : null,
            after: level ? { level } : null
        });
        if (unlogged) console.error("Couldn't record access.set", unlogged);
        return { message: `Saved. ${email} sees the change the next time they sign in, or within an hour.` };
    }
} satisfies Actions;
