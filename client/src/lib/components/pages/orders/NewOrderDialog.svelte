<script lang="ts">
    import Plus from "@lucide/svelte/icons/plus";
    import Trash2 from "@lucide/svelte/icons/trash-2";

    import { Button } from "$lib/components/ui/button";
    import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "$lib/components/ui/dialog";
    import { Input } from "$lib/components/ui/input";
    import { Label } from "$lib/components/ui/label";
    import { NativeSelect, NativeSelectOption } from "$lib/components/ui/native-select";
    import { Textarea } from "$lib/components/ui/textarea";

    import { page } from "$app/state";
    import { formatMoney } from "$lib/utils";

    import { REQUIRED_APPROVALS } from "./status.ts";

    import { Subsystem } from "@/common/config/enums.ts";

    import type { TRAPI } from "@/common/typings/api.ts";

    type Draft = Pick<TRAPI.Order, "name" | "subsystem" | "deadline" | "notes" | "items">;

    const { open, onClose, onSubmit }: {
        open: boolean
        onClose: () => void
        onSubmit: (draft: Draft) => Promise<void>
    } = $props();

    const blankItem = (): TRAPI.OrderItem => ({ id: crypto.randomUUID(), name: "", partNumber: "", supplier: "", url: "", quantity: 1, price: 0 });
    const blank = (): Draft => ({ name: "", subsystem: page.data.me.subsystem ?? Subsystem.Frame, deadline: "", notes: "", items: [blankItem()] });

    let draft = $state(blank());
    let submitting = $state(false);

    // Start fresh each time the form opens.
    $effect.pre(() => {
        if (open) draft = blank();
    });

    const total = $derived(draft.items.reduce((sum, item) => sum + (item.price || 0) * (item.quantity || 0), 0));
    const today = new Date().toISOString().slice(0, 10);

    async function submit(event: SubmitEvent): Promise<void> {
        event.preventDefault();
        submitting = true;
        try {
            await onSubmit($state.snapshot(draft));
        } finally {
            submitting = false;
        }
    }
</script>

<Dialog {open} onOpenChange={isOpen => !isOpen && onClose()}>
    <DialogContent class="sm:max-w-2xl max-h-[90dvh] overflow-y-auto">
        <form onsubmit={submit} class="grid gap-6">
            <DialogHeader>
                <DialogTitle>Request parts</DialogTitle>
                <DialogDescription>
                    Finance orders it after {REQUIRED_APPROVALS} approvals. You can follow its progress on the Orders page.
                </DialogDescription>
            </DialogHeader>

            <div class="grid gap-4 sm:grid-cols-6">
                <div class="grid gap-2 sm:col-span-6">
                    <Label for="order-name">What are you ordering?</Label>
                    <Input id="order-name" bind:value={draft.name} required />
                </div>
                <div class="grid gap-2 sm:col-span-3">
                    <Label for="order-subsystem">Subsystem</Label>
                    <NativeSelect id="order-subsystem" class="w-full" bind:value={draft.subsystem}>
                        {#each Object.values(Subsystem) as subsystem (subsystem)}
                            <NativeSelectOption value={subsystem}>{subsystem}</NativeSelectOption>
                        {/each}
                    </NativeSelect>
                </div>
                <div class="grid gap-2 sm:col-span-3">
                    <Label for="order-deadline">Needed by</Label>
                    <Input id="order-deadline" type="date" min={today} bind:value={draft.deadline} required />
                </div>
            </div>

            <fieldset class="grid gap-3">
                <legend class="text-sm font-medium mb-2">Parts</legend>
                {#each draft.items as item, i (item.id)}
                    <div class="rounded-md border p-3 grid gap-3 sm:grid-cols-6">
                        <div class="grid gap-1.5 sm:col-span-3">
                            <Label for="item-name-{i}" class="text-xs">Part name</Label>
                            <Input id="item-name-{i}" bind:value={item.name} required />
                        </div>
                        <div class="grid gap-1.5 sm:col-span-3">
                            <Label for="item-supplier-{i}" class="text-xs">Supplier</Label>
                            <Input id="item-supplier-{i}" bind:value={item.supplier} required />
                        </div>
                        <div class="grid gap-1.5 sm:col-span-2">
                            <Label for="item-part-{i}" class="text-xs">Part number</Label>
                            <Input id="item-part-{i}" bind:value={item.partNumber} required />
                        </div>
                        <div class="grid gap-1.5 sm:col-span-4">
                            <Label for="item-url-{i}" class="text-xs">Product link</Label>
                            <Input id="item-url-{i}" type="url" bind:value={item.url} placeholder="https://" required />
                        </div>
                        <div class="grid gap-1.5 sm:col-span-2">
                            <Label for="item-qty-{i}" class="text-xs">Quantity</Label>
                            <Input id="item-qty-{i}" type="number" min={1} step={1} bind:value={item.quantity} required />
                        </div>
                        <div class="grid gap-1.5 sm:col-span-2">
                            <Label for="item-price-{i}" class="text-xs">Unit price ($)</Label>
                            <Input id="item-price-{i}" type="number" min={0} step={0.01} bind:value={item.price} required />
                        </div>
                        <div class="sm:col-span-2 flex items-end justify-between gap-2">
                            <span class="text-sm font-semibold tabular-nums pb-2">{formatMoney((item.price || 0) * (item.quantity || 0))}</span>
                            {#if draft.items.length > 1}
                                <Button type="button" variant="ghost" size="icon" aria-label="Remove part {i + 1}" onclick={() => draft.items.splice(i, 1)}>
                                    <Trash2 />
                                </Button>
                            {/if}
                        </div>
                    </div>
                {/each}
                <Button type="button" variant="outline" class="w-fit" onclick={() => draft.items.push(blankItem())}>
                    <Plus aria-hidden="true" /> Add another part
                </Button>
            </fieldset>

            <div class="grid gap-2">
                <Label for="order-notes">Notes for reviewers <span class="text-muted-foreground font-normal">(optional)</span></Label>
                <Textarea id="order-notes" bind:value={draft.notes} placeholder="Why it's needed, alternatives you considered…" />
            </div>

            <DialogFooter class="sticky bottom-0 -mx-6 -mb-6 px-6 py-4 border-t bg-background items-center sm:justify-between">
                <p class="text-sm">Total <span class="font-display text-lg font-semibold tabular-nums ms-1">{formatMoney(total)}</span></p>
                <div class="flex gap-2">
                    <Button type="button" variant="outline" onclick={onClose}>Cancel</Button>
                    <Button type="submit" disabled={submitting}>{submitting ? "Submitting…" : "Submit for review"}</Button>
                </div>
            </DialogFooter>
        </form>
    </DialogContent>
</Dialog>
