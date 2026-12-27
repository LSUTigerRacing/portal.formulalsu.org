<script lang="ts">
    import ChevronDown from "@lucide/svelte/icons/chevron-down";
    import ListFilter from "@lucide/svelte/icons/list-filter";
    import Search from "@lucide/svelte/icons/search";

    import { goto, invalidateAll } from "$app/navigation";
    import { page } from "$app/state";

    import { Button } from "$lib/components/ui/button";
    import {
        DropdownMenu,
        DropdownMenuContent,
        DropdownMenuGroup,
        DropdownMenuGroupHeading,
        DropdownMenuRadioGroup,
        DropdownMenuRadioItem,
        DropdownMenuSeparator,
        DropdownMenuTrigger
    } from "$lib/components/ui/dropdown-menu";
    import { Input } from "$lib/components/ui/input";

    import PageHeader from "$lib/components/layout/PageHeader.svelte";
    import DueLabel from "$lib/components/pages/dashboard/DueLabel.svelte";
    import MyReview from "$lib/components/pages/orders/MyReview.svelte";
    import NewOrderDialog from "$lib/components/pages/orders/NewOrderDialog.svelte";
    import OrderDetails from "$lib/components/pages/orders/OrderDetails.svelte";
    import OrderStatusBadge from "$lib/components/pages/orders/OrderStatusBadge.svelte";
    import ReviewMeter from "$lib/components/pages/orders/ReviewMeter.svelte";
    import { lifecycle, myReview, REQUIRED_APPROVALS } from "$lib/components/pages/orders/status";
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

    interface Stage {
        label: string
        match: (order: Order) => boolean
    }
    const inStatus = (label: string, status: OrderStatus): Stage => ({ label, match: order => order.status === status });

    // The two questions people ask, in order: is it approved, and is it coming?
    const stageGroups = $derived<Array<{ title: string, stages: Stage[] }>>([
        {
            title: "Approval",
            stages: [
                // Finance's own to-do list. "Approved by you" keeps orders at every later stage, so it's a record too.
                ...(isFinance(data.me)
                    ? [
                          { label: "Needs your review", match: (o: Order) => myReview(data.me, o) === "needed" },
                          { label: "Approved by you", match: (o: Order) => myReview(data.me, o) === "approved" }
                      ]
                    : []),
                inStatus("In review", OrderStatus.Pending),
                inStatus("Denied", OrderStatus.Denied)
            ]
        },
        {
            title: "Delivery",
            stages: [
                inStatus("Approved, not ordered yet", OrderStatus.Approved),
                inStatus("Ordered, on the way", OrderStatus.Delivering),
                inStatus("Ready for pickup", OrderStatus.Delivered),
                inStatus("Picked up", OrderStatus.Claimed)
            ]
        }
    ]);
    const ALL = "All orders";
    let stage = $state(ALL);
    const selected = $derived(stageGroups.flatMap(group => group.stages).find(({ label }) => label === stage));
    let query = $state("");

    const inStage = $derived(selected ? orders.filter(selected.match) : orders);
    // Same order as the menu: waiting for approval, then on its way, then finished. Newest first within each.
    const rank = (order: Order): number => [...lifecycle, OrderStatus.Denied].indexOf(order.status);
    const visible = $derived(
        inStage
            .filter(o => [o.name, o.orderId, o.requester.displayName, o.subsystem].some(field => field.toLowerCase().includes(query.trim().toLowerCase())))
            .toSorted((a, b) => rank(a) - rank(b))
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
        stage = "In review";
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

{#snippet stageItem(label: string, count: number)}
    <DropdownMenuRadioItem value={label} closeOnSelect class="gap-6 py-1.5">
        <span class="grow">{label}</span>
        <span class="tabular-nums text-muted-foreground">{count}</span>
    </DropdownMenuRadioItem>
{/snippet}

<div class="flex flex-col gap-3 @lg:flex-row @lg:items-center @lg:justify-between mb-4">
    <DropdownMenu>
        <DropdownMenuTrigger>
            {#snippet child({ props })}
                <Button {...props} variant="outline" class="justify-start bg-card">
                    <ListFilter aria-hidden="true" />
                    <span class="sr-only">Filter:</span>
                    {stage}
                    <span class="tabular-nums text-muted-foreground">{inStage.length}</span>
                    <ChevronDown class="ms-auto text-muted-foreground" aria-hidden="true" />
                </Button>
            {/snippet}
        </DropdownMenuTrigger>
        <DropdownMenuContent class="w-72">
            <DropdownMenuRadioGroup bind:value={stage}>
                {@render stageItem(ALL, orders.length)}
                {#each stageGroups as group (group.title)}
                    <DropdownMenuSeparator />
                    <DropdownMenuGroup>
                        <DropdownMenuGroupHeading>{group.title}</DropdownMenuGroupHeading>
                        {#each group.stages as { label, match } (label)}
                            {@render stageItem(label, orders.filter(match).length)}
                        {/each}
                    </DropdownMenuGroup>
                {/each}
            </DropdownMenuRadioGroup>
        </DropdownMenuContent>
    </DropdownMenu>
    <label class="relative @lg:w-72">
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
                        <td class="px-4 py-3"><OrderStatusBadge status={order.status} /><MyReview {order} /></td>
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
        <p class="text-muted-foreground">{orders.length ? "Try another filter or clear the search." : "Request the parts your subsystem needs."}</p>
    </div>
{/if}

<OrderDetails
    order={openOrder}
    onClose={() => setParam("id")}
    onReview={review}
    onAdvance={advance}
/>

<NewOrderDialog open={newOpen} onClose={() => setParam("new")} onSubmit={create} />
