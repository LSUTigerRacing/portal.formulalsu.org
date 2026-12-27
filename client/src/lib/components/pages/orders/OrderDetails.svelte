<script lang="ts">
    import { page } from "$app/state";
    import Check from "@lucide/svelte/icons/check";
    import ExternalLink from "@lucide/svelte/icons/external-link";

    import {
        AlertDialog,
        AlertDialogAction,
        AlertDialogCancel,
        AlertDialogContent,
        AlertDialogDescription,
        AlertDialogFooter,
        AlertDialogHeader,
        AlertDialogTitle
    } from "$lib/components/ui/alert-dialog";
    import { Button } from "$lib/components/ui/button";
    import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "$lib/components/ui/dialog";

    import { api } from "$lib/modules/API";
    import { orSample, sampleOrders } from "$lib/sample";
    import { formatDate, formatMoney } from "$lib/utils";

    import OrderStatusBadge from "./OrderStatusBadge.svelte";
    import ReviewMeter from "./ReviewMeter.svelte";
    import { isFinance } from "$lib/permissions";

    import { lifecycle, orderStatus } from "./status.ts";

    import { OrderStatus } from "@/common/config/enums.ts";

    import type { TRAPI } from "@/common/typings/api.ts";

    type Order = Omit<TRAPI.Order, "items" | "notes"> & Partial<Pick<TRAPI.Order, "items" | "notes">>;

    const { order, onClose, onReview, onAdvance }: {
        order: Order | undefined
        onClose: () => void
        onReview: (order: Order, approve: boolean) => Promise<void>
        onAdvance: (order: Order, status: OrderStatus, done: string) => Promise<void>
    } = $props();

    // The list doesn't include line items, so fetch the full order when one is opened.
    let details = $state<Pick<TRAPI.Order, "items" | "notes">>();
    let failed = $state(false);
    // Bumped by "Try again" to rerun the fetch below.
    let attempt = $state(0);
    $effect(() => {
        const current = order;
        void attempt;
        details = undefined;
        failed = false;
        if (!current) return;
        if (current.items) {
            details = { items: current.items, notes: current.notes };
            return;
        }
        orSample(api.fetchOrder(current.id), sampleOrders.find(o => o.id === current.id)!)
            .then(result => {
                if (order?.id === current.id) details = result.data;
            })
            .catch(() => {
                if (order?.id === current.id) failed = true;
            });
    });

    let confirmDeny = $state(false);
    let busy = $state(false);

    const myReview = $derived(order?.reviews.find(review => review.userId === page.data.me.id));
    // Only finance acts on orders, and never on their own (the API refuses both too).
    const finance = $derived(isFinance(page.data.me));
    const mine = $derived(order?.requesterId === page.data.me.id);
    const step = $derived(order ? lifecycle.indexOf(order.status) : -1);

    // What the next step is for each status, from the finance team's point of view.
    const nextStep: Partial<Record<OrderStatus, { status: OrderStatus, label: string, done: string }>> = {
        [OrderStatus.Approved]: { status: OrderStatus.Delivering, label: "Mark as ordered", done: "Marked as ordered" },
        [OrderStatus.Delivering]: { status: OrderStatus.Delivered, label: "Mark as delivered", done: "Marked as delivered" },
        [OrderStatus.Delivered]: { status: OrderStatus.Claimed, label: "Mark as picked up", done: "Marked as picked up" }
    };

    async function run(action: () => Promise<void>): Promise<void> {
        busy = true;
        try {
            await action();
        } finally {
            busy = false;
        }
    }
</script>

