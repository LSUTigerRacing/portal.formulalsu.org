<script lang="ts">
    import { invalidateAll } from "$app/navigation";
    import Check from "@lucide/svelte/icons/check";

    import { Button } from "$lib/components/ui/button";
    import { Checkbox } from "$lib/components/ui/checkbox";

    import PageHeader from "$lib/components/layout/PageHeader.svelte";
    import SeasonSectors from "$lib/components/pages/dashboard/SeasonSectors.svelte";
    import ProjectRow from "$lib/components/pages/projects/dashboard/ProjectRow.svelte";
    import RolloverDialog from "$lib/components/pages/roadmap/RolloverDialog.svelte";
    import SeasonEditor from "$lib/components/pages/roadmap/SeasonEditor.svelte";

    import { nextOnRoadmap, roadmapPhases, seasonStatus } from "$lib/config/season";
    import { api } from "$lib/modules/API";
    import { canEditSeason, isSuperadmin } from "$lib/permissions";
    import { saveChange } from "$lib/save.ts";
    import { formatDate } from "$lib/utils";

    import type { TRAPI } from "@/common/typings/api.ts";

    const { data } = $props();

    // The page's copy, so sample-mode edits show; a reload (new `data`) replaces it.
    let season = $derived(data.season);

    const editor = $derived(canEditSeason(data.me));
    let editing = $state(false);
    let rollingOver = $state(false);

    const rollOver = (): Promise<boolean> =>
        saveChange(
            data.sample,
            async () => {
                await api.rollOverSeason();
                await invalidateAll();
            },
            () => {},
            "New season started",
            () => "Adjust its dates and milestones with Edit season."
        );

    const states = $derived(Object.fromEntries(seasonStatus(season).phases.map(phase => [phase.name, phase.state])));
    const phases = $derived(roadmapPhases(season, data.projects));
    const stateLabel = { done: "Complete", current: "In progress", upcoming: "Upcoming" };

    const save = (next: TRAPI.Season, done: string): Promise<boolean> =>
        saveChange(
            data.sample,
            async () => {
                await api.updateSeason(next);
                await invalidateAll();
            },
            () => (season = next),
            done
        );

    /** Tick a milestone off right on the page, without opening the editor. */
    const toggle = (milestone: TRAPI.Season["milestones"][number], done: boolean): Promise<boolean> =>
        save(
            { ...season, milestones: season.milestones.map(m => (m === milestone ? { ...m, done } : m)) },
            done ? `Marked "${milestone.title}" done` : `Marked "${milestone.title}" not done`
        );
</script>

<PageHeader title="Roadmap" description="The season's phases, milestones, and the projects due in each, from first sketch to competition." sample={data.sample}>
    {#snippet actions()}
        {#if isSuperadmin(data.me)}<Button variant="outline" onclick={() => (rollingOver = true)}>Start new season</Button>{/if}
        {#if editor}<Button variant="outline" onclick={() => (editing = true)}>Edit season</Button>{/if}
    {/snippet}
</PageHeader>

<SeasonSectors {season} showLink={false} next={nextOnRoadmap(season, data.projects)} />

<ol class="mt-10 space-y-4">
    {#each phases as phase, i (`${phase.name}-${phase.start}`)}
        {@const state = states[phase.name] ?? "upcoming"}
        <li
            class="rounded-lg border bg-card p-5 @2xl:p-6"
            class:border-secondary={state === "current"}
            class:border-2={state === "current"}
            aria-current={state === "current" ? "step" : undefined}
        >
            <div class="flex flex-wrap items-baseline justify-between gap-2">
                <h2 class="text-xl font-semibold">
                    <span class="text-muted-foreground tabular-nums me-2">{i + 1}</span>{phase.name}
                </h2>
                <p class="text-sm text-muted-foreground tabular-nums">
                    {formatDate(phase.start)} – {formatDate(phase.end)}
                    <span class="ms-2 font-semibold" class:text-foreground={state === "current"}>{stateLabel[state]}</span>
                </p>
            </div>
            <p class="mt-1 text-muted-foreground">{phase.summary}</p>

            {#if phase.milestones.length}
                <ul class="mt-4 grid gap-2 @lg:grid-cols-2 @3xl:grid-cols-3" aria-label="{phase.name} milestones">
                    {#each phase.milestones as milestone (`${milestone.title}-${milestone.date}`)}
                        <li class="flex items-center gap-3 rounded-md bg-muted/60 px-3 py-2">
                            {#if editor}
                                <Checkbox aria-label="{milestone.title} done" checked={milestone.done} onCheckedChange={done => toggle(milestone, done)} />
                            {:else}
                                <span
                                    class="grid place-items-center size-5 shrink-0 rounded-full border"
                                    class:bg-primary={milestone.done}
                                    class:border-primary={milestone.done}
                                    class:border-input={!milestone.done}
                                >
                                    {#if milestone.done}<Check class="size-3 text-primary-foreground" aria-hidden="true" />{/if}
                                </span>
                            {/if}
                            <span class="grow">
                                <span class="block text-sm font-medium">{milestone.title}</span>
                                <span class="block text-xs text-muted-foreground tabular-nums">{formatDate(milestone.date)}<span class="sr-only">{milestone.done ? ", done" : ", not done"}</span></span>
                            </span>
                        </li>
                    {/each}
                </ul>
            {/if}

            {#if phase.projects.length}
                <div class="mt-4 rounded-md border divide-y">
                    {#each phase.projects as project (project.id)}
                        <ProjectRow {project} />
                    {/each}
                </div>
            {:else}
                <p class="mt-4 text-sm text-muted-foreground">No roadmap projects are due in this phase.</p>
            {/if}
        </li>
    {/each}
</ol>

{#if editor}
    <SeasonEditor {season} open={editing} onClose={() => (editing = false)} onSave={next => save(next, "Season saved")} />
{/if}

{#if isSuperadmin(data.me)}
    <RolloverDialog open={rollingOver} current={season} onClose={() => (rollingOver = false)} onConfirm={rollOver} />
{/if}
