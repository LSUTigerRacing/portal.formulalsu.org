<script lang="ts">
    import Search from "@lucide/svelte/icons/search";
    import { toast } from "svelte-sonner";

    import { goto } from "$app/navigation";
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

    import { api } from "$lib/modules/API";
    import { sampleMe } from "$lib/sample";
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
    const stages = [
        { label: "All", match: () => true },
        { label: "Needs review", match: (o: Order) => o.status === OrderStatus.Pending },
        { label: "To order", match: (o: Order) => o.status === OrderStatus.Approved },
        { label: "Ordered", match: (o: Order) => o.status === OrderStatus.Delivering },
        { label: "Ready for pickup", match: (o: Order) => o.status === OrderStatus.Delivered },
        { label: "Picked up", match: (o: Order) => o.status === OrderStatus.Claimed },
        { label: "Denied", match: (o: Order) => o.status === OrderStatus.Denied }
    ];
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

    /**
     * Run an API change, then apply it locally. With sample data there's nothing to save to, so apply it locally only.
     */
    async function change(remote: () => Promise<unknown>, local: () => void, done: string, detail?: () => string): Promise<void> {
        if (data.sample) {
            local();
            toast.success(done, { description: [detail?.(), "Sample data: this change isn't saved."].filter(Boolean).join(" ") });
            return;
        }
        try {
            await remote();
            local();
            toast.success(done, { description: detail?.() });
        } catch {
            toast.error("That didn't save. Check your connection and try again.");
        }
    }

    function review(order: Order, approve: boolean): Promise<void> {
        return change(
            () => api.createOrderReview(order.id, approve),
            () => {
                order.reviews.push({ userId: sampleMe.id, value: approve, createdAt: new Date().toISOString() });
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

    function advance(order: Order, status: OrderStatus, done: string): Promise<void> {
        return change(() => api.updateOrder(order.id, { status }), () => (order.status = status), done);
    }

    async function create(draft: Pick<TRAPI.Order, "name" | "subsystem" | "deadline" | "notes" | "items">): Promise<void> {
        const n = Math.max(0, ...orders.map(o => Number(o.orderId.split("-")[1]))) + 1;
        await change(
            () => api.createOrder({ name: draft.name, subsystem: draft.subsystem, deadline: draft.deadline, notes: draft.notes }),
            () => orders.unshift({
                ...draft,
                id: crypto.randomUUID(),
                orderId: `TR26-${String(n).padStart(3, "0")}`,
                requesterId: sampleMe.id,
                requester: { displayName: sampleMe.name, subsystem: sampleMe.subsystem },
                status: OrderStatus.Pending,
                reviews: [],
                price: draft.items.reduce((sum, item) => sum + item.price * item.quantity, 0),
                length: draft.items.length,
                createdAt: new Date().toISOString(),
                updatedAt: new Date().toISOString()
            }),
            "Request submitted for review"
        );
        stage = 1;
        setParam("new");
    }
</script>

<PageHeader title="Orders" description="Request parts, review requests, and track them until they arrive." sample={data.sample}>
    {#snippet actions()}
        <Button onclick={() => setParam("new", "")}>Request parts</Button>
    {/snippet}
</PageHeader>

<div class="flex flex-col gap-3 lg:flex-row lg:items-center lg:justify-between mb-4">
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
    <label class="relative lg:w-72">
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
                    <th scope="col" class="font-medium px-4 py-2.5 hidden xl:table-cell">Requested by</th>
                    <th scope="col" class="font-medium px-4 py-2.5 text-end">Total</th>
                    <th scope="col" class="font-medium px-4 py-2.5 hidden xl:table-cell">Reviews</th>
                    <th scope="col" class="font-medium px-4 py-2.5">Status</th>
                    <th scope="col" class="font-medium px-4 py-2.5 hidden sm:table-cell">Needed by</th>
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
                        <td class="px-4 py-3 hidden xl:table-cell">{order.requester.displayName}</td>
                        <td class="px-4 py-3 text-end font-semibold tabular-nums">{formatMoney(order.price)}</td>
                        <td class="px-4 py-3 hidden xl:table-cell"><ReviewMeter reviews={order.reviews} /></td>
                        <td class="px-4 py-3"><OrderStatusBadge status={order.status} /></td>
                        <td class="px-4 py-3 hidden sm:table-cell">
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
