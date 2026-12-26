<script lang="ts">
    import { goto, invalidateAll } from "$app/navigation";
    import { page } from "$app/state";
    import ChevronLeft from "@lucide/svelte/icons/chevron-left";
    import Plus from "@lucide/svelte/icons/plus";
    import Search from "@lucide/svelte/icons/search";

    import { Button } from "$lib/components/ui/button";
    import { Input } from "$lib/components/ui/input";
    import { Switch } from "$lib/components/ui/switch";
    import { Label } from "$lib/components/ui/label";

    import PageHeader from "$lib/components/layout/PageHeader.svelte";
    import DueLabel from "$lib/components/pages/dashboard/DueLabel.svelte";
    import AvatarStack from "$lib/components/pages/projects/AvatarStack.svelte";
    import ProjectDialog, { type ProjectDraft } from "$lib/components/pages/projects/ProjectDialog.svelte";
    import { statusTone } from "$lib/components/pages/projects/dashboard/helpers.ts";
    import ColumnDialog from "$lib/components/pages/projects/kanban/ColumnDialog.svelte";
    import KanbanBoard from "$lib/components/pages/projects/kanban/KanbanBoard.svelte";
    import TaskList from "$lib/components/pages/projects/kanban/TaskList.svelte";
    import TaskSheet, { type TaskDraft } from "$lib/components/pages/projects/kanban/TaskSheet.svelte";
    import { ViewMode } from "$lib/components/pages/projects/kanban/helpers.ts";

    import { api } from "$lib/modules/API";
    import { canManageProject } from "$lib/permissions";
    import { sampleMembers } from "$lib/sample";
    import { saveChange, type SaveArgs } from "$lib/save.ts";
    import { daysUntil, formatDate } from "$lib/utils";

    import { ProjectStatus, ProjectTaskPriority } from "@/common/config/enums.ts";

    import type { TRAPI } from "@/common/typings/api.ts";

    const { data } = $props();

    // The page's copy, so sample-mode edits show; a reload (new `data`) replaces it.
    let project = $derived(data.project);
    const manages = $derived(canManageProject(data.me, project));
    let editing = $state(false);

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
        && (!mineOnly || Boolean(task.assignees.some(assignee => assignee.id === data.me.id)));

    const shown = $derived(columns.map(column => ({ ...column, tasks: column.tasks.filter(matches) })));
    const total = $derived(columns.reduce((sum, column) => sum + column.tasks.length, 0));
    const progress = $derived(total && Math.round((100 * columns.flatMap(column => column.tasks).filter(task => task.completed).length) / total));

    const findTask = (id: string | undefined): TRAPI.ProjectTask | undefined => columns.flatMap(column => column.tasks).find(task => task.id === id);
    const openTask = $derived(findTask(openTaskId));

    // Tasks go to the project's members, to yourself, or to whoever already has them (they may have left the project).
    const me = $derived<TRAPI.ProjectUser>({ id: data.me.id, name: data.me.name, email: data.me.email, avatar: "" });
    const people = $derived([...new Map([...project.users, me, ...(openTask?.assignees ?? [])].map(person => [person.id, person])).values()]);

    /** The last column counts as done, here and in the API (TaskService.IsDoneColumnAsync). */
    const isDone = (columnId: string): boolean => columns.at(-1)?.id === columnId;

    /** The column being edited, "new" for one being added, or undefined when the dialog is closed. */
    let columnId = $state<string>();
    const editingColumn = $derived(columns.find(column => column.id === columnId));
    const undeletable = $derived(
        !editingColumn
            ? undefined
            : isDone(editingColumn.id)
              ? "Finished tasks live in the last column, so it can't be deleted."
              : editingColumn.tasks.length
                ? "To delete it, move or delete its tasks first."
                : undefined
    );

    const change = (...args: SaveArgs): Promise<boolean> => saveChange(data.sample, ...args);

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
        // With "Only my tasks" on, a task that isn't yours would vanish as you add it.
        const assignees = mineOnly ? [me] : [];
        void change(
            async () => {
                await api.createProjectTask(data.project.id, columnId, { title, assignees: assignees.map(person => person.id) });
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
                    assignees,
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
        const task = findTask(taskId);
        if (!task || task.columnId === columnId) return;
        void change(
            () => api.updateProjectTask(taskId, { columnId }),
            () => relocate(taskId, columnId),
            `Moved to ${columns.find(column => column.id === columnId)?.title}`
        );
    }

    const saveTask = (taskId: string, { deadline, ...draft }: TaskDraft, done: string): Promise<boolean> =>
        change(
            () => api.updateProjectTask(taskId, { ...draft, ...(deadline ? { deadline } : { clearDeadline: true }) }),
            () => {
                const { columnId, assignees, ...fields } = draft;
                const task = findTask(taskId);
                if (!task) return;
                Object.assign(task, fields, {
                    deadline: deadline || undefined,
                    assignees: people.filter(person => assignees.includes(person.id))
                });
                relocate(taskId, columnId);
            },
            done
        );

    const deleteTask = (taskId: string): Promise<boolean> =>
        change(
            () => api.deleteProjectTask(taskId),
            () => {
                for (const column of columns) column.tasks = column.tasks.filter(task => task.id !== taskId);
            },
            "Task deleted"
        );

    const saveProject = (draft: ProjectDraft): Promise<boolean> =>
        change(
            async () => {
                await api.updateProject(project.id, draft);
                await invalidateAll();
            },
            () => {
                if (!data.sample) return;
                const { members, ...fields } = draft;
                project = { ...project, ...fields, users: sampleMembers(members) };
            },
            "Project saved"
        );

    async function deleteProject(): Promise<void> {
        if (await change(() => api.deleteProject(project.id), () => {}, `Deleted ${project.title}`)) await goto("/projects");
    }

    const saveColumn = (title: string, color: number): Promise<boolean> => {
        const column = editingColumn;
        return change(
            async () => {
                await (column ? api.updateProjectColumn(column.id, { title, color }) : api.createProjectColumn(project.id, { title, color }));
                await invalidateAll();
            },
            () => {
                if (!data.sample) return;
                if (column) Object.assign(column, { title, color });
                else columns.splice(-1, 0, { id: crypto.randomUUID(), projectId: project.id, title, color, tasks: [] });
            },
            column ? "Column saved" : "Column added"
        );
    };

    const deleteColumn = (): Promise<boolean> => {
        const id = editingColumn!.id;
        return change(() => api.deleteProjectColumn(id), () => (columns = columns.filter(column => column.id !== id)), "Column deleted");
    };
</script>

<a href="/projects" class="inline-flex items-center gap-1 text-sm font-medium text-muted-foreground hover:text-foreground mb-3 rounded-sm">
    <ChevronLeft class="size-4" aria-hidden="true" /> Projects
</a>

<PageHeader title={project.title} description={project.description || "No description yet."} sample={data.sample}>
    {#snippet actions()}
        {#if manages}<Button variant="outline" onclick={() => (editing = true)}>Edit project</Button>{/if}
    {/snippet}
</PageHeader>

<dl class="mb-6 grid grid-cols-2 gap-x-6 gap-y-4 rounded-lg border bg-card px-4 py-4 text-sm @2xl:flex @2xl:flex-wrap @2xl:justify-between">
    <div><dt class="text-muted-foreground">Status</dt><dd class="mt-1"><span class="inline-flex rounded-full px-2.5 py-0.5 text-xs font-semibold {statusTone[project.status]}">{project.status}</span></dd></div>
    <div><dt class="text-muted-foreground">Subsystem</dt><dd class="mt-1 font-medium">{project.subsystem}</dd></div>
    <div><dt class="text-muted-foreground">Priority</dt><dd class="mt-1 font-medium">{project.priority}</dd></div>
    <div>
        <dt class="text-muted-foreground">Dates</dt>
        <dd class="mt-1 font-medium tabular-nums">{formatDate(project.startDate)} – {formatDate(project.deadline)}</dd>
        <!-- Only when it adds something to the dates above: it's close, or late. -->
        {#if project.status !== ProjectStatus.Completed && daysUntil(project.deadline) <= 7}<dd><DueLabel date={project.deadline} /></dd>{/if}
    </div>
    <div><dt class="text-muted-foreground">Progress</dt><dd class="mt-1 font-medium tabular-nums">{progress}% of {total} {total === 1 ? "task" : "tasks"}</dd></div>
    <div><dt class="text-muted-foreground">Members</dt><dd class="mt-1">{#if project.users.length}<AvatarStack people={project.users} max={5} />{:else}<span class="text-muted-foreground">None yet</span>{/if}</dd></div>
</dl>

<div class="flex flex-col gap-3 @2xl:flex-row @2xl:items-center mb-5">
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
    <label class="relative @2xl:w-64">
        <span class="sr-only">Filter tasks</span>
        <Search class="absolute left-3 top-1/2 -translate-y-1/2 size-4 text-muted-foreground" aria-hidden="true" />
        <Input class="ps-9 bg-card" type="search" placeholder="Filter tasks" bind:value={query} autocomplete="off" />
    </label>
    <div class="flex items-center gap-2">
        <Switch id="mine-only" bind:checked={mineOnly} />
        <Label for="mine-only">Only my tasks</Label>
    </div>
    {#if manages && view === ViewMode.Board}
        <Button variant="outline" class="w-fit @2xl:ms-auto" onclick={() => (columnId = "new")}><Plus aria-hidden="true" /> Add column</Button>
    {/if}
</div>

{#if view === ViewMode.Board}
    <KanbanBoard columns={shown} onOpen={id => (openTaskId = id)} onAdd={addTask} onMove={moveTask} onEdit={manages ? id => (columnId = id) : undefined} />
{:else}
    <TaskList columns={shown} onOpen={id => (openTaskId = id)} />
{/if}

<TaskSheet task={openTask} {columns} {people} onClose={() => (openTaskId = undefined)} onSave={saveTask} onDelete={deleteTask} />

{#if manages}
    <ProjectDialog open={editing} {project} onClose={() => (editing = false)} onSubmit={saveProject} onDelete={deleteProject} />
    <ColumnDialog open={Boolean(columnId)} column={editingColumn} {undeletable} onClose={() => (columnId = undefined)} onSubmit={saveColumn} onDelete={deleteColumn} />
{/if}
