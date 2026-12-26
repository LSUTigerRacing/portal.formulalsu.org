<script lang="ts">
    import Search from "@lucide/svelte/icons/search";

    import { goto, invalidateAll } from "$app/navigation";
    import { page } from "$app/state";

    import { Button } from "$lib/components/ui/button";
    import { Input } from "$lib/components/ui/input";

    import PageHeader from "$lib/components/layout/PageHeader.svelte";
    import DueLabel from "$lib/components/pages/dashboard/DueLabel.svelte";
    import NewOrderDialog from "$lib/components/pages/orders/NewOrderDialog.svelte";
    import OrderSheet from "$lib/components/pages/orders/OrderSheet.svelte";
    import OrderStatusBadge from "$lib/components/pages/orders/OrderStatusBadge.svelte";
    import ReviewMeter from "$lib/components/pages/orders/ReviewMeter.svelte";
    import { REQUIRED_APPROVALS } from "$lib/components/pages/orders/status";
    import { isFinance, seesOthersOrders } from "$lib/permissions";

    import { api } from "$lib/modules/API";
    import { saveChange, type SaveArgs } from "$lib/save.ts";
    import { formatMoney } from "$lib/utils";

    import { OrderStatus } from "@/common/config/enums.ts";

    import type { TRAPI } from "@/common/typings/api.ts";

    type Order = (typeof data.orders)[number];

    const { data } = $props();

    let orders = $state<Order[]>([]);
    $effect.pre(() => {
        orders = structuredClone(data.orders);
    });

    // Stages group the lifecycle into the questions people ask: what needs review, what's coming, what's done.
    const stages = $derived([
        { label: "All", match: () => true },
        { label: isFinance(data.me) ? "Needs review" : "In review", match: (o: Order) => o.status === OrderStatus.Pending },
        { label: "To order", match: (o: Order) => o.status === OrderStatus.Approved },
        { label: "Ordered", match: (o: Order) => o.status === OrderStatus.Delivering },
        { label: "Ready for pickup", match: (o: Order) => o.status === OrderStatus.Delivered },
        { label: "Picked up", match: (o: Order) => o.status === OrderStatus.Claimed },
        { label: "Denied", match: (o: Order) => o.status === OrderStatus.Denied }
    ]);
    let stage = $state(0);
    let query = $state("");

    const visible = $derived(
        orders
            .filter(stages[stage]!.match)
            .filter(o => [o.name, o.orderId, o.requester.displayName, o.subsystem].some(field => field.toLowerCase().includes(query.trim().toLowerCase())))
    );

    // Deep links: /orders?id=... opens an order, /orders?new opens the request form.
    const openId = $derived(page.url.searchParams.get("id"));
    const newOpen = $derived(page.url.searchParams.has("new"));
    const openOrder = $derived(orders.find(o => o.id === openId));

    function setParam(key: string, value?: string): void {
        const url = new URL(page.url);
        url.searchParams.delete("id");
        url.searchParams.delete("new");
        if (value !== undefined) url.searchParams.set(key, value);
        void goto(url, { replaceState: true, noScroll: true, keepFocus: true });
    }

    const change = (...args: SaveArgs): Promise<boolean> => saveChange(data.sample, ...args);

    async function review(order: Order, approve: boolean): Promise<void> {
        await change(
            () => api.createOrderReview(order.id, approve),
            () => {
                order.reviews.push({ userId: data.me.id, name: data.me.name, value: approve, createdAt: new Date().toISOString() });
                if (!approve) order.status = OrderStatus.Denied;
                else if (order.reviews.filter(r => r.value).length >= REQUIRED_APPROVALS) order.status = OrderStatus.Approved;
            },
            approve ? `Approved ${order.orderId}` : `Denied ${order.orderId}`,
            approve ? approvalsLeft(order) : undefined
        );
    }

    function approvalsLeft(order: Order): () => string {
        return () => {
            const left = REQUIRED_APPROVALS - order.reviews.filter(r => r.value).length;
            return left > 0 ? `${left} more ${left === 1 ? "approval" : "approvals"} needed before it can be ordered.` : "Fully approved. It's ready to order.";
        };
    }

    async function advance(order: Order, status: OrderStatus, done: string): Promise<void> {
        await change(() => api.updateOrder(order.id, { status }), () => (order.status = status), done);
    }

    async function create(draft: Pick<TRAPI.Order, "name" | "subsystem" | "deadline" | "notes" | "items">): Promise<void> {
        const saved = await change(
            async () => {
                await api.createOrder(draft);
                // The server assigns the ID and order number, so reload the list rather than guess them.
                await invalidateAll();
            },
            () => {
                if (!data.sample) return;
                const n = Math.max(0, ...orders.map(o => Number(o.orderId.split("-")[1]) || 0)) + 1;
                orders.unshift({
                    ...draft,
                    id: crypto.randomUUID(),
                    orderId: `TR${String(new Date().getFullYear()).slice(2)}-${String(n).padStart(3, "0")}`,
                    requesterId: data.me.id,
                    requester: { displayName: data.me.name, subsystem: data.me.subsystem },
                    status: OrderStatus.Pending,
                    reviews: [],
                    price: draft.items.reduce((sum, item) => sum + item.price * item.quantity, 0),
                    length: draft.items.length,
                    createdAt: new Date().toISOString(),
                    updatedAt: new Date().toISOString()
                });
            },
            "Request submitted for review"
        );
        // Keep the form open with everything they typed if it didn't save.
        if (!saved) return;
        stage = 1;
        setParam("new");
    }
