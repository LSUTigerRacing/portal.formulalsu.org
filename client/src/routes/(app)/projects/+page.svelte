<script lang="ts">
    import { invalidateAll } from "$app/navigation";
    import Search from "@lucide/svelte/icons/search";

    import { Button } from "$lib/components/ui/button";
    import { Input } from "$lib/components/ui/input";
    import { Label } from "$lib/components/ui/label";
    import { NativeSelect, NativeSelectOption } from "$lib/components/ui/native-select";
    import { Switch } from "$lib/components/ui/switch";

    import PageHeader from "$lib/components/layout/PageHeader.svelte";
    import ProjectRow from "$lib/components/pages/projects/dashboard/ProjectRow.svelte";
    import ProjectDialog, { type ProjectDraft } from "$lib/components/pages/projects/ProjectDialog.svelte";

    import { api } from "$lib/modules/API";
    import { canCreateProjects, systemOf } from "$lib/permissions";
    import { sampleMembers } from "$lib/sample";
    import { saveChange } from "$lib/save.ts";

    import { ProjectStatus, System } from "@/common/config/enums.ts";

    const { data } = $props();

    let query = $state("");
    let status = $state<ProjectStatus | "All">("All");

    let system = $state<System | "">("");
    let mineOnly = $state(false);
    let creating = $state(false);

    // The page's copy, so sample-mode additions show; a reload (new `data`) replaces it.
    let projects = $derived(data.projects);

    const statuses = ["All", ProjectStatus.Active, ProjectStatus.OnHold, ProjectStatus.Draft, ProjectStatus.Completed] as const;
    const count = (value: (typeof statuses)[number]): number =>
        value === "All" ? projects.length : projects.filter(project => project.status === value).length;

    const visible = $derived(
        projects.filter(project =>
            (status === "All" || project.status === status)
            && (!system || systemOf(project.subsystem) === system)
            && (!mineOnly || project.users.some(user => user.id === data.me.id))
            && project.title.toLowerCase().includes(query.trim().toLowerCase()))
    );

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

<div class="flex flex-col gap-3 @4xl:flex-row @4xl:items-center @4xl:justify-between mb-4">
    <div role="group" aria-label="Filter by status" class="flex flex-wrap gap-1">
        {#each statuses as value (value)}
            <button
                type="button"
                class="rounded-full px-3 py-1.5 text-sm font-medium border transition-colors"
                class:bg-primary={status === value}
                class:text-primary-foreground={status === value}
                class:border-primary={status === value}
                class:bg-card={status !== value}
                class:hover:bg-accent={status !== value}
                aria-pressed={status === value}
                onclick={() => (status = value)}
            >
                {value} <span class="tabular-nums opacity-70">{count(value)}</span>
            </button>
        {/each}
    </div>
    <div class="flex flex-col @lg:flex-row @lg:items-center gap-3">
        <div class="flex items-center gap-2">
            <Switch id="my-projects" bind:checked={mineOnly} />
            <Label for="my-projects" class="whitespace-nowrap">Only mine</Label>
        </div>
        <div class="shrink-0 @lg:w-40">
            <NativeSelect aria-label="System" bind:value={system} class="bg-card">
                <NativeSelectOption value="">All systems</NativeSelectOption>
                {#each Object.values(System) as s (s)}
                    <NativeSelectOption value={s}>{s}</NativeSelectOption>
                {/each}
            </NativeSelect>
        </div>
        <label class="relative @lg:w-48 @lg:grow">
            <span class="sr-only">Search projects</span>
            <Search class="absolute left-3 top-1/2 -translate-y-1/2 size-4 text-muted-foreground" aria-hidden="true" />
            <Input class="ps-9 bg-card" type="search" placeholder="Search by name" bind:value={query} autocomplete="off" />
        </label>
    </div>
</div>

{#if visible.length}
    <ul class="rounded-lg border bg-card divide-y">
        {#each visible as project (project.id)}
            <li><ProjectRow {project} /></li>
        {/each}
    </ul>
{:else if projects.length}
    <div class="rounded-lg border border-dashed p-10 text-center">
        <p class="font-semibold">No projects match</p>
        <p class="text-muted-foreground">Try another filter or clear the search.</p>
        <Button variant="outline" class="mt-4" onclick={() => { query = ""; status = "All"; system = ""; mineOnly = false; }}>Clear filters</Button>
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
