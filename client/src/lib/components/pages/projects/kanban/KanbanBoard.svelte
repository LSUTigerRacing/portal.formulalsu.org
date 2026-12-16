<script lang="ts">
    import KanbanColumn from "./KanbanColumn.svelte";

    import type { TRAPI } from "@/common/typings/api.ts";

    const { columns, onOpen, onAdd }: {
        columns: TRAPI.ProjectColumn[]
        onOpen: (taskId: string) => void
        onAdd: (columnId: string, title: string) => void
    } = $props();
</script>

<!-- Columns scroll sideways on small screens instead of squeezing. -->
<div class="flex gap-4 overflow-x-auto pb-4 -mx-4 px-4 md:mx-0 md:px-0 snap-x">
    {#each columns as column (column.id)}
        <KanbanColumn {column} {onOpen} {onAdd} />
    {/each}
</div>
