import { api } from "$lib/modules/API";
import { orSample, sampleVisibleOrders } from "$lib/sample";
import { error } from "@sveltejs/kit";

import type { PageLoad } from "./$types.js";

/** Orders are v2. Set to true to open the page again; `v2 (orders)` marks everything else that's switched off. */
const ORDERS_OPEN: boolean = false;

export const load = (async () => {
    if (!ORDERS_OPEN) error(404, "Not Found");
    const orders = await orSample(api.fetchOrders(), sampleVisibleOrders);
    return { orders: orders.data, sample: orders.sample };
}) satisfies PageLoad;
