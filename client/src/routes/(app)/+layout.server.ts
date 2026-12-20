import { adminClient } from "$lib/server/supabase";
import { redirect } from "@sveltejs/kit";

import type { LayoutServerLoad } from "./$types.js";

export interface TeamApp {
    key: string;
    name: string;
    url: string;
}

/**
 * Guards every page in the (app) group. Reading `url` makes this rerun on each navigation, so a signed-out
 * person is caught on their next click. The API checks every request itself; this only decides what pages show.
 */
export const load = (async ({ locals, url }) => {
    // Local development without Supabase: no sign-in, sample data, and admin pages open for testing.
    if (!locals.supabase) return { member: null, apps: [] as TeamApp[], isAdmin: true };

    const { member } = locals;
    if (!member?.access.portal) redirect(303, `/login?next=${encodeURIComponent(url.pathname + url.search)}`);

    // A link is a convenience, not a permission: each app checks access itself.
    const { data } = await adminClient().from("apps").select("key, name, url").neq("key", "portal").order("name");
    return {
        member,
        apps: ((data ?? []) as TeamApp[]).filter(app => app.key in member.access),
        // From the sign-in token, so up to an hour stale. The API checks admin rights live on every change.
        isAdmin: member.access.portal === "admin"
    };
}) satisfies LayoutServerLoad;
