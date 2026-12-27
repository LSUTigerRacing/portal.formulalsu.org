<script lang="ts">
    import { beforeNavigate, pushState } from "$app/navigation";
    import { page } from "$app/state";
    import Plus from "@lucide/svelte/icons/plus";
    import Trash from "@lucide/svelte/icons/trash-2";
    import { onMount, untrack } from "svelte";

    import { Button } from "$lib/components/ui/button";
    import { Checkbox } from "$lib/components/ui/checkbox";
    import { Input } from "$lib/components/ui/input";
    import { Label } from "$lib/components/ui/label";

    import ProjectDialog, { type ProjectDraft } from "$lib/components/pages/projects/ProjectDialog.svelte";
    import ProjectRow from "$lib/components/pages/projects/dashboard/ProjectRow.svelte";

    import AddProjects, { type RoadmapProject } from "$lib/components/pages/roadmap/AddProjects.svelte";

    import { roadmapPhases, seasonStatus } from "$lib/config/season";
    import { fromSeasonDraft, phaseOn, toSeasonDraft } from "$lib/config/season-draft";

    import { canManageProject } from "$lib/permissions";

    import type { TRAPI } from "@/common/typings/api.ts";

    /**
     * The roadmap page's edit mode: the same season and phase cards, with fields in them. It edits a copy, so nothing
     * changes until Save. The page keeps the timeline above it, drawn from `preview`, and has its own Save button in the
     * header (`form="season-form"`). Mount it to start editing. Leads and admins only (the API checks too).
     */
    let { me, season, projects, sample, showBar, preview = $bindable(), blocked = $bindable(), picking = $bindable(), onClose, onSave, onAddProjects, onCreateProject }: {
        me: TRAPI.User
        season: TRAPI.Season
        projects: RoadmapProject[]
        sample: boolean
        /** Show Save at the bottom of the window, for when the header's is scrolled away. */
        showBar: boolean
        /** The season as edited so far. It keeps its last valid state while a field is blank or half typed. */
        preview?: TRAPI.Season
        /** Whether Save is off, because of a problem or a save in progress. */
        blocked?: boolean
        /** Whether the page for adding projects is showing instead, so the roadmap page hides the rest. */
        picking?: boolean
        onClose: () => void
        onSave: (season: TRAPI.Season) => Promise<boolean>
        /** Puts projects on the roadmap, due on these dates. They save right away, not with the season. */
        onAddProjects: (added: Array<{ id: number, deadline: string }>) => Promise<boolean>
        onCreateProject: (draft: ProjectDraft) => Promise<boolean>
    } = $props();

    const draft = $state(untrack(() => toSeasonDraft($state.snapshot(season))));
    const original = JSON.stringify(untrack(() => $state.snapshot(draft)));

    const milestones = $derived([...draft.phases.flatMap(phase => phase.milestones), ...draft.unplaced]);

    // Same rules as `SeasonDto.Problem()` in the API; change both together.
    const problem = $derived(
        !draft.name.trim() || !draft.competition.name.trim() || !draft.competition.date
            ? "The season and competition need names and a date."
            : !draft.phases.length
              ? "The season needs at least one phase."
              : draft.phases.some(p => !p.name.trim() || !p.start || !p.end)
                ? "Every phase needs a name and dates."
                : draft.phases.some(p => p.end < p.start)
                  ? "A phase can't end before it starts."
                  : milestones.some(m => !m.title.trim() || !m.date)
                    ? "Every milestone needs a title and a date."
                    : null
    );

    let saving = $state(false);
    async function save(event: SubmitEvent): Promise<void> {
        event.preventDefault();
        if (problem) return;
        saving = true;
        if (await onSave(fromSeasonDraft(season, $state.snapshot(draft)))) onClose();
        saving = false;
    }

    $effect.pre(() => {
        blocked = Boolean(problem) || saving;
        if (!problem) preview = fromSeasonDraft(season, $state.snapshot(draft));
    });

    // Where each phase stands and which projects land in it, by the dates as typed.
    const typed = $derived({ ...season, phases: draft.phases, milestones: [] });
    const states = $derived(seasonStatus(typed).phases.map(phase => phase.state));
    const landing = $derived(roadmapPhases(typed, projects).map(phase => phase.projects));

    // Adding projects is a page of its own, shown over this one with a history entry (`page.state.addTo`, the phase's
    // position), so Back returns here. The form stays mounted underneath and keeps what was typed.
    const addTo = $derived(page.state.addTo);
    const addingTo = $derived(addTo === undefined ? undefined : draft.phases[addTo]);
    let creating = $state(false);
    $effect.pre(() => {
        picking = Boolean(addingTo);
    });

    let opened: { phase: number, scroll: number } | undefined;
    function openPicker(phase: number): void {
        opened = { phase, scroll: scrollY };
        creating = false;
        pushState("", { addTo: phase });
    }
    const closePicker = (): void => {
        // Unless Back was pressed while it was saving.
        if (addingTo) history.back();
    };
    $effect(() => {
        if (addingTo) scrollTo(0, 0);
        else if (opened) {
            scrollTo(0, opened.scroll);
            document.getElementById(`add-projects-${opened.phase}`)?.focus({ preventScroll: true });
            opened = undefined;
        }
    });

    const addable = $derived(
        projects
            // The list doesn't say who created a project, so its creator has to add it from the project's own page.
            .filter(project => canManageProject(me, { authorId: null, subsystem: project.subsystem }))
            .filter(project => !landing[addTo!]?.some(({ id }) => id === project.id))
            .map(project => ({ ...project, place: phaseOn(draft.phases, project.deadline)?.name }))
    );

    // On a page, a click on the menu is easy to make mid-edit. "leave" (closing the tab) shows the browser's own prompt.
    beforeNavigate(({ cancel, type }) => {
        if (JSON.stringify($state.snapshot(draft)) === original) return;
        if (type === "leave" || !confirm("Leave without saving your season changes?")) cancel();
    });

    onMount(() => document.getElementById("season-name")?.focus({ preventScroll: true }));

    const lastDate = (): string => draft.phases.at(-1)?.end ?? draft.competition.date;

    /** Its milestones may still matter, so they stay in the draft for the editor to move or remove. */
    function removePhase(i: number): void {
        const [removed] = draft.phases.splice(i, 1);
        draft.unplaced.push(...removed!.milestones);
    }

    /** Rows stay put while a date is being typed, so say where the milestone will land. */
    function moveNote(date: string, home?: TRAPI.Season["phases"][number]): string | null {
        if (!date) return null;
        const phase = phaseOn(draft.phases, date);
        if (!phase) return "Outside every phase, so it won't show on the roadmap.";
        return phase === home ? null : `Moves to ${phase.name || "another phase"} when you save.`;
    }
