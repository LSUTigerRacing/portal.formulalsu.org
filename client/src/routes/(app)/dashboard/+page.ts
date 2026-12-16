import { api } from "$lib/modules/API";
import { orSample, sampleMyTasks, sampleOrders } from "$lib/sample";

import type { PageLoad } from "./$types.js";

import { OrderStatus } from "@/common/config/enums.ts";

export const load = (async () => {
    const orders = await orSample(api.fetchOrders(), sampleOrders);

    return {
        // There's no "my tasks" endpoint yet (the dashboard route is unimplemented), so tasks are always sample data.
        tasks: sampleMyTasks,
        toReview: orders.data.filter(order => order.status === OrderStatus.Pending),
        sample: true
    };
}) satisfies PageLoad;
