<script lang="ts">
    import { daysUntil, formatDate } from "$lib/utils";

    /** "Due today", "Due in 3 days", "Overdue by 2 days", or the date when it's far off. */
    const { date }: { date?: string } = $props();

    const days = $derived(date ? daysUntil(date) : undefined);
    const text = $derived.by(() => {
        if (days === undefined || !date) return "No due date";
        if (days < 0) return `Overdue by ${-days} ${-days === 1 ? "day" : "days"}`;
        if (days === 0) return "Due today";
        if (days === 1) return "Due tomorrow";
        if (days <= 7) return `Due in ${days} days`;
        return `Due ${formatDate(date)}`;
    });
</script>

<span
    class="shrink-0 text-xs font-semibold tabular-nums whitespace-nowrap"
    class:text-destructive={days !== undefined && days < 0}
    class:text-caution={days !== undefined && days >= 0 && days <= 2}
    class:text-muted-foreground={days === undefined || days > 2}
>{text}</span>
