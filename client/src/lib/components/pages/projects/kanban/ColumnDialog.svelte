<script lang="ts">
    import { Button } from "$lib/components/ui/button";
    import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "$lib/components/ui/dialog";
    import { Input } from "$lib/components/ui/input";
    import { Label } from "$lib/components/ui/label";

    import { hex } from "./helpers.ts";

    import type { TRAPI } from "@/common/typings/api.ts";

    /** Adds a column, or renames, recolours or deletes `column` when it's given. */
    const { open, column, undeletable, onClose, onSubmit, onDelete }: {
        open: boolean
        column?: TRAPI.ProjectColumn
        /** Why this column can't be deleted, if it can't. The API refuses for the same reasons. */
        undeletable?: string
        onClose: () => void
        onSubmit: (title: string, color: number) => Promise<boolean>
        onDelete: () => Promise<boolean>
    } = $props();

    let title = $state("");
    let color = $state("");
    let saving = $state(false);

    $effect.pre(() => {
        if (!open) return;
        title = column?.title ?? "";
        color = hex(column?.color ?? 0x4b1d8a);
    });

    async function run(save: () => Promise<boolean>): Promise<void> {
        saving = true;
        if (await save()) onClose();
        saving = false;
    }
</script>

<Dialog {open} onOpenChange={next => !next && onClose()}>
    <DialogContent class="sm:max-w-md">
        <form class="grid gap-5" onsubmit={event => { event.preventDefault(); void run(() => onSubmit(title.trim(), Number.parseInt(color.slice(1), 16))); }}>
            <DialogHeader>
                <DialogTitle>{column ? "Edit column" : "Add column"}</DialogTitle>
                <DialogDescription>{column ? (undeletable ?? "It's empty, so it can be deleted.") : "It goes just before the last column, which is where finished tasks live."}</DialogDescription>
            </DialogHeader>
            <div class="grid grid-cols-[1fr_auto] gap-3">
                <div class="grid gap-2">
                    <Label for="column-title">Name</Label>
                    <Input id="column-title" bind:value={title} placeholder="In review" required pattern=".*\S.*" title="Give the column a name" autocomplete="off" />
                </div>
                <div class="grid gap-2">
                    <Label for="column-color">Color</Label>
                    <Input id="column-color" type="color" bind:value={color} class="w-14 p-1" />
                </div>
            </div>
            <DialogFooter>
                {#if column}<Button type="button" variant="ghost" class="sm:me-auto text-destructive hover:text-destructive" disabled={Boolean(undeletable) || saving} onclick={() => run(onDelete)}>Delete column</Button>{/if}
                <Button type="button" variant="outline" onclick={onClose}>Cancel</Button>
                <Button type="submit" disabled={saving}>{column ? "Save changes" : "Add column"}</Button>
            </DialogFooter>
        </form>
    </DialogContent>
</Dialog>