<!-- Mounted only while something is open, so it never fades out as an empty box. -->
{#if order}
    <Dialog open onOpenChange={open => !open && onClose()}>
        <DialogContent class="sm:max-w-3xl max-h-[90dvh] overflow-y-auto">
            <DialogHeader>
                <div class="flex items-center gap-3">
                    <OrderStatusBadge status={order.status} />
                    <span class="text-sm text-muted-foreground tabular-nums">{order.orderId}</span>
                </div>
                <DialogTitle class="font-display text-2xl">{order.name}</DialogTitle>
                <DialogDescription>Requested by {order.requester.displayName} for {order.subsystem}.</DialogDescription>
            </DialogHeader>
            <div class="grid gap-6">
                {#if order.status !== OrderStatus.Denied}
                    <ol class="grid grid-cols-5 gap-1" aria-label="Order progress">
                        {#each lifecycle as s, i (s)}
                            <li class="text-[11px] leading-tight" aria-current={i === step ? "step" : undefined}>
                                <span class="block h-1.5 rounded-full mb-1.5" class:bg-primary={i <= step} class:bg-muted={i > step}></span>
                                <span class:font-semibold={i === step} class:text-muted-foreground={i !== step}>{orderStatus[s].label}</span>
                            </li>
                        {/each}
                    </ol>
                {/if}
                <div class="grid gap-6 sm:grid-cols-[1fr_14rem]">
                    <section aria-labelledby="items-heading">
                        <h3 id="items-heading" class="text-sm font-sans font-semibold tracking-normal mb-2">Parts <span class="text-muted-foreground font-medium">{order.length}</span></h3>
                        {#if details}
                            <ul class="rounded-md border divide-y text-sm">
                                {#each details.items as item (item.id)}
                                    <li class="flex items-start justify-between gap-3 px-3 py-2.5">
                                        <span class="min-w-0">
                                            <a href={item.url} target="_blank" rel="noopener noreferrer" class="font-medium hover:underline underline-offset-4 inline-flex items-center gap-1">{item.name}<ExternalLink class="size-3 text-muted-foreground" aria-label="opens in a new tab" /></a>
                                            <span class="block text-xs text-muted-foreground">{item.supplier}, part {item.partNumber}</span>
                                        </span>
                                        <span class="text-end tabular-nums shrink-0">
                                            <span class="block font-medium">{formatMoney(item.price * item.quantity)}</span>
                                            <span class="block text-xs text-muted-foreground">{item.quantity} × {formatMoney(item.price)}</span>
                                        </span>
                                    </li>
                                {/each}
                            </ul>
                            {#if details.notes}
                                <p class="mt-3 rounded-md bg-muted/70 px-3 py-2 text-sm">{details.notes}</p>
                            {/if}
                        {:else if failed}
                            <p class="text-sm text-muted-foreground" role="alert">
                                Couldn't load the parts.
                                <button type="button" class="font-semibold text-primary hover:underline underline-offset-4" onclick={() => attempt++}>Try again</button>
                            </p>
                        {:else}
                            <p class="text-sm text-muted-foreground">Loading parts…</p>
                        {/if}
                    </section>
                    <div class="grid content-start gap-6">
                        <dl class="grid grid-cols-2 gap-4 text-sm">
                            <div><dt class="text-muted-foreground">Total</dt><dd class="mt-0.5 font-display text-lg font-semibold tabular-nums">{formatMoney(order.price)}</dd></div>
                            <div><dt class="text-muted-foreground">Needed by</dt><dd class="mt-0.5 font-medium tabular-nums">{formatDate(order.deadline)}</dd></div>
                        </dl>
                        <section aria-labelledby="reviews-heading">
                            <h3 id="reviews-heading" class="text-sm font-sans font-semibold tracking-normal mb-2">Reviews</h3>
                            <ReviewMeter reviews={order.reviews} />
                            {#if order.reviews.length}
                                <ul class="mt-2 text-sm space-y-1">
                                    {#each order.reviews as r, i (i)}
                                        <li class="flex items-center gap-2">
                                            <span class="font-medium" class:text-go={r.value} class:text-destructive={!r.value}>{r.value ? "Approved" : "Denied"}</span>
                                            <span class="text-muted-foreground">by {r.userId === page.data.me.id ? "you" : r.name}</span>
                                        </li>
                                    {/each}
                                </ul>
                            {/if}
                        </section>
                    </div>
                </div>
            </div>
            <DialogFooter class="border-t pt-4 sm:items-center empty:hidden">
                {#if order.status === OrderStatus.Pending && !finance}
                    <p class="text-sm text-muted-foreground">The finance team is reviewing this order.</p>
                {:else if order.status === OrderStatus.Pending && mine}
                    <p class="text-sm text-muted-foreground">Other finance members review your own orders.</p>
                {:else if order.status === OrderStatus.Pending}
                    {#if myReview}
                        <p class="flex items-center gap-2 text-sm text-muted-foreground"><Check class="size-4 text-go" aria-hidden="true" /> You approved this. It's waiting on other finance members.</p>
                    {:else}
                        <div class="flex gap-2 max-sm:*:grow">
                            <Button variant="outline" disabled={busy} onclick={() => (confirmDeny = true)}>Deny</Button>
                            <Button disabled={busy} onclick={() => run(() => onReview(order, true))}>Approve</Button>
                        </div>
                    {/if}
                {:else if finance && nextStep[order.status]}
                    {@const next = nextStep[order.status]!}
                    <Button disabled={busy} onclick={() => run(() => onAdvance(order, next.status, next.done))}>{next.label}</Button>
                {:else if order.status === OrderStatus.Denied}
                    <p class="text-sm text-muted-foreground">Denied orders can't be reopened. The requester can submit a new request.</p>
                {/if}
            </DialogFooter>
        </DialogContent>
    </Dialog>

    <!-- Mounted after the dialog that opens it, so it lands on top. -->
    <AlertDialog bind:open={confirmDeny}>
        <AlertDialogContent>
            <AlertDialogHeader>
                <AlertDialogTitle>Deny {order?.orderId}?</AlertDialogTitle>
                <AlertDialogDescription>One denial stops the order. The requester will need to submit a new request.</AlertDialogDescription>
            </AlertDialogHeader>
            <AlertDialogFooter>
                <AlertDialogCancel>Keep reviewing</AlertDialogCancel>
                <AlertDialogAction class="bg-destructive text-white hover:bg-destructive/90" onclick={() => { confirmDeny = false; if (order) void run(() => onReview(order, false)); }}>Deny order</AlertDialogAction>
            </AlertDialogFooter>
        </AlertDialogContent>
    </AlertDialog>
{/if}
