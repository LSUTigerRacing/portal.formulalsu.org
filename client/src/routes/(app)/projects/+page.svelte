<script lang="ts">
    import { invalidateAll } from "$app/navigation";
    import ChevronRight from "@lucide/svelte/icons/chevron-right";
    import Search from "@lucide/svelte/icons/search";

    import { Button } from "$lib/components/ui/button";
    import { Input } from "$lib/components/ui/input";
    import { Label } from "$lib/components/ui/label";
    import { NativeSelect, NativeSelectOption } from "$lib/components/ui/native-select";
    import { Switch } from "$lib/components/ui/switch";

    import PageHeader from "$lib/components/layout/PageHeader.svelte";
    import { projectColumns } from "$lib/components/pages/projects/dashboard/helpers.ts";
    import ProjectRow from "$lib/components/pages/projects/dashboard/ProjectRow.svelte";
    import ProjectDialog, { type ProjectDraft } from "$lib/components/pages/projects/ProjectDialog.svelte";

    import { api } from "$lib/modules/API";
    import { canCreateProjects, systemOf } from "$lib/permissions";
    import { sampleMembers } from "$lib/sample";
    import { saveChange } from "$lib/save.ts";

    import { ProjectStatus, System } from "@/common/config/enums.ts";

    const { data } = $props();

    let query = $state("");
    let system = $state<System | "">("");
    let mineOnly = $state(false);
    let creating = $state(false);

    // The page's copy, so sample-mode additions show; a reload (new `data`) replaces it.
    let projects = $derived(data.projects);

    const visible = $derived(
        projects
            .filter(project =>
                (!system || systemOf(project.subsystem) === system)
                && (!mineOnly || project.users.some(user => user.id === data.me.id))
                && project.title.toLowerCase().includes(query.trim().toLowerCase()))
            // Soonest due first; no due date goes last.
            .toSorted((a, b) => (a.deadline ? Date.parse(a.deadline) : Infinity) - (b.deadline ? Date.parse(b.deadline) : Infinity) || 0)
    );

    // What's being worked on first, what's finished last.
    const groups = $derived(
        [ProjectStatus.Active, ProjectStatus.OnHold, ProjectStatus.Draft, ProjectStatus.Completed]
            .map(status => ({ status, projects: visible.filter(project => project.status === status) }))
            .filter(group => group.projects.length)
    );
    /** Finished projects stay folded away, unless someone is searching or they're all there is. */
    const startsOpen = (status: ProjectStatus): boolean =>
        status !== ProjectStatus.Completed || query.trim() !== "" || groups.length === 1;

    const create = (draft: ProjectDraft): Promise<boolean> =>
        saveChange(
            data.sample,
            async () => {
                await api.createProject(draft);
                // The server assigns the ID, so reload the list rather than guess it.
                await invalidateAll();
            },
            () => {
                if (!data.sample) return;
                const { members, ...project } = draft;
                projects = [...projects, { ...project, id: Date.now(), progress: 0, users: sampleMembers([data.me.email, ...members]) }];
            },
            `Created ${draft.title}`
        );
</script>

<PageHeader title="Projects" description="Every subsystem project this season. Open one to see its board." sample={data.sample}>
    {#snippet actions()}
        {#if canCreateProjects(data.me)}<Button onclick={() => (creating = true)}>New project</Button>{/if}
    {/snippet}
</PageHeader>

<div class="flex flex-wrap items-center gap-3 mb-4">
    <label class="relative w-full @lg:w-72">
        <span class="sr-only">Search projects</span>
        <Search class="absolute left-3 top-1/2 -translate-y-1/2 size-4 text-muted-foreground" aria-hidden="true" />
        <Input class="ps-9 bg-card" type="search" placeholder="Search by name" bind:value={query} autocomplete="off" />
    </label>
    <div class="grow @lg:grow-0 @lg:w-40">
        <NativeSelect aria-label="System" bind:value={system} class="bg-card">
            <NativeSelectOption value="">All systems</NativeSelectOption>
            {#each Object.values(System) as s (s)}
                <NativeSelectOption value={s}>{s}</NativeSelectOption>
            {/each}
        </NativeSelect>
    </div>
    <div class="flex items-center gap-2 @lg:ms-auto">
        <Switch id="my-projects" bind:checked={mineOnly} />
        <Label for="my-projects" class="whitespace-nowrap">Only mine</Label>
    </div>
</div>

{#if visible.length}
    <div class="@container rounded-lg border bg-card divide-y overflow-hidden">
        <!-- Headings only when the rows are wide enough to be columns. Screen readers get each fact in the row itself. -->
        <div class="hidden @3xl:flex gap-x-6 px-5 py-2.5 text-xs font-medium text-muted-foreground" aria-hidden="true">
            <span class="grow">Project</span>
            <span class={projectColumns.priority}>Priority</span>
            <span class={projectColumns.progress}>Progress</span>
            <span class={projectColumns.due}>Due</span>
            <span class="text-end {projectColumns.members}">Members</span>
        </div>
        {#each groups as group (group.status)}
            <details class="group" open={startsOpen(group.status)}>
                <summary class="flex items-center gap-2 px-5 py-2.5 bg-muted/50 hover:bg-muted text-sm font-semibold cursor-pointer list-none [&::-webkit-details-marker]:hidden focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring">
                    <ChevronRight class="size-4 text-muted-foreground transition-transform group-open:rotate-90" aria-hidden="true" />
                    {group.status}
                    <span class="font-normal tabular-nums text-muted-foreground">{group.projects.length}</span>
                </summary>
                <ul class="border-t divide-y">
                    {#each group.projects as project (project.id)}
                        <li><ProjectRow {project} showStatus={false} /></li>
                    {/each}
                </ul>
            </details>
        {/each}
    </div>
{:else if projects.length}
    <div class="rounded-lg border border-dashed p-10 text-center">
        <p class="font-semibold">No projects match</p>
        <p class="text-muted-foreground">Try another filter or clear the search.</p>
        <Button variant="outline" class="mt-4" onclick={() => { query = ""; system = ""; mineOnly = false; }}>Clear filters</Button>
    </div>
{:else}
    <div class="rounded-lg border border-dashed p-10 text-center">
        <p class="font-semibold">No projects yet</p>
        {#if canCreateProjects(data.me)}
            <p class="text-muted-foreground">Create the first project for your subsystem.</p>
            <Button class="mt-4" onclick={() => (creating = true)}>New project</Button>
        {:else}
            <p class="text-muted-foreground">Your leads create projects. Ask one if yours is missing.</p>
        {/if}
    </div>
{/if}

<ProjectDialog open={creating} onClose={() => (creating = false)} onSubmit={create} />
