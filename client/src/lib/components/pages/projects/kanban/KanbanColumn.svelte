<script lang="ts">
    import Pencil from "@lucide/svelte/icons/pencil";
    import Plus from "@lucide/svelte/icons/plus";

    import { Button } from "$lib/components/ui/button";
    import { Input } from "$lib/components/ui/input";

    import KanbanCard from "./KanbanCard.svelte";
    import { hex } from "./helpers.ts";

    import type { TRAPI } from "@/common/typings/api.ts";

    const { column, onOpen, onAdd, onMove, onEdit }: {
        column: TRAPI.ProjectColumn
        onOpen: (taskId: string) => void
        onAdd: (columnId: string, title: string) => void
        onMove: (taskId: string, columnId: string) => void
        onEdit?: (columnId: string) => void
    } = $props();

    let adding = $state(false);
    /** A card is being dragged over this column. */
    let over = $state(false);
    let title = $state("");

    function submit(event: SubmitEvent): void {
        event.preventDefault();
        if (!title.trim()) return;
        onAdd(column.id, title.trim());
        title = "";
    }
</script>

<!-- Dragging is a shortcut for the mouse. The task sheet's Column menu does the same for keyboards and touch. -->
<section
    aria-labelledby="column-{column.id}"
    class="w-[78vw] shrink-0 sm:w-auto sm:shrink sm:grow sm:basis-56 sm:min-w-56 snap-start rounded-lg bg-muted p-2 flex flex-col"
    class:ring-2={over}
    class:ring-ring={over}
    ondragover={event => { event.preventDefault(); over = true; }}
    ondragleave={event => { if (!event.currentTarget.contains(event.relatedTarget as Node | null)) over = false; }}
    ondrop={event => { event.preventDefault(); over = false; onMove(event.dataTransfer?.getData("text/plain") ?? "", column.id); }}
>
    <h2 id="column-{column.id}" class="flex items-center gap-2 px-2 py-1.5 font-sans text-sm font-semibold tracking-normal">
        <span class="size-2.5 rounded-full" style:background-color={hex(column.color)} aria-hidden="true"></span>
        {column.title}
        <span class="text-muted-foreground font-medium tabular-nums">{column.tasks.length}</span>
        {#if onEdit}
            <Button variant="ghost" size="icon-sm" class="ms-auto -my-1.5 text-muted-foreground" aria-label="Edit {column.title} column" onclick={() => onEdit(column.id)}><Pencil /></Button>
        {/if}
    </h2>

    <ul class="flex flex-col gap-2 mt-1 min-h-2">
        {#each column.tasks as task (task.id)}
            <li draggable="true" ondragstart={event => event.dataTransfer?.setData("text/plain", task.id)}><KanbanCard {task} onOpen={() => onOpen(task.id)} /></li>
        {/each}
    </ul>

    {#if adding}
        <form onsubmit={submit} class="mt-2 grid gap-2">
            <Input
                bind:value={title}
                placeholder="What needs doing?"
                aria-label="New task in {column.title}"
                class="bg-card"
                autofocus
                onkeydown={event => event.key === "Escape" && (adding = false)}
            />
            <div class="flex gap-2">
                <Button type="submit" size="sm">Add task</Button>
                <Button type="button" size="sm" variant="ghost" onclick={() => (adding = false)}>Cancel</Button>
            </div>
        </form>
    {:else}
        <Button variant="ghost" class="mt-1 justify-start text-muted-foreground" onclick={() => (adding = true)}>
            <Plus aria-hidden="true" /> Add a task
        </Button>
    {/if}
</section>
