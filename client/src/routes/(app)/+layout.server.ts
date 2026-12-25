import { adminClient } from "$lib/server/supabase";
import { redirect } from "@sveltejs/kit";

import type { LayoutServerLoad } from "./$types.js";

export interface TeamApp {
    key: string;
    name: string;
    url: string;
}

// Every page waits for this load, so keep the app list (the same for everyone) for a few minutes.
let cached: { apps: TeamApp[]; until: number } | undefined;

async function teamApps(): Promise<TeamApp[]> {
    if (cached && cached.until > Date.now()) return cached.apps;
    const { data } = await adminClient().from("apps").select("key, name, url").neq("key", "portal").order("name");
    // A failed read isn't kept, so the next page tries again.
    if (!data) return [];
    cached = { apps: data, until: Date.now() + 5 * 60_000 };
    return data;
}

/**
 * Guards every page in the (app) group. Reading `route.id` makes this rerun when the page changes, so a signed-out
 * person is caught on their next click. `url` is untracked: opening an order only changes `?id=`, and shouldn't
 * reload anything. The API checks every request itself; this only decides what pages show.
 */
export const load = (async ({ locals, route, url, untrack }) => {
    void route.id;
    // Local development without Supabase: no sign-in and sample data (the sample member is a Superadmin).
    if (!locals.supabase) return { member: null, apps: [] as TeamApp[] };

    const { member } = locals;
    if (!member?.access.portal) {
        redirect(303, `/login?next=${encodeURIComponent(untrack(() => url.pathname + url.search))}`);
    }

    // A link is a convenience, not a permission: each app checks access itself.
    return {
        member,
        apps: (await teamApps()).filter(app => app.key in member.access)
    };
}) satisfies LayoutServerLoad;
