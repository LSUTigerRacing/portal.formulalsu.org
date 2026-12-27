<script lang="ts">
    import { goto, invalidateAll } from "$app/navigation";
    import { page } from "$app/state";
    import CalendarDays from "@lucide/svelte/icons/calendar-days";
    import ChevronLeft from "@lucide/svelte/icons/chevron-left";
    import Plus from "@lucide/svelte/icons/plus";
    import Search from "@lucide/svelte/icons/search";

    import { Badge } from "$lib/components/ui/badge";
    import { Button } from "$lib/components/ui/button";
    import { Input } from "$lib/components/ui/input";
    import { Switch } from "$lib/components/ui/switch";
    import { Label } from "$lib/components/ui/label";

    import DueLabel from "$lib/components/pages/dashboard/DueLabel.svelte";
    import AvatarStack from "$lib/components/pages/projects/AvatarStack.svelte";
    import ProjectDialog, { type ProjectDraft } from "$lib/components/pages/projects/ProjectDialog.svelte";
    import { statusTone, subsystemTone } from "$lib/components/pages/projects/dashboard/helpers.ts";
    import ColumnDialog from "$lib/components/pages/projects/kanban/ColumnDialog.svelte";
    import KanbanBoard from "$lib/components/pages/projects/kanban/KanbanBoard.svelte";
    import TaskList from "$lib/components/pages/projects/kanban/TaskList.svelte";
    import TaskDetails, { type TaskDraft } from "$lib/components/pages/projects/kanban/TaskDetails.svelte";
    import { priorityTone, ViewMode } from "$lib/components/pages/projects/kanban/helpers.ts";

    import { api } from "$lib/modules/API";
    import { canManageProject } from "$lib/permissions";
    import { sampleMembers } from "$lib/sample";
    import { saveChange, type SaveArgs } from "$lib/save.ts";
    import { daysUntil, formatDate } from "$lib/utils";

    import { ProjectStatus } from "@/common/config/enums.ts";

    import type { TRAPI } from "@/common/typings/api.ts";

    const { data } = $props();

    // The page's copy, so sample-mode edits show; a reload (new `data`) replaces it.
    let project = $derived(data.project);
    const manages = $derived(canManageProject(data.me, project));
    let editing = $state(false);
    /** Show the whole description. */
    let expanded = $state(false);

    // A local copy of the board, so moves and new tasks show up immediately.
    let columns = $state<TRAPI.ProjectColumn[]>([]);
    $effect.pre(() => {
        columns = structuredClone(data.project.columns);
    });

    // Same thresholds as `DueLabel`, which sits in this tag: red when late, amber within two days.
    const daysLeft = $derived(daysUntil(project.deadline));
    const dueSoon = $derived(project.status !== ProjectStatus.Completed && daysLeft <= 7);
    const dueTone = $derived(
        dueSoon && daysLeft < 0 ? "bg-stop-soft text-destructive" : dueSoon && daysLeft <= 2 ? "bg-caution-soft text-caution" : "bg-muted text-foreground"
    );

    let view = $state(ViewMode.Board);
    let query = $state("");
    let mineOnly = $state(false);
    // Links from Home carry ?task= so the task opens straight away.
    let openTaskId = $state(page.url.searchParams.get("task") ?? undefined);

    /** The column a new task is being written for, or undefined when none is. */
    let newTaskIn = $state<string>();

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

    const createTask = ({ columnId, assignees, deadline, ...draft }: TaskDraft): Promise<boolean> =>
        change(
            async () => {
                await api.createProjectTask(data.project.id, columnId, { ...draft, assignees, ...(deadline && { deadline }) });
                // The server assigns the task's ID, so reload the board rather than guess it.
                await invalidateAll();
            },
            () => {
                if (!data.sample) return;
                columns.find(column => column.id === columnId)?.tasks.push({
                    ...draft,
                    id: crypto.randomUUID(),
                    projectId: data.project.id,
                    columnId,
                    authorId: data.me.id,
                    assignees: people.filter(person => assignees.includes(person.id)),
                    deadline: deadline || undefined,
                    completed: isDone(columnId),
                    createdAt: new Date().toISOString(),
                    updatedAt: new Date().toISOString()
                });
            },
            "Task added"
        );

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

<svelte:head>
    <title>{project.title} | TigerRacing</title>
</svelte:head>

