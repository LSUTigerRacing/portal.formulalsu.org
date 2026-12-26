<script lang="ts">
    import ChevronRight from "@lucide/svelte/icons/chevron-right";

    import DueLabel from "$lib/components/pages/dashboard/DueLabel.svelte";
    import AvatarStack from "$lib/components/pages/projects/AvatarStack.svelte";

    import type { API } from "$lib/modules/API";
    import type { Unpacked } from "$lib/utils";

    import { statusTone } from "./helpers.ts";

    import { ProjectStatus } from "@/common/config/enums.ts";

    const { project }: { project: Unpacked<Awaited<ReturnType<API["fetchProjects"]>>["data"]> } = $props();
</script>

<!-- One line when there's room, otherwise three: name and status, progress, due date and members. -->
<div class="@container">
    <a
        href="/projects/{project.id}"
        class="grid grid-cols-[1fr_auto] @2xl:grid-cols-[minmax(0,2fr)_6.5rem_minmax(0,1.4fr)_8rem_6.5rem] items-center gap-x-4 @4xl:gap-x-6 gap-y-3 px-4 py-4 hover:bg-accent/50 focus-visible:bg-accent/50 outline-none"
    >
        <span class="min-w-0">
            <span class="block font-semibold truncate" title={project.title}>{project.title}</span>
            <span class="block text-sm text-muted-foreground truncate">{project.subsystem}, {project.priority.toLowerCase()} priority</span>
        </span>

        <span class="justify-self-end @2xl:justify-self-start inline-flex w-fit rounded-full px-2.5 py-0.5 text-xs font-semibold {statusTone[project.status]}">{project.status}</span>

        <span class="col-span-2 @2xl:col-span-1 flex items-center gap-3">
            <span class="h-1.5 grow rounded-full bg-muted overflow-hidden" aria-hidden="true">
                <span class="block h-full rounded-full bg-primary" style:width="{project.progress}%"></span>
            </span>
            <span class="text-sm font-semibold tabular-nums w-10 text-end">{project.progress}%<span class="sr-only"> complete</span></span>
        </span>

        {#if project.status === ProjectStatus.Completed}
            <span class="text-xs font-semibold text-muted-foreground">Finished</span>
        {:else}
            <DueLabel date={project.deadline} />
        {/if}

        <span class="flex items-center justify-end gap-3">
            <AvatarStack people={project.users} max={2} />
            <ChevronRight class="size-4 text-muted-foreground" aria-hidden="true" />
        </span>
    </a>
</div>