</script>

<PageHeader
    title="Orders"
    description={seesOthersOrders(data.me)
        ? "Request parts, review requests, and track them until they arrive."
        : "Request parts and track your requests until they arrive."}
    sample={data.sample}
>
    {#snippet actions()}
        <Button onclick={() => setParam("new", "")}>Request parts</Button>
    {/snippet}
</PageHeader>

<div class="flex flex-col gap-3 @3xl:flex-row @3xl:items-center @3xl:justify-between mb-4">
    <div role="group" aria-label="Filter by stage" class="flex flex-wrap gap-1">
        {#each stages as s, i (s.label)}
            <button
                type="button"
                class="rounded-full px-3 py-1.5 text-sm font-medium border transition-colors"
                class:bg-primary={stage === i}
                class:text-primary-foreground={stage === i}
                class:border-primary={stage === i}
                class:bg-card={stage !== i}
                class:hover:bg-accent={stage !== i}
                aria-pressed={stage === i}
                onclick={() => (stage = i)}
            >
                {s.label} <span class="tabular-nums opacity-70">{orders.filter(s.match).length}</span>
            </button>
        {/each}
    </div>
    <label class="relative @3xl:w-72">
        <span class="sr-only">Search orders</span>
        <Search class="absolute left-3 top-1/2 -translate-y-1/2 size-4 text-muted-foreground" aria-hidden="true" />
        <Input class="ps-9 bg-card" type="search" placeholder="Search part, ID, or person" bind:value={query} autocomplete="off" />
    </label>
</div>

{#if visible.length}
    <div class="rounded-lg border bg-card overflow-x-auto">
        <table class="w-full text-sm">
            <thead class="text-left text-muted-foreground">
                <tr class="border-b">
                    <th scope="col" class="font-medium px-4 py-2.5">Order</th>
                    <th scope="col" class="font-medium px-4 py-2.5 hidden @4xl:table-cell">Requested by</th>
                    <th scope="col" class="font-medium px-4 py-2.5 text-end">Total</th>
                    <th scope="col" class="font-medium px-4 py-2.5 hidden @4xl:table-cell">Reviews</th>
                    <th scope="col" class="font-medium px-4 py-2.5">Status</th>
                    <th scope="col" class="font-medium px-4 py-2.5 hidden @lg:table-cell">Needed by</th>
                </tr>
            </thead>
            <tbody class="divide-y">
                {#each visible as order (order.id)}
                    <tr class="hover:bg-accent/40 cursor-pointer" onclick={() => setParam("id", order.id)}>
                        <td class="px-4 py-3">
                            <!-- The real control for keyboard and screen readers; the row click is a bigger target for the mouse. -->
                            <a href="?id={order.id}" class="font-semibold hover:underline underline-offset-4 rounded-sm" onclick={event => { event.preventDefault(); event.stopPropagation(); setParam("id", order.id); }}>{order.name}</a>
                            <span class="block text-xs text-muted-foreground tabular-nums">{order.orderId}, {order.subsystem}</span>
                        </td>
                        <td class="px-4 py-3 hidden @4xl:table-cell">{order.requester.displayName}</td>
                        <td class="px-4 py-3 text-end font-semibold tabular-nums">{formatMoney(order.price)}</td>
                        <td class="px-4 py-3 hidden @4xl:table-cell"><ReviewMeter reviews={order.reviews} /></td>
                        <td class="px-4 py-3"><OrderStatusBadge status={order.status} /></td>
                        <td class="px-4 py-3 hidden @lg:table-cell">
                            {#if order.status === OrderStatus.Pending || order.status === OrderStatus.Approved}
                                <DueLabel date={order.deadline} />
                            {:else}
                                <span class="text-xs text-muted-foreground">–</span>
                            {/if}
                        </td>
                    </tr>
                {/each}
            </tbody>
        </table>
    </div>
{:else}
    <div class="rounded-lg border border-dashed p-10 text-center">
        <p class="font-semibold">{orders.length ? "No orders match" : "No orders yet"}</p>
        <p class="text-muted-foreground">{orders.length ? "Try another stage or clear the search." : "Request the parts your subsystem needs."}</p>
    </div>
{/if}

<OrderSheet
    order={openOrder}
    onClose={() => setParam("id")}
    onReview={review}
    onAdvance={advance}
/>

<NewOrderDialog open={newOpen} onClose={() => setParam("new")} onSubmit={create} />
