<script lang="ts">
    import Pencil from "@lucide/svelte/icons/pencil";
    import Plus from "@lucide/svelte/icons/plus";

    import { Button } from "$lib/components/ui/button";

    import KanbanCard from "./KanbanCard.svelte";
    import { hex } from "./helpers.ts";

    import type { TRAPI } from "@/common/typings/api.ts";

    const { column, onOpen, onAdd, onMove, onEdit }: {
        column: TRAPI.ProjectColumn
        onOpen: (taskId: string) => void
        onAdd: (columnId: string) => void
        onMove: (taskId: string, columnId: string) => void
        onEdit?: (columnId: string) => void
    } = $props();

    /** A card is being dragged over this column. */
    let over = $state(false);
</script>

<!-- Dragging is a shortcut for the mouse. The task dialog's Column menu does the same for keyboards and touch. -->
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

    <!-- On a computer the board is as tall as the window, so a long column scrolls by itself. -->
    <ul class="flex flex-col gap-2 -mx-1 p-1 min-h-2 md:overflow-y-auto">
        {#each column.tasks as task (task.id)}
            <li draggable="true" ondragstart={event => event.dataTransfer?.setData("text/plain", task.id)}><KanbanCard {task} onOpen={() => onOpen(task.id)} /></li>
        {/each}
    </ul>

    <Button variant="outline" class="mt-auto shrink-0 border-dashed border-primary/40 bg-card text-primary hover:border-primary" onclick={() => onAdd(column.id)}>
        <Plus aria-hidden="true" /> Add a task
    </Button>
</section>
