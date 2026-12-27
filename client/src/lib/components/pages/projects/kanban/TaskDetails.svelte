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
    import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "$lib/components/ui/dialog";
    import { Switch } from "$lib/components/ui/switch";
    import { Textarea } from "$lib/components/ui/textarea";

    import { ProjectTaskPriority } from "@/common/config/enums.ts";

    /**
     * Writes a new task, or edits `task`, on a copy: nothing changes until it's saved. Any member can (the API's rule too).
     */
    const { task, newIn, newAssignees = [], columns, people, onClose, onCreate, onSave, onDelete }: {
        task: TRAPI.ProjectTask | undefined
        /** The column to add a new task to, when there's no `task`. */
        newIn?: string
        /** Member IDs a new task starts with. */
        newAssignees?: string[]
        columns: TRAPI.ProjectColumn[]
        /** Who it can be assigned to. */
        people: TRAPI.ProjectUser[]
        onClose: () => void
        onCreate: (draft: TaskDraft) => Promise<boolean>
        onSave: (taskId: string, draft: TaskDraft, done: string) => Promise<boolean>
        onDelete: (taskId: string) => Promise<boolean>
    } = $props();

    let draft = $state<TaskDraft>();
    let saving = $state(false);
    let confirmDelete = $state(false);
    /** Stay open for the next task after adding one. Kept until the page closes. */
    let addMore = $state(false);

    // Only when another task opens: a board refresh behind the dialog mustn't throw away what's been typed.
    const opened = $derived(task?.id ?? newIn);
    let original = "";
    $effect.pre(() => {
        void opened;
        draft = untrack(() =>
            task
                ? {
                      title: task.title,
                      description: task.description ?? "",
                      priority: task.priority,
                      columnId: task.columnId,
                      deadline: task.deadline?.slice(0, 10) ?? "",
                      assignees: task.assignees.map(person => person.id)
                  }
                : newIn
                  ? { title: "", description: "", priority: ProjectTaskPriority.Medium, columnId: newIn, deadline: "", assignees: newAssignees }
                  : undefined
        );
        original = JSON.stringify(untrack(() => $state.snapshot(draft)));
    });

    /** Escape, a click outside and Cancel all come here, so none of them loses writing without asking. */
    function close(): void {
        const changed = JSON.stringify($state.snapshot(draft)) !== original;
        if (!changed || confirm(task ? "Close without saving your changes?" : "Discard this task?")) onClose();
    }

    async function run(action: () => Promise<boolean>): Promise<boolean> {
        saving = true;
        const ok = await action();
        saving = false;
        return ok;
    }

    async function submit(event: SubmitEvent): Promise<void> {
        event.preventDefault();
        if (!draft || saving) return;
        const next = $state.snapshot(draft);
        next.title = next.title.trim();
        if (!next.title) return;

        if (!task) {
            if (!(await run(() => onCreate(next)))) return;
            if (!addMore) return onClose();
            // The next one usually goes to the same place and people, so only the words start over.
            draft.title = "";
            draft.description = "";
            original = JSON.stringify($state.snapshot(draft));
            document.getElementById("task-title")?.focus();
            return;
        }

        // "Mark as done" and "Reopen" save the form too, so edits aren't lost: they only change the column.
        const action = (event.submitter as HTMLButtonElement | null)?.value;
        if (action === "done") next.columnId = columns.at(-1)!.id;
        if (action === "reopen") next.columnId = columns[0]!.id;
        const { id } = task;
        if (await run(() => onSave(id, next, action === "done" ? "Marked as done" : action === "reopen" ? "Reopened" : "Task saved"))) onClose();
    }

    /** Enter in the description is a new line, so Ctrl/Cmd+Enter saves from there. */
    function saveShortcut(event: KeyboardEvent & { currentTarget: HTMLTextAreaElement }): void {
        if (event.key !== "Enter" || !(event.metaKey || event.ctrlKey)) return;
        event.preventDefault();
        event.currentTarget.form?.requestSubmit();
    }

    const toggleAssignee = (id: string, assigned: boolean): void => {
        draft!.assignees = assigned ? [...draft!.assignees, id] : draft!.assignees.filter(other => other !== id);
    };
