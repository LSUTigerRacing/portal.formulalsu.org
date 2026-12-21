import type { TRAPI } from "@/common/typings/api.ts";

import { OrderStatus, Subsystem } from "@/common/config/enums.ts";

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

/** Finance is the Finance subsystem: they review orders and move them along. Matches IsFinance in OrderController. */
export const isFinance = (member: Pick<TRAPI.User, "subsystem">): boolean => member.subsystem === Subsystem.Finance;
