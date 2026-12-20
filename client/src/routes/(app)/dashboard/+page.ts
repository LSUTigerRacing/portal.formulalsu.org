import { dev } from "$app/environment";
import { api } from "$lib/modules/API";
import { orSample, sampleMyTasks, sampleOrders } from "$lib/sample";

import type { PageLoad } from "./$types.js";

import { OrderStatus } from "@/common/config/enums.ts";

export const load = (async () => {
    const orders = await orSample(api.fetchOrders(), sampleOrders);

    return {
        // There's no "my tasks" endpoint yet, so tasks are sample data in development and absent in production.
        tasks: dev ? sampleMyTasks : null,
        toReview: orders.data.filter(order => order.status === OrderStatus.Pending),
        sample: orders.sample || dev
    };
}) satisfies PageLoad;
