<script lang="ts">
    import type { LucideIcon } from "@lucide/svelte";

    import { Button } from "$lib/components/ui/button";

    const { title, icon, url }: { title: string, icon: LucideIcon, url: string } = $props();
</script>

<Button variant="ghost" class="justify-start hover:bg-primary hover:text-secondary" onclick={() => window.open(url, "_self")}>
    {@const Icon = icon}
    <Icon />
    {title}
</Button>
