import { api } from "$lib/modules/API";
import { canSeeRoster } from "$lib/permissions";
import { orSample, sampleUsers } from "$lib/sample";
import { error } from "@sveltejs/kit";

import type { PageLoad } from "./$types.js";

/** Admins see everyone, leads their area (the API filters the list). Others have no roster to see. */
export const load = (async ({ parent }) => {
    if (!canSeeRoster((await parent()).me)) error(403, "Only leads and admins can see the roster.");
    const users = await orSample(api.fetchUsers(), sampleUsers);
    return { users: users.data, sample: users.sample };
}) satisfies PageLoad;
