import { dev } from "$app/environment";
import { nextOnRoadmap } from "$lib/config/season";
import { api } from "$lib/modules/API";
import { orSample, sampleMyTasks, sampleOrders, sampleProjects, sampleSeason } from "$lib/sample";

import type { PageLoad } from "./$types.js";

import { OrderStatus } from "@/common/config/enums.ts";

export const load = (async () => {
    const [orders, projects, season] = await Promise.all([
        orSample(api.fetchOrders(), sampleOrders),
        orSample(api.fetchProjects(), sampleProjects),
        orSample(api.fetchSeason(), sampleSeason)
    ]);

    return {
        // There's no "my tasks" endpoint yet, so tasks are sample data in development and absent in production.
        tasks: dev ? sampleMyTasks : null,
        toReview: orders.data.filter(order => order.status === OrderStatus.Pending),
        season: season.data,
        nextOnRoadmap: nextOnRoadmap(season.data, projects.data),
        sample: orders.sample || projects.sample || season.sample || dev
    };
}) satisfies PageLoad;
