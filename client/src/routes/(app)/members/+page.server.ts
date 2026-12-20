import { error } from "@sveltejs/kit";

import type { PageServerLoad } from "./$types.js";

/** Members is admin-only. Hiding it from the sidebar isn't enough, and the API refuses non-admin changes too. */
export const load = (async ({ parent }) => {
    const { isAdmin } = await parent();
    if (!isAdmin) error(403, "Only portal admins can manage members.");
}) satisfies PageServerLoad;
