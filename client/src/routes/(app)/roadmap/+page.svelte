<script lang="ts">
    import { invalidateAll, refreshAll, replaceState } from "$app/navigation";
    import { page } from "$app/state";
    import Check from "@lucide/svelte/icons/check";
    import { tick } from "svelte";

    import { Button } from "$lib/components/ui/button";
    import { Checkbox } from "$lib/components/ui/checkbox";

    import PageHeader from "$lib/components/layout/PageHeader.svelte";
    import SeasonSectors from "$lib/components/pages/dashboard/SeasonSectors.svelte";
    import type { ProjectDraft } from "$lib/components/pages/projects/ProjectDialog.svelte";
    import ProjectRow from "$lib/components/pages/projects/dashboard/ProjectRow.svelte";
    import RolloverDialog from "$lib/components/pages/roadmap/RolloverDialog.svelte";
    import SeasonEditor from "$lib/components/pages/roadmap/SeasonEditor.svelte";

    import { nextOnRoadmap, roadmapPhases, seasonStatus } from "$lib/config/season";
    import { api } from "$lib/modules/API";
    import { canEditSeason, isSuperadmin } from "$lib/permissions";
    import { sampleMembers } from "$lib/sample";
    import { saveChange } from "$lib/save.ts";
    import { formatDate } from "$lib/utils";

    import type { TRAPI } from "@/common/typings/api.ts";

    const { data } = $props();

    // The page's copy, so sample-mode edits show; a reload (new `data`) replaces it.
    let season = $derived(data.season);
    let projects = $derived(data.projects);

    const editor = $derived(canEditSeason(data.me));
    let editing = $state(false);
    // While editing: the season as typed so far, for the timeline, and whether Save is off.
    let preview = $state.raw<TRAPI.Season>();
    let blocked = $state(false);
    /** While adding projects, the editor shows a page of its own and the header and timeline step aside. */
    let picking = $state(false);

    function startEditing(): void {
        // Going forward in history can bring back a finished "add projects" step.
        if (page.state.addTo !== undefined) replaceState("", {});
        editing = true;
    }

    const shown = $derived(editing && preview ? preview : season);

    /** Whether the header's Save is on screen. When it isn't, the editor shows one at the bottom. */
    let headerSaveVisible = $state(true);
    function watchHeaderSave(node: HTMLElement): () => void {
        const observer = new IntersectionObserver(
            ([entry]) => (headerSaveVisible = entry!.isIntersecting),
            // The phone header covers the top 56px.
            { rootMargin: "-56px 0px 0px" }
        );
        observer.observe(node);
        return () => observer.disconnect();
    }

    let rollingOver = $state(false);

    /** The editor leaves the page, so put keyboard focus back on the button that opened it. */
    async function stopEditing(): Promise<void> {
        editing = false;
        picking = false;
        preview = undefined;
        await tick();
        document.getElementById("edit-season")?.focus();
    }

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
    const phases = $derived(roadmapPhases(season, projects));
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

    const addProjects = (added: Array<{ id: number, deadline: string }>): Promise<boolean> =>
        saveChange(
            data.sample,
            async () => {
                try {
                    for (const { id, deadline } of added) await api.updateProject(id, { deadline, onRoadmap: true });
                } finally {
                    // If one is refused, still show the ones that saved. Unlike `invalidateAll`, this keeps `page.state`.
                    await refreshAll();
                }
            },
            () => {
                if (!data.sample) return;
                const dates = new Map(added.map(({ id, deadline }) => [id, deadline]));
                projects = projects.map(project => (dates.has(project.id) ? { ...project, deadline: dates.get(project.id)!, onRoadmap: true } : project));
            },
            added.length === 1 ? "Added 1 project to the roadmap" : `Added ${added.length} projects to the roadmap`
        );

    const createProject = (draft: ProjectDraft): Promise<boolean> =>
        saveChange(
            data.sample,
            async () => {
                await api.createProject(draft);
                await refreshAll();
            },
            () => {
                if (!data.sample) return;
                const { members, ...project } = draft;
                projects = [...projects, { ...project, id: Date.now(), progress: 0, users: sampleMembers([data.me.email, ...members]) }];
            },
            `Created ${draft.title}`
        );

    /** Tick a milestone off right on the page, without opening the editor. */
    const toggle = (milestone: TRAPI.Season["milestones"][number], done: boolean): Promise<boolean> =>
        save(
            { ...season, milestones: season.milestones.map(m => (m === milestone ? { ...m, done } : m)) },
            done ? `Marked "${milestone.title}" done` : `Marked "${milestone.title}" not done`
        );
</script>

{#if !picking}
    <PageHeader title="Roadmap" description="The season's phases, milestones, and the projects due in each, from first sketch to competition." sample={data.sample}>
        {#snippet actions()}
            {#if editing}
                <div class="flex gap-2" {@attach watchHeaderSave}>
                    <Button variant="outline" onclick={stopEditing}>Cancel</Button>
                    <Button type="submit" form="season-form" disabled={blocked}>Save season</Button>
                </div>
            {:else}
                {#if isSuperadmin(data.me)}<Button variant="outline" onclick={() => (rollingOver = true)}>Start new season</Button>{/if}
                {#if editor}<Button id="edit-season" variant="outline" onclick={startEditing}>Edit season</Button>{/if}
            {/if}
        {/snippet}
    </PageHeader>
{/if}

<div hidden={picking}><SeasonSectors season={shown} showLink={false} next={nextOnRoadmap(shown, projects)} /></div>

{#if editing}
    <SeasonEditor
        me={data.me}
        {season}
        {projects}
        sample={data.sample}
        showBar={!headerSaveVisible}
        bind:preview
        bind:blocked
        bind:picking
        onClose={stopEditing}
        onSave={next => save(next, "Season saved")}
        onAddProjects={addProjects}
        onCreateProject={createProject}
    />
{:else}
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
{/if}

{#if isSuperadmin(data.me)}
    <RolloverDialog open={rollingOver} current={season} onClose={() => (rollingOver = false)} onConfirm={rollOver} />
{/if}