</script>

<!-- Mounted only while something is open, so it never fades out as an empty box. -->
{#if draft}
    <Dialog bind:open={() => true, open => !open && close()}>
        <DialogContent class="sm:max-w-[min(64rem,calc(100%-2rem))] max-h-[92dvh] sm:p-8 overflow-y-auto">
            <form onsubmit={submit} class="grid gap-7">
                <!-- Enter in a field presses a form's first submit button, so this one makes that a plain save. -->
                <button type="submit" class="hidden" disabled={saving} aria-hidden="true" tabindex="-1"></button>
                <DialogHeader>
                    <DialogTitle class="font-display text-2xl pe-8">{task ? task.title : "New task"}</DialogTitle>
                    <DialogDescription>{columns.find(column => column.id === (task?.columnId ?? draft?.columnId))?.title} column</DialogDescription>
                </DialogHeader>
                <div class="grid gap-x-10 gap-y-6 md:grid-cols-[1fr_18rem]">
                    <div class="grid content-start gap-5">
                        <div class="grid gap-2">
                            <Label for="task-title">Title</Label>
                            <Input id="task-title" class="h-11 md:text-base" bind:value={draft.title} placeholder="What needs doing?" required autocomplete="off" />
                        </div>
                        <div class="grid gap-2">
                            <Label for="task-description">Description</Label>
                            <Textarea id="task-description" onkeydown={saveShortcut} bind:value={draft.description} class="min-h-40 md:min-h-72" placeholder="Add details, links, or steps." />
                        </div>
                    </div>
                    <div class="grid content-start gap-5">
                        <div class="grid gap-5">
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
                            <ul class="rounded-md border divide-y max-h-64 overflow-y-auto">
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
                </div>
                <DialogFooter class="border-t pt-5 sm:items-center">
                    {#if task}
                        <Button type="button" variant="ghost" class="sm:me-auto text-destructive hover:text-destructive" onclick={() => (confirmDelete = true)}>Delete task</Button>
                        <div class="flex gap-2 max-sm:*:grow">
                            <Button type="submit" variant="outline" name="action" value={task.completed ? "reopen" : "done"} disabled={saving}>{task.completed ? "Reopen task" : "Mark as done"}</Button>
                            <Button type="submit" disabled={saving}>Save changes</Button>
                        </div>
                    {:else}
                        <div class="flex items-center gap-2 sm:me-auto">
                            <Switch id="task-more" bind:checked={addMore} />
                            <Label for="task-more" class="font-normal">Keep adding tasks</Label>
                        </div>
                        <div class="flex gap-2 max-sm:*:grow">
                            <Button type="button" variant="outline" onclick={close}>Cancel</Button>
                            <Button type="submit" disabled={saving}>Add task</Button>
                        </div>
                    {/if}
                </DialogFooter>
            </form>
        </DialogContent>
    </Dialog>

    <!-- Mounted after the dialog that opens it, so it lands on top. -->
    <AlertDialog bind:open={confirmDelete}>
        <AlertDialogContent>
            <AlertDialogHeader>
                <AlertDialogTitle>Delete this task?</AlertDialogTitle>
                <AlertDialogDescription>"{task?.title}" is removed from the board. This can't be undone.</AlertDialogDescription>
            </AlertDialogHeader>
            <AlertDialogFooter>
                <AlertDialogCancel>Keep task</AlertDialogCancel>
                <AlertDialogAction class="bg-destructive text-white hover:bg-destructive/90" onclick={() => { confirmDelete = false; if (task) void run(() => onDelete(task.id)).then(ok => ok && onClose()); }}>Delete task</AlertDialogAction>
            </AlertDialogFooter>
        </AlertDialogContent>
    </AlertDialog>
{/if}
