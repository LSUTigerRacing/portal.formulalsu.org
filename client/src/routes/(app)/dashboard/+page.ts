import { nextOnRoadmap } from "$lib/config/season";
import { api } from "$lib/modules/API";
import { orSample, sampleMyTasks, sampleProjects, sampleSeason } from "$lib/sample";

import type { PageLoad } from "./$types.js";

// v2 (orders): uncomment the orders lines here, and import sampleVisibleOrders above.
// import { OrderStatus } from "@/common/config/enums.ts";

export const load = (async () => {
    const [tasks, /* orders, */ projects, season] = await Promise.all([
        orSample(api.fetchMyTasks(), sampleMyTasks),
        // orSample(api.fetchOrders(), sampleVisibleOrders),
        orSample(api.fetchProjects(), sampleProjects),
        orSample(api.fetchSeason(), sampleSeason)
    ]);

    return {
        tasks: tasks.data,
        // toReview: orders.data.filter(order => order.status === OrderStatus.Pending),
        season: season.data,
        nextOnRoadmap: nextOnRoadmap(season.data, projects.data),
        sample: tasks.sample || /* orders.sample || */ projects.sample || season.sample
    };
}) satisfies PageLoad;
