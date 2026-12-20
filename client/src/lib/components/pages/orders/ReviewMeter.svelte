<script lang="ts">
    import type { TRAPI } from "@/common/typings/api.ts";

    import { REQUIRED_APPROVALS } from "./status.ts";

    /** Three slots: green for an approval, red for a denial, empty for a review still needed. */
    const { reviews }: { reviews: TRAPI.OrderReview[] } = $props();

    const approvals = $derived(reviews.filter(review => review.value).length);
    const denied = $derived(reviews.some(review => !review.value));
    const slots = $derived(
        Array.from({ length: REQUIRED_APPROVALS }, (_, i) => (reviews[i] ? (reviews[i].value ? "yes" : "no") : "open"))
    );
</script>

<span class="inline-flex items-center gap-2 text-xs text-muted-foreground whitespace-nowrap">
    <span class="flex gap-1" aria-hidden="true">
        {#each slots as slot, i (i)}
            <span
                class="size-2.5 rounded-full border"
                class:bg-go={slot === "yes"}
                class:border-go={slot === "yes"}
                class:bg-destructive={slot === "no"}
                class:border-destructive={slot === "no"}
                class:border-input={slot === "open"}
            ></span>
        {/each}
    </span>
    <span class="tabular-nums">{denied ? "Denied" : `${approvals} of ${REQUIRED_APPROVALS} approvals`}</span>
</span>
