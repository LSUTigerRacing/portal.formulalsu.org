<script lang="ts">
    import { Button } from "$lib/components/ui/button";
    import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "$lib/components/ui/dialog";

    import { api } from "$lib/modules/API";
    import { orSample, sampleRolloverPreview } from "$lib/sample";
    import { formatDate } from "$lib/utils";

    import type { TRAPI } from "@/common/typings/api.ts";

    /**
     * Shows what starting a new season will do, then does it on confirm. Superadmins only (the API checks too).
     * Nothing changes until "Start" is pressed.
     */
    const { open, current, onClose, onConfirm }: {
        open: boolean
        current: TRAPI.Season
        onClose: () => void
        onConfirm: () => Promise<boolean>
    } = $props();

    let preview = $state<TRAPI.RolloverPreview>();
    let failed = $state(false);
    // Load a fresh preview each time the dialog opens.
    $effect(() => {
        if (!open) return;
        preview = undefined;
        failed = false;
        orSample(api.fetchRolloverPreview(), sampleRolloverPreview).then(
            result => (preview = result.data),
            () => (failed = true)
        );
    });

    let working = $state(false);
    async function start(): Promise<void> {
        working = true;
        if (await onConfirm()) onClose();
        working = false;
    }
</script>

<Dialog {open} onOpenChange={isOpen => !isOpen && onClose()}>
    <DialogContent class="sm:max-w-lg max-h-[90dvh] overflow-y-auto">
        <DialogHeader>
            <DialogTitle>Start a new season</DialogTitle>
            <DialogDescription>This closes {current.name}. It can't be undone from the portal.</DialogDescription>
        </DialogHeader>

        {#if failed}
            <p class="text-sm text-stop">Couldn't load what this would do. Try again in a moment.</p>
        {:else if !preview}
            <p class="text-sm text-muted-foreground">Checking what this would do…</p>
        {:else}
            <ol class="grid gap-3 text-sm list-decimal ps-5">
                <li>Saves how {current.name} ended: roadmap projects, milestones, the roster with roles, and order totals.</li>
                <li>
                    {#if preview.graduates.length}
                        Archives {preview.graduates.length} graduating {preview.graduates.length === 1 ? "member" : "members"}. They keep their record and role but leave the roster and lose access to every team app except the wiki:
                        <span class="block mt-1 text-muted-foreground">{preview.graduates.map(g => `${g.name} (${g.role}, ${g.gradYear})`).join(", ")}</span>
                    {:else}
                        Nobody graduates this season.
                    {/if}
                </li>
                <li>Resets dues and hazing certificate to not done for the {preview.resetCount} {preview.resetCount === 1 ? "member" : "members"} who stay.</li>
                <li>
                    Starts {preview.next.name}: the same phases a year later ({formatDate(preview.next.phases[0]?.start ?? preview.next.competition.date)} to {formatDate(preview.next.competition.date)}), with no milestones yet. Last season's projects leave the roadmap. Adjust the dates with Edit season.
                </li>
            </ol>
            {#if preview.blocked}<p class="text-sm font-medium text-stop" role="status">{preview.blocked}</p>{/if}
        {/if}

        <DialogFooter>
            <Button variant="outline" onclick={onClose}>Cancel</Button>
            <Button variant="destructive" disabled={!preview || Boolean(preview.blocked) || working} onclick={start}>Start {preview?.next.name ?? "new season"}</Button>
        </DialogFooter>
    </DialogContent>
</Dialog>
