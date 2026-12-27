<script lang="ts">
    import { page } from "$app/state";
    import Check from "@lucide/svelte/icons/check";
    import CircleAlert from "@lucide/svelte/icons/circle-alert";
    import X from "@lucide/svelte/icons/x";

    import type { TRAPI } from "@/common/typings/api.ts";

    import { myReview } from "./status.ts";

    /** Tells a finance member whether an order still needs them. Empty for everyone else. */
    const { order }: { order: Pick<TRAPI.Order, "requesterId" | "status" | "reviews"> } = $props();

    const mine = $derived(myReview(page.data.me, order));
</script>

{#if mine}
    <span class="mt-1 flex items-center gap-1 text-xs whitespace-nowrap {mine === "needed" ? "font-semibold text-foreground" : "text-muted-foreground"}">
        {#if mine === "needed"}
            <CircleAlert class="size-3.5 text-caution" aria-hidden="true" /> Needs your review
        {:else if mine === "approved"}
            <Check class="size-3.5 text-go" aria-hidden="true" /> You approved
        {:else}
            <X class="size-3.5 text-destructive" aria-hidden="true" /> You denied
        {/if}
    </span>
{/if}
