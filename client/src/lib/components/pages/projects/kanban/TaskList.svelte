<script lang="ts">
    import DueLabel from "$lib/components/pages/dashboard/DueLabel.svelte";

    import { hex, priorityTone } from "./helpers.ts";

    import type { TRAPI } from "@/common/typings/api.ts";

    const { columns, onOpen }: { columns: TRAPI.ProjectColumn[], onOpen: (taskId: string) => void } = $props();

    const rows = $derived(columns.flatMap(column => column.tasks.map(task => ({ task, column }))));
</script>

{#if rows.length}
    <div class="rounded-lg border bg-card overflow-x-auto">
        <table class="w-full text-sm">
            <thead class="text-left text-muted-foreground">
                <tr class="border-b">
                    <th scope="col" class="font-medium px-4 py-2.5">Task</th>
                    <th scope="col" class="font-medium px-4 py-2.5">Status</th>
                    <th scope="col" class="font-medium px-4 py-2.5">Priority</th>
                    <th scope="col" class="font-medium px-4 py-2.5">Due</th>
                    <th scope="col" class="font-medium px-4 py-2.5">Assignees</th>
                </tr>
            </thead>
            <tbody class="divide-y">
                {#each rows as { task, column } (task.id)}
                    <tr class="hover:bg-accent/40">
                        <td class="px-4 py-2.5">
                            <button type="button" class="font-medium text-start hover:underline underline-offset-4 rounded-sm" onclick={() => onOpen(task.id)}>{task.title}</button>
                        </td>
                        <td class="px-4 py-2.5 whitespace-nowrap">
                            <span class="inline-flex items-center gap-2">
                                <span class="size-2 rounded-full" style:background-color={hex(column.color)} aria-hidden="true"></span>{column.title}
                            </span>
                        </td>
                        <td class="px-4 py-2.5"><span class="rounded px-1.5 py-0.5 text-[11px] font-semibold {priorityTone[task.priority]}">{task.priority}</span></td>
                        <td class="px-4 py-2.5">{#if task.completed}<span class="text-xs text-muted-foreground">Done</span>{:else}<DueLabel date={task.deadline} />{/if}</td>
                        <td class="px-4 py-2.5 text-muted-foreground">{task.assignees?.map(person => person.name).join(", ") || "Unassigned"}</td>
                    </tr>
                {/each}
            </tbody>
        </table>
    </div>
{:else}
    <p class="rounded-lg border border-dashed p-10 text-center text-muted-foreground">No tasks match. Clear the filter or turn off “Only my tasks”.</p>
{/if}
