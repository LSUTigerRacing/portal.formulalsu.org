<script lang="ts">
    import SquarePen from "@lucide/svelte/icons/square-pen";

    import {
        Avatar,
        AvatarFallback,
        AvatarImage
    } from "$lib/components/ui/avatar";
    import { Badge } from "$lib/components/ui/badge";
    import { Button } from "$lib/components/ui/button";
    import { Card, CardContent } from "$lib/components/ui/card";
    import {
        DropdownMenu,
        DropdownMenuContent,
        DropdownMenuTrigger
    } from "$lib/components/ui/dropdown-menu";

    import type { TRAPI } from "@/common/typings/api.ts";

    const { task }: { task: TRAPI.ProjectTask } = $props();
</script>

<Card class="w-61.25 p-2 relative rounded-sm cursor-pointer bg-accent border-accent shadow-none hover:border-primary">
    <!-- 1.5625rem = 25px -->
    <CardContent class="flex flex-col p-0 min-h-6.25">
        <DropdownMenu>
            <DropdownMenuTrigger>
                {#snippet child({ props })}
                    <Button {...props} size="icon-sm" variant="ghost" class="h-8 w-8 p-0 absolute right-0.5 top-0.5" aria-label="Edit task">
                        <SquarePen />
                    </Button>
                {/snippet}
            </DropdownMenuTrigger>
            <DropdownMenuContent></DropdownMenuContent>
        </DropdownMenu>
        <span class="text-sm font-light">{task.title}</span>
        <div>
            {#if task.deadline}
                <Badge>{new Date(task.deadline).toLocaleString()}</Badge>
            {/if}
        </div>
        <div class="*:data-[slot=avatar]:ring-background flex right-0.5 -space-x-2 *:data-[slot=avatar]:ring-2">
            {#each task.assignees as user, i (i)}
                <Avatar class="size-8">
                    <AvatarImage src={user.avatar} alt={user.name} />
                    <AvatarFallback class="text-xs font-semibold">{user.name.split(" ").map(x => x.substring(0, 1)).join("")}</AvatarFallback>
                </Avatar>
            {/each}
        </div>
    </CardContent>
</Card>
