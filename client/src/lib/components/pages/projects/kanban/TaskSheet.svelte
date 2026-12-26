<script lang="ts" module>
    import type { TRAPI } from "@/common/typings/api.ts";

    export type TaskDraft = Pick<TRAPI.ProjectTask, "title" | "priority" | "columnId"> & {
        description: string
        /** YYYY-MM-DD, or empty for no due date. */
        deadline: string
        /** Member IDs. */
        assignees: string[]
    };
</script>

<script lang="ts">
    import { untrack } from "svelte";

    import {
        AlertDialog,
        AlertDialogAction,
        AlertDialogCancel,
        AlertDialogContent,
        AlertDialogDescription,
        AlertDialogFooter,
        AlertDialogHeader,
        AlertDialogTitle
    } from "$lib/components/ui/alert-dialog";
    import { Button } from "$lib/components/ui/button";
    import { Checkbox } from "$lib/components/ui/checkbox";
    import { Input } from "$lib/components/ui/input";
    import { Label } from "$lib/components/ui/label";
    import { NativeSelect, NativeSelectOption } from "$lib/components/ui/native-select";
    import { Sheet, SheetContent, SheetDescription, SheetFooter, SheetHeader, SheetTitle } from "$lib/components/ui/sheet";
    import { Textarea } from "$lib/components/ui/textarea";

    import { ProjectTaskPriority } from "@/common/config/enums.ts";

    /** Edits a copy of the task; nothing changes until it's saved. Any member can (the API's rule too). */
    const { task, columns, people, onClose, onSave, onDelete }: {
        task: TRAPI.ProjectTask | undefined
        columns: TRAPI.ProjectColumn[]
        /** Who it can be assigned to. */
        people: TRAPI.ProjectUser[]
        onClose: () => void
        onSave: (taskId: string, draft: TaskDraft, done: string) => Promise<boolean>
        onDelete: (taskId: string) => Promise<boolean>
    } = $props();

    let draft = $state<TaskDraft>();
    let saving = $state(false);
    let confirmDelete = $state(false);

    // Only when another task opens: a board refresh behind the sheet mustn't throw away what's been typed.
    const taskId = $derived(task?.id);
    $effect.pre(() => {
        void taskId;
        draft = untrack(() => task && {
            title: task.title,
            description: task.description ?? "",
            priority: task.priority,
            columnId: task.columnId,
            deadline: task.deadline?.slice(0, 10) ?? "",
            assignees: task.assignees.map(person => person.id)
        });
    });

    async function run(action: () => Promise<boolean>): Promise<void> {
        saving = true;
        if (await action()) onClose();
        saving = false;
    }

    function submit(event: SubmitEvent): void {
        event.preventDefault();
        if (!task || !draft) return;
        // "Mark as done" and "Reopen" save the form too, so edits aren't lost: they only change the column.
        const action = (event.submitter as HTMLButtonElement | null)?.value;
        const next = $state.snapshot(draft);
        if (action === "done") next.columnId = columns.at(-1)!.id;
        if (action === "reopen") next.columnId = columns[0]!.id;
        void run(() => onSave(task.id, next, action === "done" ? "Marked as done" : action === "reopen" ? "Reopened" : "Task saved"));
    }

    const toggleAssignee = (id: string, assigned: boolean): void => {
        draft!.assignees = assigned ? [...draft!.assignees, id] : draft!.assignees.filter(other => other !== id);
    };
</script>

<Sheet open={Boolean(task)} onOpenChange={open => !open && onClose()}>
    <SheetContent class="w-full sm:max-w-md overflow-y-auto">
        {#if task && draft}
            <form onsubmit={submit} class="flex flex-col min-h-full">
                <!-- Enter in a field presses a form's first submit button, so this one makes that "Save changes". -->
                <button type="submit" class="hidden" disabled={saving} aria-hidden="true" tabindex="-1"></button>
                <SheetHeader>
                    <SheetTitle class="font-display text-xl pe-8">{task.title}</SheetTitle>
                    <SheetDescription>In {columns.find(column => column.id === task.columnId)?.title}</SheetDescription>
                </SheetHeader>
                <div class="grid content-start gap-5 px-4 grow">
                    <div class="grid gap-2">
                        <Label for="task-title">Title</Label>
                        <Input id="task-title" bind:value={draft.title} required autocomplete="off" />
                    </div>
                    <div class="grid gap-2">
                        <Label for="task-description">Description</Label>
                        <Textarea id="task-description" bind:value={draft.description} placeholder="Add details, links, or steps." />
                    </div>
                    <div class="grid grid-cols-2 gap-3">
                        <div class="grid gap-2">
                            <Label for="task-priority">Priority</Label>
                            <NativeSelect id="task-priority" class="w-full" bind:value={draft.priority}>
                                {#each Object.values(ProjectTaskPriority) as priority (priority)}
                                    <NativeSelectOption value={priority}>{priority}</NativeSelectOption>
                                {/each}
                            </NativeSelect>
                        </div>
                        <div class="grid gap-2">
                            <Label for="task-deadline">Due date</Label>
                            <Input id="task-deadline" type="date" bind:value={draft.deadline} />
                        </div>
                    </div>
                    <div class="grid gap-2">
                        <Label for="task-column">Column</Label>
                        <NativeSelect id="task-column" class="w-full" bind:value={draft.columnId}>
                            {#each columns as column (column.id)}
                                <NativeSelectOption value={column.id}>{column.title}</NativeSelectOption>
                            {/each}
                        </NativeSelect>
                    </div>
                    <fieldset>
                        <legend class="text-sm font-medium mb-2">Assignees</legend>
                        <ul class="rounded-md border divide-y">
                            {#each people as person (person.id)}
                                <li class="flex items-center gap-3 px-3">
                                    <Checkbox id="assignee-{person.id}" checked={draft.assignees.includes(person.id)} onCheckedChange={checked => toggleAssignee(person.id, checked)} />
                                    <Label for="assignee-{person.id}" class="grow py-2.5 font-normal">{person.name}</Label>
                                </li>
                            {/each}
                        </ul>
                        <p class="mt-1.5 text-xs text-muted-foreground">Project members, and you.</p>
                    </fieldset>
                </div>
                <SheetFooter class="border-t mt-6">
                    <div class="grid grid-cols-2 gap-2">
                        <Button type="submit" variant="outline" name="action" value={task.completed ? "reopen" : "done"} disabled={saving}>{task.completed ? "Reopen task" : "Mark as done"}</Button>
                        <Button type="submit" disabled={saving}>Save changes</Button>
                    </div>
                    <Button type="button" variant="ghost" class="text-destructive hover:text-destructive" onclick={() => (confirmDelete = true)}>Delete task</Button>
                </SheetFooter>
            </form>
        {/if}
    </SheetContent>
</Sheet>

<AlertDialog bind:open={confirmDelete}>
    <AlertDialogContent>
        <AlertDialogHeader>
            <AlertDialogTitle>Delete this task?</AlertDialogTitle>
            <AlertDialogDescription>"{task?.title}" is removed from the board. This can't be undone.</AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
            <AlertDialogCancel>Keep task</AlertDialogCancel>
            <AlertDialogAction class="bg-destructive text-white hover:bg-destructive/90" onclick={() => { confirmDelete = false; if (task) void run(() => onDelete(task.id)); }}>Delete task</AlertDialogAction>
        </AlertDialogFooter>
    </AlertDialogContent>
</AlertDialog>
