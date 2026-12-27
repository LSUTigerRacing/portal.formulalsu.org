<script lang="ts" module>
    import type { API } from "$lib/modules/API";
    import type { Unpacked } from "$lib/utils";

    export type RoadmapProject = Unpacked<Awaited<ReturnType<API["fetchProjects"]>>["data"]>;
</script>

<script lang="ts">
    import ArrowLeft from "@lucide/svelte/icons/arrow-left";
    import Search from "@lucide/svelte/icons/search";
    import { onMount } from "svelte";

    import { Button } from "$lib/components/ui/button";
    import { Checkbox } from "$lib/components/ui/checkbox";
    import { Input } from "$lib/components/ui/input";
    import { NativeSelect, NativeSelectOption } from "$lib/components/ui/native-select";

    import PageHeader from "$lib/components/layout/PageHeader.svelte";
    import DueLabel from "$lib/components/pages/dashboard/DueLabel.svelte";
    import AvatarStack from "$lib/components/pages/projects/AvatarStack.svelte";
    import { statusTone, subsystemTone } from "$lib/components/pages/projects/dashboard/helpers.ts";
    import { priorityTone } from "$lib/components/pages/projects/kanban/helpers.ts";

    import { within, type SeasonDraft } from "$lib/config/season-draft";
    import { systemOf } from "$lib/permissions";
    import { formatDate } from "$lib/utils";

    import { ProjectStatus, System } from "@/common/config/enums.ts";

    /**
     * A full page for putting projects in a phase. A project is in the phase its due date falls in, so adding one sets
     * that date and counts it toward the roadmap.
     */
    const { phase, here, options, sample, onBack, onAdd, onNew }: {
        phase: SeasonDraft["phases"][number]
        /** Projects already in the phase. */
        here: RoadmapProject[]
        /** Projects the member may change that aren't in the phase. `place` is the phase each is in now, if any. */
        options: Array<RoadmapProject & { place?: string }>
        sample: boolean
        onBack: () => void
        onAdd: (projects: Array<{ id: number, deadline: string }>) => Promise<boolean>
        /** Create one instead. */
        onNew: () => void
    } = $props();

    const name = $derived(phase.name || "this phase");
    const [start, end] = $derived([phase.start.slice(0, 10), phase.end.slice(0, 10)]);

    /** Due dates to pick from: the phase's milestones and its last day, one entry per day. */
    const shortcuts = $derived.by(() => {
        const titles = new Map<string, string>();
        for (const { title, date } of phase.milestones) {
            const day = date.slice(0, 10);
            if (within(day, phase)) titles.set(day, [titles.get(day), title || "Untitled"].filter(Boolean).join(" and "));
        }
        if (!titles.has(end)) titles.set(end, "End of phase");
        return [...titles].map(([date, title]) => ({ title, date })).toSorted((a, b) => a.date.localeCompare(b.date));
    });

    let query = $state("");
    let system = $state<System | "">("");

    /** The new due date of each ticked project, by project ID. */
    const picked = $state<Record<number, string>>({});
    const chosen = $derived(options.filter(({ id }) => id in picked));
    const badDate = $derived(chosen.find(({ id }) => !within(picked[id]!, phase)));

    /** A ticked project keeps its own due date if that already fits (it was only off the roadmap). */
    function toggle(project: RoadmapProject, on: boolean): void {
        if (on) picked[project.id] = within(project.deadline, phase) ? project.deadline.slice(0, 10) : end;
        else delete picked[project.id];
    }

    // Ticked projects stay listed whatever the filters say, so nothing is added unseen.
    const visible = $derived(
        options
            .filter(project =>
                project.id in picked
                || ((!system || systemOf(project.subsystem) === system)
                    && project.title.toLowerCase().includes(query.trim().toLowerCase())))
            .toSorted((a, b) => a.deadline.localeCompare(b.deadline))
    );
    const groups = $derived(
        [
            { title: "Not on the roadmap yet", projects: visible.filter(project => !project.onRoadmap) },
            { title: "On the roadmap elsewhere", projects: visible.filter(project => project.onRoadmap) }
        ].filter(group => group.projects.length)
    );

    let saving = $state(false);
    async function submit(event: SubmitEvent): Promise<void> {
        event.preventDefault();
        if (!chosen.length || badDate) return;
        saving = true;
        if (await onAdd(chosen.map(({ id }) => ({ id, deadline: picked[id]! })))) onBack();
        saving = false;
    }

    onMount(() => document.getElementById("back-to-season")?.focus({ preventScroll: true }));
