<script lang="ts">
    import Plus from "@lucide/svelte/icons/plus";

    import { Button } from "$lib/components/ui/button";
    import { Input } from "$lib/components/ui/input";

    import KanbanCard from "./KanbanCard.svelte";
    import { hex } from "./helpers.ts";

    import type { TRAPI } from "@/common/typings/api.ts";

    const { column, onOpen, onAdd }: {
        column: TRAPI.ProjectColumn
        onOpen: (taskId: string) => void
        onAdd: (columnId: string, title: string) => void
    } = $props();

    let adding = $state(false);
    let title = $state("");

    function submit(event: SubmitEvent): void {
        event.preventDefault();
        if (!title.trim()) return;
        onAdd(column.id, title.trim());
        title = "";
    }
</script>

<section aria-labelledby="column-{column.id}" class="w-[78vw] sm:w-72 shrink-0 snap-start rounded-lg bg-muted/70 p-2 flex flex-col">
    <h2 id="column-{column.id}" class="flex items-center gap-2 px-2 py-1.5 font-sans text-sm font-semibold tracking-normal">
        <span class="size-2.5 rounded-full" style:background-color={hex(column.color)} aria-hidden="true"></span>
        {column.title}
        <span class="text-muted-foreground font-medium tabular-nums">{column.tasks.length}</span>
    </h2>

    <ul class="flex flex-col gap-2 mt-1 min-h-2">
        {#each column.tasks as task (task.id)}
            <li><KanbanCard {task} onOpen={() => onOpen(task.id)} /></li>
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
