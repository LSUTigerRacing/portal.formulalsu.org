import { adminClient, isPortalAdmin } from "$lib/server/supabase";
import { error, fail } from "@sveltejs/kit";

import type { TeamApp } from "../+layout.server.ts";
import type { Actions, PageServerLoad } from "./$types.js";

const LEVELS = ["member", "admin"];
const EMAIL = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

/** Every load and action re-checks the person asking. Hiding the page from the sidebar isn't enough. */
async function requireAdmin(locals: App.Locals): Promise<string> {
    if (!locals.supabase) error(503, "Sign-in isn't configured, so access can't be managed here.");
    if (!locals.member || !(await isPortalAdmin(locals.member.email))) {
        error(403, "Only portal admins can manage access.");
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
        if (app === "portal" && level !== "admin") {
            // ponytail: check-then-write, so two admins demoting each other at the same instant could both succeed.
            const { data: admins } = await db.from("access").select("email").eq("app", "portal").eq("level", "admin");
            if (admins?.length === 1 && admins[0]!.email === email) {
                return fail(400, {
                    message: "There has to be at least one portal admin. Make someone else an admin first."
                });
            }
        }

        const { error: failed } = level
            ? await db
                  .from("access")
                  .upsert({ email, app, level, granted_by: editor, granted_at: new Date().toISOString() })
            : await db.from("access").delete().eq("email", email).eq("app", app);
        if (failed) return fail(500, { message: "That change didn't save. Try again." });
        return { message: `Saved. ${email} sees the change the next time they sign in, or within an hour.` };
    },

    /** Add someone by their Google address. They start as a portal member; pick other apps in the table. */
    add: async ({ locals, request }) => {
        const editor = await requireAdmin(locals);
        const email = String((await request.formData()).get("email") ?? "")
            .trim()
            .toLowerCase();
        if (!EMAIL.test(email)) return fail(400, { message: "Enter the Google email address they sign in with." });

        const { error: failed } = await adminClient()
            .from("access")
            .upsert({ email, app: "portal", level: "member", granted_by: editor }, { ignoreDuplicates: true });
        if (failed) return fail(500, { message: "Couldn't add them. Try again." });
        return { message: `Added ${email}. They can sign in now.` };
    }
} satisfies Actions;
