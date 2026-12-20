<script lang="ts">
    import Check from "@lucide/svelte/icons/check";

    import PageHeader from "$lib/components/layout/PageHeader.svelte";
    import SeasonSectors from "$lib/components/pages/dashboard/SeasonSectors.svelte";

    import { seasonStatus } from "$lib/config/season";
    import { formatDate } from "$lib/utils";

    const { phases } = seasonStatus();
    const stateLabel = { done: "Complete", current: "In progress", upcoming: "Upcoming" };
</script>

<PageHeader title="Roadmap" description="The season's phases and milestones, from first sketch to competition." />

<SeasonSectors showLink={false} />

<ol class="mt-10 space-y-4">
    {#each phases as phase, i (phase.name)}
        <li
            class="rounded-lg border bg-card p-5 md:p-6"
            class:border-secondary={phase.state === "current"}
            class:border-2={phase.state === "current"}
            aria-current={phase.state === "current" ? "step" : undefined}
        >
            <div class="flex flex-wrap items-baseline justify-between gap-2">
                <h2 class="text-xl font-semibold">
                    <span class="text-muted-foreground tabular-nums me-2">{i + 1}</span>{phase.name}
                </h2>
                <p class="text-sm text-muted-foreground tabular-nums">
                    {formatDate(phase.start)} – {formatDate(phase.end)}
                    <span class="ms-2 font-semibold" class:text-foreground={phase.state === "current"}>{stateLabel[phase.state]}</span>
                </p>
            </div>
            <p class="mt-1 text-muted-foreground">{phase.summary}</p>

            <ul class="mt-4 grid gap-2 sm:grid-cols-2 lg:grid-cols-3">
                {#each phase.milestones as milestone (milestone.title)}
                    <li class="flex items-center gap-3 rounded-md bg-muted/60 px-3 py-2">
                        <span
                            class="grid place-items-center size-5 shrink-0 rounded-full border"
                            class:bg-primary={milestone.done}
                            class:border-primary={milestone.done}
                            class:border-input={!milestone.done}
                        >
                            {#if milestone.done}<Check class="size-3 text-primary-foreground" aria-hidden="true" />{/if}
                        </span>
                        <span class="grow">
                            <span class="block text-sm font-medium">{milestone.title}</span>
                            <span class="block text-xs text-muted-foreground tabular-nums">{formatDate(milestone.date)}<span class="sr-only">{milestone.done ? ", done" : ", not done"}</span></span>
                        </span>
                    </li>
                {/each}
            </ul>
        </li>
    {/each}
</ol>
