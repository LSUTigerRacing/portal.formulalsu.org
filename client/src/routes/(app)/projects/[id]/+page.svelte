<script lang="ts">
    import { invalidateAll } from "$app/navigation";
    import { page } from "$app/state";
    import ChevronLeft from "@lucide/svelte/icons/chevron-left";
    import Search from "@lucide/svelte/icons/search";

    import { Input } from "$lib/components/ui/input";
    import { Switch } from "$lib/components/ui/switch";
    import { Label } from "$lib/components/ui/label";

    import PageHeader from "$lib/components/layout/PageHeader.svelte";
    import KanbanBoard from "$lib/components/pages/projects/kanban/KanbanBoard.svelte";
    import TaskList from "$lib/components/pages/projects/kanban/TaskList.svelte";
    import TaskSheet from "$lib/components/pages/projects/kanban/TaskSheet.svelte";
    import { ViewMode } from "$lib/components/pages/projects/kanban/helpers.ts";

    import { api } from "$lib/modules/API";
    import { saveChange, type SaveArgs } from "$lib/save.ts";

    import { ProjectTaskPriority } from "@/common/config/enums.ts";

    import type { TRAPI } from "@/common/typings/api.ts";

    const { data } = $props();

    // A local copy of the board, so moves and new tasks show up immediately.
    let columns = $state<TRAPI.ProjectColumn[]>([]);
    $effect.pre(() => {
        columns = structuredClone(data.project.columns);
    });

    let view = $state(ViewMode.Board);
    let query = $state("");
    let mineOnly = $state(false);
    // Links from Home carry ?task= so the task opens straight away.
    let openTaskId = $state(page.url.searchParams.get("task") ?? undefined);

    const matches = (task: TRAPI.ProjectTask): boolean =>
        task.title.toLowerCase().includes(query.trim().toLowerCase())
        && (!mineOnly || Boolean(task.assignees?.some(assignee => assignee.name === data.me.name)));

    const shown = $derived(columns.map(column => ({ ...column, tasks: column.tasks.filter(matches) })));
    const total = $derived(columns.reduce((sum, column) => sum + column.tasks.length, 0));
    const openTask = $derived(columns.flatMap(column => column.tasks).find(task => task.id === openTaskId));

    const change = (...args: SaveArgs): Promise<boolean> => saveChange(data.sample, ...args);

    /** The last column counts as done, here and in the API (TaskService.IsDoneColumnAsync). */
    const isDone = (columnId: string): boolean => columns.at(-1)?.id === columnId;

    /** Move a task between columns on the page only. A task is completed exactly when it's in the last column. */
    function relocate(taskId: string, columnId: string): void {
        const from = columns.find(column => column.tasks.some(task => task.id === taskId));
        const to = columns.find(column => column.id === columnId);
        if (!from || !to || from === to) return;
        const index = from.tasks.findIndex(task => task.id === taskId);
        const [task] = from.tasks.splice(index, 1);
        to.tasks.push({ ...task!, columnId, completed: isDone(columnId) });
    }

    function addTask(columnId: string, title: string): void {
        void change(
            async () => {
                await api.createProjectTask(data.project.id, columnId, { title });
                // The server assigns the task's ID, so reload the board rather than guess it.
                await invalidateAll();
            },
            () => {
                if (!data.sample) return;
                columns.find(column => column.id === columnId)?.tasks.push({
                    id: crypto.randomUUID(),
                    projectId: data.project.id,
                    columnId,
                    authorId: data.me.id,
                    assignees: [{ name: data.me.name, avatar: data.me.avatar }],
                    title,
                    priority: ProjectTaskPriority.Medium,
                    completed: isDone(columnId),
                    createdAt: new Date().toISOString(),
                    updatedAt: new Date().toISOString()
                });
            },
            "Task added"
        );
    }

    function moveTask(taskId: string, columnId: string): void {
        void change(
            () => api.updateProjectTask(taskId, { columnId }),
            () => relocate(taskId, columnId),
            `Moved to ${columns.find(column => column.id === columnId)?.title}`
        );
    }

    /** "Mark as done" moves the task to the last column; "Reopen" moves it back to the first. */
    function toggleTask(taskId: string): void {
        const task = columns.flatMap(column => column.tasks).find(t => t.id === taskId);
        if (!task) return;
        const completed = !task.completed;
        const columnId = (completed ? columns.at(-1) : columns[0])!.id;
        void change(
            () => api.updateProjectTask(taskId, { completed, columnId }),
            () => {
                task.completed = completed;
                relocate(taskId, columnId);
            },
            completed ? "Marked as done" : "Reopened"
        );
    }
</script>

<a href="/projects" class="inline-flex items-center gap-1 text-sm font-medium text-muted-foreground hover:text-foreground mb-3 rounded-sm">
    <ChevronLeft class="size-4" aria-hidden="true" /> Projects
</a>

<PageHeader
    title={data.project.title}
    description="{data.project.status}, {data.project.priority.toLowerCase()} priority. {total} {total === 1 ? "task" : "tasks"}."
    sample={data.sample}
/>

<div class="flex flex-col gap-3 md:flex-row md:items-center mb-5">
    <div role="group" aria-label="View" class="inline-flex w-fit rounded-md border bg-card p-0.5">
        {#each Object.values(ViewMode) as mode (mode)}
            <button
                type="button"
                class="rounded-[5px] px-3 py-1.5 text-sm font-medium"
                class:bg-primary={view === mode}
                class:text-primary-foreground={view === mode}
                class:hover:bg-accent={view !== mode}
                aria-pressed={view === mode}
                onclick={() => (view = mode)}
            >{mode}</button>
        {/each}
    </div>
    <label class="relative md:w-64">
        <span class="sr-only">Filter tasks</span>
        <Search class="absolute left-3 top-1/2 -translate-y-1/2 size-4 text-muted-foreground" aria-hidden="true" />
        <Input class="ps-9 bg-card" type="search" placeholder="Filter tasks" bind:value={query} autocomplete="off" />
    </label>
    <div class="flex items-center gap-2">
        <Switch id="mine-only" bind:checked={mineOnly} />
        <Label for="mine-only">Only my tasks</Label>
    </div>
</div>

{#if view === ViewMode.Board}
    <KanbanBoard columns={shown} onOpen={id => (openTaskId = id)} onAdd={addTask} />
{:else}
    <TaskList columns={shown} onOpen={id => (openTaskId = id)} />
{/if}

<TaskSheet
    task={openTask}
    {columns}
    onClose={() => (openTaskId = undefined)}
    onMove={moveTask}
    onToggle={toggleTask}
/>
