<script lang="ts">
    import CircleCheck from "@lucide/svelte/icons/circle-check";

    import DueLabel from "$lib/components/pages/dashboard/DueLabel.svelte";
    import AvatarStack from "$lib/components/pages/projects/AvatarStack.svelte";

    import { priorityTone } from "./helpers.ts";

    import type { TRAPI } from "@/common/typings/api.ts";

    const { task, onOpen }: { task: TRAPI.ProjectTask, onOpen: () => void } = $props();
</script>

<!-- The whole card is one button: open the task to edit, move, or complete it. -->
<button
    type="button"
    onclick={onOpen}
    class="w-full text-start rounded-md border bg-card p-3 hover:border-primary/50 focus-visible:ring-2 focus-visible:ring-ring outline-none"
>
    <span class="flex items-start gap-2">
        {#if task.completed}
            <CircleCheck class="size-4 mt-0.5 shrink-0 text-go" aria-label="Done" />
        {/if}
        <span class="text-sm font-medium" class:text-muted-foreground={task.completed}>{task.title}</span>
    </span>
    <span class="mt-3 flex flex-wrap items-center gap-2">
        <span class="rounded px-1.5 py-0.5 text-[11px] font-semibold {priorityTone[task.priority]}">{task.priority}</span>
        {#if task.deadline && !task.completed}<DueLabel date={task.deadline} />{/if}
        <span class="ms-auto"><AvatarStack people={task.assignees} /></span>
    </span>
</button>