</script>

{#snippet milestoneRows(list: TRAPI.Season["milestones"], home?: TRAPI.Season["phases"][number])}
    {#each list as milestone, i (i)}
        {@const note = moveNote(milestone.date, home)}
        {@const label = milestone.title || `milestone ${i + 1}`}
        <li class="rounded-md bg-muted/60 px-3 py-2">
            <div class="flex flex-wrap items-center gap-2">
                <Checkbox aria-label="{label} done" bind:checked={milestone.done} />
                <Input class="bg-card grow basis-40 w-auto" aria-label="Milestone title" placeholder="Milestone" bind:value={milestone.title} required />
                <Input class="bg-card w-40" type="date" aria-label="{label} date" bind:value={milestone.date} required />
                <Button type="button" variant="ghost" size="icon" aria-label="Remove {label}" onclick={() => list.splice(i, 1)}><Trash /></Button>
            </div>
            {#if note}<p class="mt-1.5 text-xs text-muted-foreground" role="status">{note}</p>{/if}
        </li>
    {/each}
{/snippet}

<form id="season-form" class="mt-6" hidden={Boolean(addingTo)} onsubmit={save}>
    <p class="mb-3 text-sm" class:text-stop={problem} class:text-muted-foreground={!problem} role="status">{problem ?? "Editing the season. The timeline above follows your changes, and season changes save when you press Save season."}</p>
    <div class="grid gap-4 rounded-lg border bg-card p-5 @2xl:p-6 @2xl:grid-cols-[1fr_1fr_auto]">
        <div class="grid gap-2">
            <Label for="season-name">Season</Label>
            <Input id="season-name" bind:value={draft.name} required />
        </div>
        <div class="grid gap-2">
            <Label for="season-competition">Competition</Label>
            <Input id="season-competition" bind:value={draft.competition.name} required />
        </div>
        <div class="grid gap-2">
            <Label for="season-competition-date">Competition date</Label>
            <Input id="season-competition-date" type="date" bind:value={draft.competition.date} required />
        </div>
    </div>

    <ol class="mt-4 space-y-4">
        {#each draft.phases as phase, i (i)}
            {@const label = phase.name || `phase ${i + 1}`}
            <li class="rounded-lg border bg-card p-5 @2xl:p-6" class:border-secondary={states[i] === "current"} class:border-2={states[i] === "current"}>
                <div class="flex flex-wrap items-center gap-2">
                    <span class="font-display text-xl font-semibold text-muted-foreground tabular-nums" aria-hidden="true">{i + 1}</span>
                    <Input class="grow basis-48 w-auto font-semibold" aria-label="Phase {i + 1} name" placeholder="Phase name" bind:value={phase.name} required />
                    <Input class="w-40" type="date" aria-label="{label} start" bind:value={phase.start} required />
                    <span class="text-muted-foreground" aria-hidden="true">–</span>
                    <Input class="w-40" type="date" aria-label="{label} end" bind:value={phase.end} required />
                    <Button type="button" variant="ghost" size="icon" aria-label="Remove {label}" onclick={() => removePhase(i)}><Trash /></Button>
                </div>
                <Input class="mt-2" aria-label="{label} summary" placeholder="What happens in this phase" bind:value={phase.summary} />

                <ul class="mt-4 grid gap-2" aria-label="{label} milestones">{@render milestoneRows(phase.milestones, phase)}</ul>
                <Button type="button" variant="ghost" class="mt-2" onclick={() => phase.milestones.push({ title: "", date: phase.start, done: false })}><Plus /> Add milestone</Button>

                {#if landing[i]?.length}
                    <div class="mt-4 rounded-md border divide-y">
                        {#each landing[i] as project (project.id)}
                            <ProjectRow {project} />
                        {/each}
                    </div>
                {:else}
                    <p class="mt-4 text-sm text-muted-foreground">No roadmap projects are due in this phase.</p>
                {/if}
                <Button id="add-projects-{i}" type="button" variant="ghost" class="mt-2" disabled={!phase.start || !phase.end || phase.end < phase.start} onclick={() => openPicker(i)}><Plus /> Add projects</Button>
            </li>
        {/each}
    </ol>

    {#if draft.unplaced.length}
        <section class="mt-4 rounded-lg border border-dashed bg-card p-5 @2xl:p-6" aria-labelledby="unplaced-heading">
            <h2 id="unplaced-heading" class="text-lg font-semibold">Milestones without a phase</h2>
            <p class="mt-1 text-sm text-muted-foreground">Change a date to move one into a phase, or remove it.</p>
            <ul class="mt-4 grid gap-2">{@render milestoneRows(draft.unplaced)}</ul>
        </section>
    {/if}

    <Button type="button" variant="outline" class="mt-4" onclick={() => draft.phases.push({ name: "", summary: "", start: lastDate(), end: lastDate(), milestones: [] })}><Plus /> Add phase</Button>

    {#if showBar}
        <div class="sticky bottom-4 z-10 mt-6 flex flex-wrap items-center justify-end gap-2 rounded-lg border bg-card p-3 shadow-lg">
            <p class="grow text-sm" class:text-stop={problem} class:text-muted-foreground={!problem}>{problem ?? "Editing the season."}</p>
            <Button type="button" variant="outline" onclick={onClose}>Cancel</Button>
            <Button type="submit" disabled={blocked}>Save season</Button>
        </div>
    {/if}
</form>

{#if addingTo}
    <AddProjects phase={addingTo} here={landing[addTo!] ?? []} options={addable} {sample} onBack={closePicker} onAdd={onAddProjects} onNew={() => (creating = true)} />
    <ProjectDialog
        open={creating}
        deadline={addingTo.end.slice(0, 10)}
        onClose={() => (creating = false)}
        onSubmit={async project => {
            const created = await onCreateProject(project);
            if (created) closePicker();
            return created;
        }}
    />
{/if}