<!-- The board is what people come for, so everything above it stays small and the board fills the rest of the window. -->
<div class="flex flex-col gap-3 md:h-full">
    <header>
        <div class="flex items-start gap-3">
            <!-- The tags share the title's line, and drop below it together when the title is long or the window narrow. -->
            <div class="flex grow flex-wrap items-center gap-x-5 gap-y-2.5 min-w-0">
                <div class="flex items-center gap-2 min-w-0">
                    <Button href="/projects" variant="ghost" size="icon-sm" class="-ms-1.5 text-muted-foreground" aria-label="All projects" title="All projects"><ChevronLeft /></Button>
                    <h1 class="text-2xl font-semibold min-w-0 break-words">{project.title}</h1>
                </div>
                <!-- Colour helps scanning; the words always say the same thing. -->
                <dl class="flex flex-wrap items-center gap-2 text-sm font-medium *:flex *:items-center *:gap-1.5 *:min-h-7 *:rounded-full *:px-3">
                    <div class={statusTone[project.status]}><dt class="sr-only">Status</dt><dd>{project.status}</dd></div>
                    <div class={subsystemTone(project.subsystem)}><dt class="sr-only">Subsystem</dt><dd>{project.subsystem}</dd></div>
                    <div class={priorityTone[project.priority]}><dt class="sr-only">Priority</dt><dd>{project.priority} priority</dd></div>
                    <div class={dueTone}>
                        <dt><CalendarDays class="size-3.5" aria-hidden="true" /><span class="sr-only">Dates</span></dt>
                        <!-- Close to the deadline or past it, how long is left matters more than when it started. -->
                        <dd class="tabular-nums whitespace-nowrap">{#if !dueSoon}{formatDate(project.startDate)} – {/if}{formatDate(project.deadline)}</dd>
                        {#if dueSoon}<dd><DueLabel date={project.deadline} /></dd>{/if}
                    </div>
                    <div class={progress === 100 ? "bg-go-soft text-go" : "bg-muted text-foreground"}>
                        <dt class="sr-only">Progress</dt>
                        <dd class="flex items-center gap-2 tabular-nums">
                            <span class="h-1.5 w-12 rounded-full bg-foreground/15 overflow-hidden" aria-hidden="true"><span class="block h-full rounded-full bg-current" style:width="{progress}%"></span></span>
                            {progress}% of {total} {total === 1 ? "task" : "tasks"}
                        </dd>
                    </div>
                    {#if project.users.length}<div class="px-0!"><dt class="sr-only">Members</dt><dd><AvatarStack people={project.users} max={5} /></dd></div>{/if}
                    {#if data.sample}<div class="px-0!"><dt class="sr-only">Data</dt><dd><Badge variant="outline" class="text-muted-foreground" title="The API isn't connected to a database, so this page shows example data.">Sample data</Badge></dd></div>{/if}
                </dl>
            </div>
            {#if manages}<Button variant="outline" size="sm" class="shrink-0" onclick={() => (editing = true)}>Edit project</Button>{/if}
        </div>
        {#if project.description}
            <!-- One line until it's clicked, so a long description doesn't push the board down. -->
            <button type="button" class="mt-2 block max-w-full rounded-sm text-start text-sm text-muted-foreground hover:text-foreground" class:truncate={!expanded} aria-expanded={expanded} onclick={() => (expanded = !expanded)}>{project.description}</button>
        {/if}
    </header>

    <div class="flex flex-wrap items-center gap-3">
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
        <label class="relative grow basis-40 @2xl:grow-0 @2xl:basis-64">
            <span class="sr-only">Filter tasks</span>
            <Search class="absolute left-3 top-1/2 -translate-y-1/2 size-4 text-muted-foreground" aria-hidden="true" />
            <Input class="ps-9 bg-card" type="search" placeholder="Filter tasks" bind:value={query} autocomplete="off" />
        </label>
        <div class="flex items-center gap-2">
            <Switch id="mine-only" bind:checked={mineOnly} />
            <Label for="mine-only">Only my tasks</Label>
        </div>
        <div class="ms-auto flex gap-2">
            {#if manages && view === ViewMode.Board}
                <Button variant="outline" onclick={() => (columnId = "new")}><Plus aria-hidden="true" /> Add column</Button>
            {/if}
            <!-- Starts in the first column; the task window can change that. Works from the list view too. -->
            {#if columns.length}<Button onclick={() => (newTaskIn = columns[0]!.id)}><Plus aria-hidden="true" /> Add task</Button>{/if}
        </div>
    </div>

    <div class="md:grow md:min-h-80 md:basis-0" class:overflow-y-auto={view === ViewMode.List}>
        {#if view === ViewMode.Board}
            <KanbanBoard columns={shown} onOpen={id => (openTaskId = id)} onAdd={id => (newTaskIn = id)} onMove={moveTask} onEdit={manages ? id => (columnId = id) : undefined} />
        {:else}
            <TaskList columns={shown} onOpen={id => (openTaskId = id)} />
        {/if}
    </div>
</div>

<!-- With "Only my tasks" on, a new task that isn't yours would vanish as you add it, so it starts out as yours. -->
<TaskDetails
    task={openTask}
    newIn={newTaskIn}
    newAssignees={mineOnly ? [data.me.id] : []}
    {columns}
    {people}
    onClose={() => (openTaskId = newTaskIn = undefined)}
    onCreate={createTask}
    onSave={saveTask}
    onDelete={deleteTask}
/>

{#if manages}
    <ProjectDialog open={editing} {project} onClose={() => (editing = false)} onSubmit={saveProject} onDelete={deleteProject} />
    <ColumnDialog open={Boolean(columnId)} column={editingColumn} {undeletable} onClose={() => (columnId = undefined)} onSubmit={saveColumn} onDelete={deleteColumn} />
{/if}
