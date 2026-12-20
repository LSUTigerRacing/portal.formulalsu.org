import { api } from "$lib/modules/API";
import { orSample, sampleUsers } from "$lib/sample";

import type { PageLoad } from "./$types.js";

export const load = (async () => {
    const users = await orSample(api.fetchUsers(), sampleUsers);
    return { users: users.data, sample: users.sample };
}) satisfies PageLoad;
