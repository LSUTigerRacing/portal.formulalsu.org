import { api } from "$lib/modules/API";
import { orSample, sampleVisibleOrders } from "$lib/sample";

import type { PageLoad } from "./$types.js";

export const load = (async () => {
    const orders = await orSample(api.fetchOrders(), sampleVisibleOrders);
    return { orders: orders.data, sample: orders.sample };
}) satisfies PageLoad;
