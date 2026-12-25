<script lang="ts">
    import { toast } from "svelte-sonner";

    import { canCreateProjects } from "$lib/permissions";
    import Search from "@lucide/svelte/icons/search";

    import { Button } from "$lib/components/ui/button";
    import { Dialog } from "$lib/components/ui/dialog";
    import { Input } from "$lib/components/ui/input";

    import PageHeader from "$lib/components/layout/PageHeader.svelte";
    import ProjectRow from "$lib/components/pages/projects/dashboard/ProjectRow.svelte";
    import type { NewProjectProps } from "$lib/components/pages/projects/dashboard/helpers";

    import { ProjectStatus } from "@/common/config/enums.ts";

    const { data } = $props();

    let query = $state("");
    let status = $state<ProjectStatus | "All">("All");

    // The form brings a calendar and select menus most visits never use, so it loads when someone goes to open it.
    type NewProjectForm = [
        typeof import("$lib/components/pages/projects/dashboard/NewProjectModal.svelte"),
        typeof import("$lib/components/pages/projects/dashboard/helpers")
    ];
    const loadNewProject = (): Promise<NewProjectForm> => Promise.all([
        import("$lib/components/pages/projects/dashboard/NewProjectModal.svelte"),
        import("$lib/components/pages/projects/dashboard/helpers")
    ]);
    let NewProjectModal = $state.raw<NewProjectForm[0]["default"]>();
    let newProjectData = $state<NewProjectProps>();
    let newProjectModalOpen = $state(false);

    const statuses = ["All", ProjectStatus.Active, ProjectStatus.OnHold, ProjectStatus.Draft, ProjectStatus.Completed] as const;
    const count = (value: (typeof statuses)[number]): number =>
        value === "All" ? data.projects.length : data.projects.filter(project => project.status === value).length;

    const visible = $derived(
        data.projects.filter(project =>
            (status === "All" || project.status === status)
            && project.title.toLowerCase().includes(query.trim().toLowerCase()))
    );

    async function openNewProject(): Promise<void> {
        try {
            const [modal, { initialNewProjectData }] = await loadNewProject();
            NewProjectModal = modal.default;
            newProjectData = initialNewProjectData();
            newProjectModalOpen = true;
        } catch {
            toast.error("Couldn't open the form. Check your connection and try again.");
        }
    }

    /** Start loading on hover, so the form is usually ready by the click. A failure here shows on the click. */
    const preloadNewProject = (): void => void loadNewProject().catch(() => {});
</script>

<PageHeader title="Projects" description="Every subsystem project this season. Open one to see its board." sample={data.sample}>
    {#snippet actions()}
        {#if canCreateProjects(data.me)}<Button onclick={openNewProject} onpointerenter={preloadNewProject}>New project</Button>{/if}
    {/snippet}
</PageHeader>

<div class="flex flex-col gap-3 md:flex-row md:items-center md:justify-between mb-4">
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
    <label class="relative md:w-72">
        <span class="sr-only">Search projects</span>
        <Search class="absolute left-3 top-1/2 -translate-y-1/2 size-4 text-muted-foreground" aria-hidden="true" />
        <Input class="ps-9 bg-card" type="search" placeholder="Search by name" bind:value={query} autocomplete="off" />
    </label>
</div>

{#if visible.length}
    <ul class="rounded-lg border bg-card divide-y">
        {#each visible as project (project.id)}
            <li><ProjectRow {project} /></li>
        {/each}
    </ul>
{:else if data.projects.length}
    <div class="rounded-lg border border-dashed p-10 text-center">
        <p class="font-semibold">No projects match</p>
        <p class="text-muted-foreground">Try another status or clear the search.</p>
        <Button variant="outline" class="mt-4" onclick={() => { query = ""; status = "All"; }}>Clear filters</Button>
    </div>
{:else}
    <div class="rounded-lg border border-dashed p-10 text-center">
        <p class="font-semibold">No projects yet</p>
        {#if canCreateProjects(data.me)}
            <p class="text-muted-foreground">Create the first project for your subsystem.</p>
            <Button class="mt-4" onclick={openNewProject} onpointerenter={preloadNewProject}>New project</Button>
        {:else}
            <p class="text-muted-foreground">Your leads create projects. Ask one if yours is missing.</p>
        {/if}
    </div>
{/if}

<Dialog bind:open={newProjectModalOpen}>
    {#if NewProjectModal && newProjectData}
        <NewProjectModal bind:data={newProjectData} bind:newProjectModalOpen />
    {/if}
</Dialog>
