<script lang="ts">
    import type { Snippet } from "svelte";

    import { Badge } from "$lib/components/ui/badge";

    /**
     * Same header on every page: what this page is, what it's for, and its main action (top-right).
     */
    const { title, description, sample = false, actions }: {
        title: string
        description: string
        /** Show that the page is using sample data instead of the API. */
        sample?: boolean
        actions?: Snippet
    } = $props();
</script>

<svelte:head>
    <title>{title} | TigerRacing</title>
</svelte:head>

<header class="flex flex-wrap items-end justify-between gap-4 mb-8">
    <!-- The actions drop below the title when there isn't room beside it. -->
    <div class="grow basis-80 min-w-0">
        <div class="flex flex-wrap items-center gap-x-3 gap-y-1">
            <h1 class="text-3xl font-semibold min-w-0 break-words">{title}</h1>
            {#if sample}
                <Badge variant="outline" class="text-muted-foreground" title="The API isn't connected to a database, so this page shows example data.">Sample data</Badge>
            {/if}
        </div>
        <p class="mt-1 text-muted-foreground">{description}</p>
    </div>
    {#if actions}
        <div class="flex gap-2">{@render actions()}</div>
    {/if}
</header>
