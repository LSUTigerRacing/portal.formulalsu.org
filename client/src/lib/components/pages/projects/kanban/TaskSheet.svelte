<script lang="ts">
    import { toast } from "svelte-sonner";

    import { Button } from "$lib/components/ui/button";
    import { Label } from "$lib/components/ui/label";
    import { NativeSelect, NativeSelectOption } from "$lib/components/ui/native-select";
    import { Sheet, SheetContent, SheetDescription, SheetFooter, SheetHeader, SheetTitle } from "$lib/components/ui/sheet";

    import DueLabel from "$lib/components/pages/dashboard/DueLabel.svelte";

    import { priorityTone } from "./helpers.ts";

    import type { TRAPI } from "@/common/typings/api.ts";

    const { task, columns, onClose, onMove, onToggle }: {
        task: TRAPI.ProjectTask | undefined
        columns: TRAPI.ProjectColumn[]
        onClose: () => void
        onMove: (taskId: string, columnId: string) => void
        onToggle: (taskId: string) => void
    } = $props();

    const columnTitle = (id: string): string => columns.find(column => column.id === id)?.title ?? "";
</script>

<Sheet open={Boolean(task)} onOpenChange={open => !open && onClose()}>
    <SheetContent class="w-full sm:max-w-md">
        {#if task}
            <SheetHeader>
                <SheetTitle class="font-display text-xl">{task.title}</SheetTitle>
                <SheetDescription>In {columnTitle(task.columnId)}</SheetDescription>
            </SheetHeader>
            <div class="grid gap-6 px-4">
                <dl class="grid grid-cols-2 gap-4 text-sm">
                    <div><dt class="text-muted-foreground">Priority</dt><dd class="mt-1"><span class="rounded px-1.5 py-0.5 text-xs font-semibold {priorityTone[task.priority]}">{task.priority}</span></dd></div>
                    <div><dt class="text-muted-foreground">Due</dt><dd class="mt-1"><DueLabel date={task.deadline} /></dd></div>
                    <div class="col-span-2"><dt class="text-muted-foreground">Assignees</dt><dd class="mt-1 font-medium">{task.assignees?.map(person => person.name).join(", ") || "Unassigned"}</dd></div>
                    {#if task.description}
                        <div class="col-span-2"><dt class="text-muted-foreground">Description</dt><dd class="mt-1">{task.description}</dd></div>
                    {/if}
                </dl>
                <div class="grid gap-2">
                    <Label for="task-column">Move to</Label>
                    <NativeSelect
                        id="task-column"
                        class="w-full"
                        value={task.columnId}
                        onchange={event => {
                            onMove(task.id, event.currentTarget.value);
                            toast.success(`Moved to ${columnTitle(event.currentTarget.value)}`);
                        }}
                    >
                        {#each columns as column (column.id)}
                            <NativeSelectOption value={column.id}>{column.title}</NativeSelectOption>
                        {/each}
                    </NativeSelect>
                </div>
            </div>
            <SheetFooter>
                <Button
                    variant={task.completed ? "outline" : "default"}
                    onclick={() => {
                        onToggle(task.id);
                        toast.success(task.completed ? "Marked as done" : "Reopened");
                    }}
                >{task.completed ? "Reopen task" : "Mark as done"}</Button>
            </SheetFooter>
        {/if}
    </SheetContent>
</Sheet>
