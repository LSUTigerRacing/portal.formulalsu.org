import { api } from "$lib/modules/API";
import { orSample, sampleProjects, sampleSeason } from "$lib/sample";

import type { PageLoad } from "./$types.js";

export const load = (async () => {
    const [projects, season] = await Promise.all([
        orSample(api.fetchProjects(), sampleProjects),
        orSample(api.fetchSeason(), sampleSeason)
    ]);
    return { projects: projects.data, season: season.data, sample: projects.sample || season.sample };
}) satisfies PageLoad;
