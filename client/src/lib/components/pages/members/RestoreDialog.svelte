<script lang="ts">
    import { AlertDialog, AlertDialogAction, AlertDialogCancel, AlertDialogContent, AlertDialogDescription, AlertDialogFooter, AlertDialogHeader, AlertDialogTitle } from "$lib/components/ui/alert-dialog";

    import type { TRAPI } from "@/common/typings/api.ts";

    /** Shows the archived record behind an email an admin is adding, and restores it only if they confirm. */
    const { archived, onCancel, onRestore }: {
        archived?: TRAPI.User
        onCancel: () => void
        onRestore: () => void
    } = $props();

    // The last record, so it stays on screen while the dialog fades out.
    let shown = $state<TRAPI.User>();
    $effect.pre(() => {
        if (archived) shown = archived;
    });
</script>

<AlertDialog open={archived !== undefined} onOpenChange={isOpen => !isOpen && onCancel()}>
    <AlertDialogContent class="max-h-[90dvh] overflow-y-auto">
        <AlertDialogHeader>
            <AlertDialogTitle>Restore {shown?.name}?</AlertDialogTitle>
            <AlertDialogDescription>This email belongs to someone who was on the team before. Check that it's the same person.</AlertDialogDescription>
        </AlertDialogHeader>
        {#if shown}
            <dl class="grid grid-cols-2 gap-x-4 gap-y-3 rounded-lg border bg-card p-4 text-sm">
                {#each [
                    ["Name", shown.name],
                    ["Student ID", shown.sid],
                    ["Role", shown.role],
                    ["Subsystem", shown.subsystem ? `${shown.subsystem}, ${shown.system}` : "None yet"],
                    ["Class of", shown.gradYear],
                    ["Left the team", shown.archivedAt ? new Date(shown.archivedAt).toLocaleDateString("en-US", { month: "short", day: "numeric", year: "numeric" }) : ""]
                ] as [label, value] (label)}
                    <div>
                        <dt class="text-muted-foreground">{label}</dt>
                        <dd class="font-medium break-words">{value}</dd>
                    </div>
                {/each}
            </dl>
        {/if}
        <p class="text-sm text-muted-foreground">The details you entered replace these, and they can sign in to the portal again. Their order history stays. Dues and hazing certificate start as not done.</p>
        <AlertDialogFooter>
            <AlertDialogCancel>Back to form</AlertDialogCancel>
            <AlertDialogAction onclick={onRestore}>Restore member</AlertDialogAction>
        </AlertDialogFooter>
    </AlertDialogContent>
</AlertDialog>
