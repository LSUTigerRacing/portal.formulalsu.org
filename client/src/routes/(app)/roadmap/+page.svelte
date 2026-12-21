<script lang="ts">
    import PageHeader from "$lib/components/layout/PageHeader.svelte";
    import SeasonSectors from "$lib/components/pages/dashboard/SeasonSectors.svelte";
    import ProjectRow from "$lib/components/pages/projects/dashboard/ProjectRow.svelte";

    import { nextOnRoadmap, roadmapPhases, seasonStatus } from "$lib/config/season";
    import { formatDate } from "$lib/utils";

    const { data } = $props();

    const states = Object.fromEntries(seasonStatus().phases.map(phase => [phase.name, phase.state]));
    const phases = $derived(roadmapPhases(data.projects));
    const stateLabel = { done: "Complete", current: "In progress", upcoming: "Upcoming" };
</script>

<PageHeader title="Roadmap" description="The season's phases, and the projects due in each, from first sketch to competition." sample={data.sample} />

<SeasonSectors showLink={false} next={nextOnRoadmap(data.projects)} />

<ol class="mt-10 space-y-4">
    {#each phases as phase, i (phase.name)}
        {@const state = states[phase.name]!}
        <li
            class="rounded-lg border bg-card p-5 md:p-6"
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
