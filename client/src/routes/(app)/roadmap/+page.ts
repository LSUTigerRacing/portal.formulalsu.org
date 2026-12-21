import { api } from "$lib/modules/API";
import { orSample, sampleProjects } from "$lib/sample";

import type { PageLoad } from "./$types.js";

export const load = (async () => {
    const projects = await orSample(api.fetchProjects(), sampleProjects);
    return { projects: projects.data, sample: projects.sample };
}) satisfies PageLoad;
