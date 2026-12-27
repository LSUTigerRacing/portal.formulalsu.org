<script lang="ts">
    import DueLabel from "$lib/components/pages/dashboard/DueLabel.svelte";
    import AvatarStack from "$lib/components/pages/projects/AvatarStack.svelte";

    import type { API } from "$lib/modules/API";
    import type { Unpacked } from "$lib/utils";

    import { priorityTone } from "../kanban/helpers.ts";

    import { projectColumns, statusTone, subsystemDot } from "./helpers.ts";

    import { ProjectStatus } from "@/common/config/enums.ts";

    /** `showStatus` is off where the list is already grouped by status. */
    const { project, showStatus = true }: {
        project: Unpacked<Awaited<ReturnType<API["fetchProjects"]>>["data"]>
        showStatus?: boolean
    } = $props();
</script>

{#snippet tag(text: string, tone: string)}
    <span class="inline-flex w-fit rounded-full px-2.5 py-0.5 text-xs font-semibold whitespace-nowrap {tone}">{text}</span>
{/snippet}

<!-- Wide: one line, every fact in its own column. Narrow: the name gets its own line and the rest wraps under it. -->
<div class="@container">
    <a
        href="/projects/{project.id}"
        class="flex flex-wrap @3xl:flex-nowrap items-center gap-x-4 @3xl:gap-x-6 gap-y-3 px-5 py-3.5 hover:bg-accent/50 focus-visible:bg-accent/50 outline-none"
    >
        <span class="flex min-w-0 basis-full @3xl:basis-0 grow flex-col gap-0.5">
            <span class="font-semibold truncate" title={project.title}>{project.title}</span>
            <span class="flex items-center gap-1.5 text-sm text-muted-foreground">
                <span class="size-2 shrink-0 rounded-full {subsystemDot(project.subsystem)}" aria-hidden="true"></span>
                {project.subsystem}
            </span>
        </span>

        <!-- Two tags leave no room beside them on a phone, so they get their own line. -->
        <span class="flex gap-2 {showStatus ? "basis-full" : ""} @3xl:contents">
            {#if showStatus}<span class="flex shrink-0 @3xl:w-24">{@render tag(project.status, statusTone[project.status])}</span>{/if}
            <span class="flex shrink-0 {projectColumns.priority}">{@render tag(project.priority, priorityTone[project.priority])}<span class="sr-only"> priority</span></span>
        </span>

        <span class="flex min-w-28 grow @3xl:grow-0 shrink-0 items-center gap-3 {projectColumns.progress}">
            <span class="h-1.5 grow rounded-full bg-muted overflow-hidden" aria-hidden="true">
                <span class="block h-full rounded-full {project.progress === 100 ? "bg-go" : "bg-primary"}" style:width="{project.progress}%"></span>
            </span>
            <span class="text-sm tabular-nums w-10 text-end">{project.progress}%<span class="sr-only"> complete</span></span>
        </span>

        <span class="flex shrink-0 {projectColumns.due}">
            {#if project.status === ProjectStatus.Completed}
                <span class="text-xs font-semibold text-muted-foreground">Finished</span>
            {:else}
                <DueLabel date={project.deadline} />
            {/if}
        </span>

        <!-- No room on a phone; the project's page lists them. -->
        <span class="hidden @lg:flex shrink-0 justify-end {projectColumns.members}"><AvatarStack people={project.users} max={2} /></span>
    </a>
</div>
