<script lang="ts">
    import Ellipsis from "@lucide/svelte/icons/ellipsis";
    import Pencil from "@lucide/svelte/icons/pencil";
    import Save from "@lucide/svelte/icons/save";
    import Settings from "@lucide/svelte/icons/settings";

    import { Button } from "$lib/components/ui/button";
    import {
        DropdownMenuContent,
        DropdownMenu,
        DropdownMenuItem,
        DropdownMenuTrigger
    } from "$lib/components/ui/dropdown-menu";
    import { Input } from "$lib/components/ui/input";
    import {
        Tabs,
        TabsContent,
        TabsList,
        TabsTrigger
    } from "$lib/components/ui/tabs";

    import MyTasks from "$lib/components/pages/projects/kanban/MyTasks.svelte";
    import KanbanBoard from "$lib/components/pages/projects/kanban/KanbanBoard.svelte";
    import { type ProjectState, ProjectTabs, ViewMode } from "$lib/components/pages/projects/kanban/helpers";

    import { ProjectTaskPriority } from "@/common/config/enums.ts";

    let data = $state<ProjectState>({
        title: "MP - General",
        tab: ProjectTabs.Overview,
        viewMode: ViewMode.Table,
        filter: "",
        columns: [
            {
                id: "0",
                projectId: 0,
                title: "Test",
                color: 0x1e90ff,
                tasks: [
                    { id: "0", projectId: 0, columnId: "0", authorId: "DamienVesper", title: "Finish the Member Portal", priority: ProjectTaskPriority.Medium, completed: false, createdAt: "", updatedAt: "" }
                ]
            },
            {
                id: "1",
                projectId: 0,
                title: "Test",
                color: 0xffa500,
                tasks: [
                    { id: "1", projectId: 0, columnId: "1", authorId: "blazeninja1", title: "Exist", priority: ProjectTaskPriority.Low, completed: true, createdAt: "", updatedAt: "" }
                ]
            },
            {
                id: "2",
                projectId: 0,
                title: "Test",
                color: 0x663399,
                tasks: [
                    { id: "2", projectId: 0, columnId: "2", authorId: "rickyxliang", title: "Finish Backend", priority: ProjectTaskPriority.High, completed: false, createdAt: "", updatedAt: "" }
                ]
            }
        ]
    });

    let titleState = $state({
        editing: false,
        draftTitle: "MP - General"
    });

    const tasks = $derived(data.columns.flatMap(col => col.tasks));
</script>
<div class="absolute w-full xl:h-screen bg-[#f3d2fa]">
    <div class="xl:mt-16.75 bg-body"></div>
    <div class="flex items-center gap-2 px-8 bg-body pt-4" class:pb-2={titleState.editing} class:pb-3={!titleState.editing}>
        {#if !titleState.editing}
            <h1 class="text-2xl">{data.title}</h1>
            <Button class="opacity-0 hover:opacity-100 focus-visible:opacity-100" variant="ghost" size="icon-sm" aria-label="Edit title" onclick={() => (titleState = { editing: true, draftTitle: data.title })}>
                <Pencil />
            </Button>
        {:else}
            <Input class="w-auto" bind:value={titleState.draftTitle} />
            <Button size="icon-sm" aria-label="Save title" onclick={() => (data.title = titleState.draftTitle, titleState.editing = false)}>
                <Save />
            </Button>
        {/if}
        <div class="grow"></div>
        <DropdownMenu>
            <DropdownMenuTrigger>
                {#snippet child({ props })}
                    <Button {...props} variant="ghost" size="icon-sm" aria-label="Project options">
                        <Ellipsis />
                    </Button>
                {/snippet}
            </DropdownMenuTrigger>
            <DropdownMenuContent align="end">
                <!-- No /projects/[id]/settings route exists yet. -->
                <DropdownMenuItem disabled>
                    <Settings />
                    Settings
                </DropdownMenuItem>
            </DropdownMenuContent>
        </DropdownMenu>
    </div>
    <Tabs class="gap-0 bg-body" bind:value={data.tab}>
        <div id="tabs-separator" class="w-full">
            <TabsList class="px-8 py-0 bg-transparent">
                {#each Object.values(ProjectTabs) as value, i (i)}
                    <TabsTrigger class="h-full rounded-none rounded-t-md shadow-none! border-0 border-t-2 border-x-2 data-[state=active]:border-primary data-[state=active]:shadow-none cursor-pointer" {value}>{value}</TabsTrigger>
                {/each}
            </TabsList>
        </div>
        <TabsContent class="bg-[#f3d2fa] p-4" value={ProjectTabs.Overview}>
            <KanbanBoard
                bind:filter={data.filter}
                bind:viewMode={data.viewMode}
                columns={data.columns}
            />
        </TabsContent>
        <TabsContent class="bg-[#f3d2fa] p-4" value={ProjectTabs.MyTasks}>
            <MyTasks
                bind:filter={data.filter}
                bind:viewMode={data.viewMode}
                tab={data.tab}
                {tasks}
            />
        </TabsContent>
    </Tabs>
</div>

<style>
    #tabs-separator {
        box-shadow: inset -1px -2px 0 0 var(--primary);
    }
</style>
