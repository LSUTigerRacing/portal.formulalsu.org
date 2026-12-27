<script lang="ts">
    import CircleAlert from "@lucide/svelte/icons/circle-alert";
    import ExternalLink from "@lucide/svelte/icons/external-link";

    import PageHeader from "$lib/components/layout/PageHeader.svelte";
    import SeasonSectors from "$lib/components/pages/dashboard/SeasonSectors.svelte";
    import DueLabel from "$lib/components/pages/dashboard/DueLabel.svelte";
    // v2 (orders)
    // import { Button } from "$lib/components/ui/button";
    // import MyReview from "$lib/components/pages/orders/MyReview.svelte";
    // import ReviewMeter from "$lib/components/pages/orders/ReviewMeter.svelte";

    import { teamApps } from "$lib/config/apps";
    import { membershipChecklist } from "$lib/membership.ts";

    const { data } = $props();

    const todo = $derived(membershipChecklist(data.me).filter(item => !item.done).length);

    const hour = new Date().getHours();
    const greeting = hour < 12 ? "Good morning" : hour < 18 ? "Good afternoon" : "Good evening";
</script>

<PageHeader
    title="{greeting}, {data.me.name.split(" ")[0]}"
    description="Where the season stands and what's on your plate."
    sample={data.sample}
/>
<!-- v2 (orders): goes inside PageHeader.
    {#snippet actions()}
        <Button href="/orders?new">Request parts</Button>
    {/snippet}
-->

{#if todo}
    <a href="/profile" class="mb-6 flex items-center gap-3 rounded-lg border border-caution/40 bg-caution-soft px-4 py-3 text-sm hover:border-caution outline-none focus-visible:ring-2 focus-visible:ring-ring">
        <CircleAlert class="size-5 shrink-0 text-caution" aria-hidden="true" />
        <span><span class="font-semibold">Your membership has {todo} {todo === 1 ? "item" : "items"} to finish.</span> See what's left on your profile.</span>
    </a>
{/if}

<SeasonSectors season={data.season} next={data.nextOnRoadmap} />

<div class="grid gap-8 @3xl:grid-cols-5 mt-10">
    <section aria-labelledby="tasks-heading" class="@3xl:col-span-5">
        <div class="flex items-baseline justify-between mb-3">
            <h2 id="tasks-heading" class="text-lg font-semibold">Your tasks <span class="text-muted-foreground font-sans font-medium tabular-nums">{data.tasks.length}</span></h2>
            <a href="/projects" class="text-sm font-semibold text-primary hover:underline underline-offset-4">All projects</a>
        </div>
        {#if data.tasks.length}
            <ul class="rounded-lg border bg-card divide-y">
                {#each data.tasks as task (task.id)}
                    <li>
                        <a href="/projects/{task.projectId}?task={task.id}" class="flex items-center gap-4 px-4 py-3 hover:bg-accent/60 focus-visible:bg-accent/60 outline-none first:rounded-t-lg last:rounded-b-lg">
                            <span class="min-w-0 grow">
                                <span class="block font-medium truncate">{task.title}</span>
                                <span class="block text-sm text-muted-foreground">{task.project}</span>
                            </span>
                            <DueLabel date={task.deadline} />
                        </a>
                    </li>
                {/each}
            </ul>
        {:else}
            <p class="rounded-lg border border-dashed p-6 text-muted-foreground">Nothing assigned to you. Open a task on a project board to assign yourself.</p>
        {/if}
    </section>

    <!-- v2 (orders): give the tasks section above `@3xl:col-span-3` again when this returns.
    <section aria-labelledby="review-heading" class="@3xl:col-span-2">
        <div class="flex items-baseline justify-between mb-3">
            <h2 id="review-heading" class="text-lg font-semibold">Orders in review <span class="text-muted-foreground font-sans font-medium tabular-nums">{data.toReview.length}</span></h2>
            <a href="/orders" class="text-sm font-semibold text-primary hover:underline underline-offset-4">All orders</a>
        </div>
        {#if data.toReview.length}
            <ul class="rounded-lg border bg-card divide-y">
                {#each data.toReview as order (order.id)}
                    <li>
                        <a href="/orders?id={order.id}" class="block px-4 py-3 hover:bg-accent/60 focus-visible:bg-accent/60 outline-none first:rounded-t-lg last:rounded-b-lg">
                            <span class="flex items-baseline justify-between gap-3">
                                <span class="font-medium truncate">{order.name}</span>
                                <span class="text-xs text-muted-foreground tabular-nums whitespace-nowrap">{order.orderId}</span>
                            </span>
                            <span class="mt-1 flex items-center justify-between gap-3">
                                <ReviewMeter reviews={order.reviews} />
                                <span class="text-xs text-muted-foreground truncate">{order.requester.displayName}</span>
                            </span>
                            <MyReview {order} />
                        </a>
                    </li>
                {/each}
            </ul>
        {:else}
            <p class="rounded-lg border border-dashed p-6 text-muted-foreground">No orders are waiting for review.</p>
        {/if}
    </section>
    -->
</div>

<section aria-labelledby="apps-heading" class="mt-10">
    <h2 id="apps-heading" class="text-lg font-semibold mb-3">Team apps</h2>
    <ul class="grid gap-3 @lg:grid-cols-2 @3xl:grid-cols-3">
        {#each [...data.apps, ...teamApps] as app (app.url)}
            <li>
                <a href={app.url} target="_blank" rel="noopener noreferrer" class="flex items-start gap-3 rounded-lg border bg-card px-4 py-3 hover:border-primary/40 hover:bg-accent/40 outline-none focus-visible:ring-2 focus-visible:ring-ring">
                    <span class="grow">
                        <span class="block font-semibold">{app.name}</span>
                        {#if "description" in app}<span class="block text-sm text-muted-foreground">{app.description}</span>{/if}
                    </span>
                    <ExternalLink class="size-4 mt-1 text-muted-foreground shrink-0" aria-label="opens in a new tab" />
                </a>
            </li>
        {/each}
    </ul>
</section>
