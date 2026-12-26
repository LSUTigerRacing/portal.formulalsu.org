<script lang="ts">
    import KanbanColumn from "./KanbanColumn.svelte";

    import type { TRAPI } from "@/common/typings/api.ts";

    const { columns, onOpen, onAdd, onMove, onEdit }: {
        columns: TRAPI.ProjectColumn[]
        onOpen: (taskId: string) => void
        onAdd: (columnId: string, title: string) => void
        onMove: (taskId: string, columnId: string) => void
        /** Only for people who can change the board's columns. */
        onEdit?: (columnId: string) => void
    } = $props();
</script>

<!-- Columns share the width evenly, and scroll sideways once there are too many to fit. -->
<div class="flex gap-4 overflow-x-auto pb-4 -mx-4 px-4 md:mx-0 md:px-0 snap-x">
    {#each columns as column (column.id)}
        <KanbanColumn {column} {onOpen} {onAdd} {onMove} {onEdit} />
    {/each}
</div>