</script>

{#snippet tag(text: string, tone: string)}
    <span class="inline-flex w-fit rounded-full px-2.5 py-0.5 text-xs font-semibold whitespace-nowrap {tone}">{text}</span>
{/snippet}

<Button id="back-to-season" variant="ghost" class="-ms-3 mb-2 text-muted-foreground" onclick={onBack}><ArrowLeft /> Back to editing the season</Button>
<PageHeader title="Add projects to {name}" description="Tick the projects to add and set when each is due. They save right away, separately from the season." {sample}>
    {#snippet actions()}<Button variant="outline" onclick={onNew}>Create a new project</Button>{/snippet}
</PageHeader>

<section class="grid gap-5 rounded-lg border bg-card p-5 @2xl:grid-cols-3" aria-label="About {name}">
    <div>
        <h2 class="font-sans text-xs font-medium tracking-normal text-muted-foreground">Phase dates</h2>
        <p class="mt-1 text-sm font-semibold tabular-nums">{formatDate(start)} – {formatDate(end)}</p>
    </div>
    <div>
        <h2 class="font-sans text-xs font-medium tracking-normal text-muted-foreground">Milestones</h2>
        <ul class="mt-1 text-sm">
            {#each phase.milestones as milestone, i (i)}
                <li>{milestone.title || "Untitled"} {#if milestone.date}<span class="text-muted-foreground tabular-nums">{formatDate(milestone.date)}</span>{/if}</li>
            {:else}
                <li class="text-muted-foreground">None yet</li>
            {/each}
        </ul>
    </div>
    <div>
        <h2 class="font-sans text-xs font-medium tracking-normal text-muted-foreground">Already in this phase</h2>
        <ul class="mt-1 text-sm">
            {#each here as project (project.id)}
                <li>{project.title} <span class="text-muted-foreground tabular-nums">{formatDate(project.deadline)}</span></li>
            {:else}
                <li class="text-muted-foreground">None yet</li>
            {/each}
        </ul>
    </div>
</section>

{#if options.length}
    <div class="mt-6 flex flex-col gap-3 @lg:flex-row">
        <label class="relative grow">
            <span class="sr-only">Search projects</span>
            <Search class="absolute left-3 top-1/2 -translate-y-1/2 size-4 text-muted-foreground" aria-hidden="true" />
            <Input class="ps-9 bg-card" type="search" placeholder="Search by name" bind:value={query} autocomplete="off" />
        </label>
        <div class="shrink-0 @lg:w-44">
            <NativeSelect aria-label="System" bind:value={system} class="bg-card">
                <NativeSelectOption value="">All systems</NativeSelectOption>
                {#each Object.values(System) as s (s)}
                    <NativeSelectOption value={s}>{s}</NativeSelectOption>
                {/each}
            </NativeSelect>
        </div>
    </div>

    <form onsubmit={submit}>
        {#each groups as group (group.title)}
            <h2 class="mt-6 mb-2 text-lg font-semibold">{group.title} <span class="font-sans text-sm font-medium text-muted-foreground tabular-nums">{group.projects.length}</span></h2>
            <ul class="rounded-lg border bg-card divide-y overflow-hidden">
                {#each group.projects as project (project.id)}
                    {@const on = project.id in picked}
                    <li class="px-5 py-4 {on ? "bg-accent/40" : ""}">
                        <label class="grid cursor-pointer grid-cols-[auto_1fr] items-center gap-x-4 gap-y-3 @3xl:grid-cols-[auto_minmax(0,1.6fr)_minmax(0,1fr)_minmax(0,1fr)_4.5rem]">
                            <Checkbox checked={on} onCheckedChange={checked => toggle(project, checked)} aria-label="Add {project.title}" />
                            <span class="grid min-w-0 gap-2">
                                <span class="font-semibold break-words">{project.title}</span>
                                <span class="flex flex-wrap gap-2">
                                    {@render tag(project.subsystem, subsystemTone(project.subsystem))}
                                    {@render tag(`${project.priority} priority`, priorityTone[project.priority])}
                                    {@render tag(project.status, statusTone[project.status])}
                                </span>
                            </span>
                            <span class="col-start-2 @3xl:col-start-auto grid gap-1 text-sm">
                                <span>{project.onRoadmap ? project.place ? `Now in ${project.place}` : "Now outside every phase" : "Not on the roadmap"}</span>
                                {#if project.status === ProjectStatus.Completed}
                                    <span class="text-xs font-semibold text-muted-foreground">Finished, was due {formatDate(project.deadline)}</span>
                                {:else}
                                    <DueLabel date={project.deadline} />
                                {/if}
                            </span>
                            <span class="col-start-2 @3xl:col-start-auto flex items-center gap-3">
                                <span class="h-1.5 grow rounded-full bg-muted overflow-hidden" aria-hidden="true">
                                    <span class="block h-full rounded-full {project.progress === 100 ? "bg-go" : "bg-primary"}" style:width="{project.progress}%"></span>
                                </span>
                                <span class="w-10 text-end text-sm font-semibold tabular-nums">{project.progress}%<span class="sr-only"> complete</span></span>
                            </span>
                            <span class="col-start-2 @3xl:col-start-auto @3xl:justify-self-end"><AvatarStack people={project.users} max={2} /></span>
                        </label>

                        {#if on}
                            <div class="mt-4 ms-8 flex flex-wrap items-center gap-2">
                                <span class="text-sm font-medium">New due date</span>
                                <Input class="w-40 bg-card" type="date" aria-label="New due date for {project.title}" min={start} max={end} bind:value={picked[project.id]} required />
                                <!-- Fills in the date. The project isn't tied to the milestone afterwards. -->
                                <div class="w-72 max-w-full">
                                    <NativeSelect
                                        class="bg-card"
                                        aria-label="Use a milestone's date for {project.title}"
                                        value={shortcuts.some(({ date }) => date === picked[project.id]) ? picked[project.id] : ""}
                                        onchange={event => (picked[project.id] = event.currentTarget.value)}
                                    >
                                        <NativeSelectOption value="" disabled>Use a milestone's date</NativeSelectOption>
                                        {#each shortcuts as { title, date } (date)}
                                            <NativeSelectOption value={date}>{title}, {formatDate(date)}</NativeSelectOption>
                                        {/each}
                                    </NativeSelect>
                                </div>
                                {#if !within(picked[project.id]!, phase)}<p class="w-full text-xs text-stop" role="status">Pick a date from {formatDate(start)} to {formatDate(end)}.</p>{/if}
                            </div>
                        {/if}
                    </li>
                {/each}
            </ul>
        {:else}
            <div class="mt-6 rounded-lg border border-dashed p-10 text-center">
                <p class="font-semibold">No projects match</p>
                <Button variant="outline" class="mt-4" onclick={() => { query = ""; system = ""; }}>Clear filters</Button>
            </div>
        {/each}

        <div class="sticky bottom-4 z-10 mt-6 flex flex-wrap items-center justify-end gap-2 rounded-lg border bg-card p-3 shadow-lg">
            <p class="grow text-sm {badDate ? "text-stop" : "text-muted-foreground"}">
                {badDate ? `${badDate.title} needs a date in ${name}.` : chosen.length ? chosen.map(project => project.title).join(", ") : "Nothing ticked yet."}
            </p>
            <Button type="button" variant="outline" onclick={onBack}>Cancel</Button>
            <Button type="submit" disabled={!chosen.length || Boolean(badDate) || saving}>{saving ? "Adding…" : chosen.length > 1 ? `Add ${chosen.length} projects` : "Add project"}</Button>
        </div>
    </form>
{:else}
    <div class="mt-6 rounded-lg border border-dashed p-10 text-center">
        <p class="font-semibold">No other projects to add</p>
        <p class="text-muted-foreground">You can add projects from the areas you lead, or create a new one.</p>
        <Button class="mt-4" onclick={onNew}>Create a new project</Button>
    </div>
{/if}
