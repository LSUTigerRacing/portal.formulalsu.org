<script lang="ts">
    import { Avatar, AvatarFallback, AvatarImage } from "$lib/components/ui/avatar";

    import { initials } from "$lib/utils";

    import type { TRAPI } from "@/common/typings/api.ts";

    /** The people on a project or task, as overlapping initials. Past `max`, the rest are counted. */
    const { people, max = 3 }: { people: TRAPI.ProjectUser[], max?: number } = $props();
</script>

<span class="flex -space-x-1">
    {#each people.slice(0, max) as person (person.id)}
        <Avatar class="size-7 ring-2 ring-card">
            <AvatarImage src={person.avatar} alt="" />
            <AvatarFallback class="text-[10px] font-semibold bg-accent text-accent-foreground" title={person.name} aria-hidden="true">{initials(person.name)}</AvatarFallback>
        </Avatar>
    {/each}
    {#if people.length > max}
        <span class="grid place-items-center size-7 rounded-full ring-2 ring-card bg-muted text-[10px] font-semibold text-muted-foreground" aria-hidden="true">+{people.length - max}</span>
    {/if}
    {#if people.length}<span class="sr-only">{people.map(person => person.name).join(", ")}</span>{/if}
</span>
