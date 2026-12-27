import { api } from "$lib/modules/API";
import { orSample, sampleRoster } from "$lib/sample";
import { error } from "@sveltejs/kit";

import type { PageLoad } from "./$types.js";

/** Admins only. The roster is loaded to show who in the file is already a member. */
export const load = (async ({ parent }) => {
    if (!(await parent()).isAdmin) error(403, "Only admins can import members.");
    const users = await orSample(api.fetchUsers(), sampleRoster);
    return { users: users.data, sample: users.sample };
}) satisfies PageLoad;
