<script lang="ts">
    import ChevronRight from "@lucide/svelte/icons/chevron-right";

    import { Avatar, AvatarFallback, AvatarImage } from "$lib/components/ui/avatar";

    import DueLabel from "$lib/components/pages/dashboard/DueLabel.svelte";

    import type { API } from "$lib/modules/API";
    import { initials, type Unpacked } from "$lib/utils";

    import { ProjectStatus } from "@/common/config/enums.ts";

    const { project }: { project: Unpacked<Awaited<ReturnType<API["fetchProjects"]>>["data"]> } = $props();

    const statusTone: Record<ProjectStatus, string> = {
        [ProjectStatus.Active]: "bg-go-soft text-go",
        [ProjectStatus.OnHold]: "bg-caution-soft text-caution",
        [ProjectStatus.Draft]: "bg-muted text-muted-foreground",
        [ProjectStatus.Completed]: "bg-accent text-accent-foreground"
    };
</script>

<a
    href="/projects/{project.id}"
    class="grid grid-cols-[1fr_auto] md:grid-cols-[minmax(0,2fr)_6.5rem_minmax(0,1.4fr)_8rem_5.5rem] items-center gap-x-6 gap-y-2 px-4 py-4 hover:bg-accent/50 focus-visible:bg-accent/50 outline-none"
>
    <span class="min-w-0">
        <span class="block font-semibold truncate">{project.title}</span>
        <span class="block text-sm text-muted-foreground">{project.priority} priority</span>
    </span>

    <span class="justify-self-end md:justify-self-start inline-flex w-fit rounded-full px-2.5 py-0.5 text-xs font-semibold {statusTone[project.status]}">{project.status}</span>

    <span class="col-span-2 md:col-span-1 flex items-center gap-3">
        <span class="h-1.5 grow rounded-full bg-muted overflow-hidden" aria-hidden="true">
            <span class="block h-full rounded-full bg-primary" style:width="{project.progress}%"></span>
        </span>
        <span class="text-sm font-semibold tabular-nums w-10 text-end">{project.progress}%<span class="sr-only"> complete</span></span>
    </span>

    <span class="hidden md:block">
        {#if project.status === ProjectStatus.Completed}
            <span class="text-xs font-semibold text-muted-foreground">Finished</span>
        {:else}
            <DueLabel date={project.deadline} />
        {/if}
    </span>

    <span class="hidden md:flex items-center justify-end gap-3">
        <span class="flex -space-x-2" aria-label="{project.users.length} {project.users.length === 1 ? "member" : "members"}">
            {#each project.users.slice(0, 3) as user (user.name)}
                <Avatar class="size-7 ring-2 ring-card">
                    <AvatarImage src={user.avatar} alt="" />
                    <AvatarFallback class="text-[10px] font-semibold bg-accent text-accent-foreground">{initials(user.name)}</AvatarFallback>
                </Avatar>
            {/each}
        </span>
        <ChevronRight class="size-4 text-muted-foreground" aria-hidden="true" />
    </span>
</a>
