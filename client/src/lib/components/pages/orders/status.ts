import { isFinance } from "$lib/permissions";

import type { TRAPI } from "@/common/typings/api.ts";

import { OrderStatus } from "@/common/config/enums.ts";

/**
 * How each order status reads to people. Colours follow racing flags; the label always carries the meaning too.
 * The order of this list is the order's lifecycle (Denied is a dead end, shown separately).
 */
export const orderStatus: Record<OrderStatus, { label: string; tone: string }> = {
    [OrderStatus.Pending]: { label: "In review", tone: "bg-caution-soft text-caution" },
    [OrderStatus.Approved]: { label: "Approved", tone: "bg-go-soft text-go" },
    [OrderStatus.Delivering]: { label: "Ordered", tone: "bg-accent text-accent-foreground" },
    [OrderStatus.Delivered]: { label: "Ready for pickup", tone: "bg-accent text-accent-foreground" },
    [OrderStatus.Claimed]: { label: "Picked up", tone: "bg-muted text-muted-foreground" },
    [OrderStatus.Denied]: { label: "Denied", tone: "bg-stop-soft text-destructive" }
};

export const lifecycle = [
    OrderStatus.Pending,
    OrderStatus.Approved,
    OrderStatus.Delivering,
    OrderStatus.Delivered,
    OrderStatus.Claimed
];

/** An order needs this many approvals; one denial stops it. */
export const REQUIRED_APPROVALS = 3;

/** Where `me` stands on an order: they reviewed it, or it needs their review (the API's rule: finance, not their own). */
export function myReview(
    me: TRAPI.User,
    order: Pick<TRAPI.Order, "requesterId" | "status" | "reviews">
): "needed" | "approved" | "denied" | undefined {
    const review = order.reviews.find(r => r.userId === me.id);
    if (review) return review.value ? "approved" : "denied";
    return order.status === OrderStatus.Pending && isFinance(me) && order.requesterId !== me.id ? "needed" : undefined;
}
