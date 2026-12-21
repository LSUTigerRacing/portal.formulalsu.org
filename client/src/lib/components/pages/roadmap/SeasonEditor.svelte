<script lang="ts">
    import Plus from "@lucide/svelte/icons/plus";
    import Trash from "@lucide/svelte/icons/trash-2";

    import { Button } from "$lib/components/ui/button";
    import { Checkbox } from "$lib/components/ui/checkbox";
    import { Input } from "$lib/components/ui/input";
    import { Label } from "$lib/components/ui/label";
    import { Sheet, SheetContent, SheetDescription, SheetFooter, SheetHeader, SheetTitle } from "$lib/components/ui/sheet";

    import type { TRAPI } from "@/common/typings/api.ts";

    /** Edits a copy of the season; nothing changes until Save. Leads and admins only (the API checks too). */
    const { season, open, onClose, onSave }: {
        season: TRAPI.Season
        open: boolean
        onClose: () => void
        onSave: (season: TRAPI.Season) => Promise<boolean>
    } = $props();

    // Start from what's saved each time the sheet opens.
    let draft = $state<TRAPI.Season>();
    $effect.pre(() => {
        if (open) draft = structuredClone($state.snapshot(season));
    });

    // Same rules as `SeasonDto.Problem()` in the API; change both together.
    const problem = $derived(
        !draft
            ? "Loading"
            : !draft.name.trim() || !draft.competition.name.trim() || !draft.competition.date
            ? "The season and competition need names and a date."
            : !draft.phases.length
              ? "The season needs at least one phase."
              : draft.phases.some(p => !p.name.trim() || !p.start || !p.end)
                ? "Every phase needs a name and dates."
                : draft.phases.some(p => p.end < p.start)
                  ? "A phase can't end before it starts."
                  : draft.milestones.some(m => !m.title.trim() || !m.date)
                    ? "Every milestone needs a title and a date."
                    : null
    );

    let saving = $state(false);
    async function save(event: SubmitEvent): Promise<void> {
        event.preventDefault();
        if (problem || !draft) return;
        saving = true;
        if (await onSave($state.snapshot(draft))) onClose();
        saving = false;
    }

    const lastDate = (): string => draft!.phases.at(-1)?.end ?? draft!.competition.date;
</script>

<Sheet {open} onOpenChange={next => !next && onClose()}>
    <SheetContent class="w-full sm:max-w-xl overflow-y-auto">
        {#if draft}
        <form onsubmit={save} class="flex flex-col min-h-full">
            <SheetHeader>
                <SheetTitle class="font-display text-xl">Edit season</SheetTitle>
                <SheetDescription>Phases and milestones frame the roadmap. Projects land in the phase their deadline is in.</SheetDescription>
            </SheetHeader>

            <div class="grid gap-6 px-4 grow">
                <div class="grid gap-2">
                    <Label for="season-name">Season</Label>
                    <Input id="season-name" bind:value={draft.name} required />
                </div>
                <div class="grid grid-cols-[1fr_auto] gap-3">
                    <div class="grid gap-2">
                        <Label for="season-competition">Competition</Label>
                        <Input id="season-competition" bind:value={draft.competition.name} required />
                    </div>
                    <div class="grid gap-2">
                        <Label for="season-competition-date">Date</Label>
                        <Input id="season-competition-date" type="date" bind:value={draft.competition.date} required />
                    </div>
                </div>

                <fieldset class="grid gap-3">
                    <legend class="font-semibold mb-1">Phases</legend>
                    {#each draft.phases as phase, i (i)}
                        <div class="grid gap-2 rounded-md border p-3">
                            <div class="flex gap-2">
                                <Input aria-label="Phase {i + 1} name" placeholder="Phase name" bind:value={phase.name} required />
                                <Button type="button" variant="ghost" size="icon" aria-label="Remove {phase.name || `phase ${i + 1}`}" onclick={() => draft!.phases.splice(i, 1)}><Trash /></Button>
                            </div>
                            <Input aria-label="Phase {i + 1} summary" placeholder="What happens in this phase" bind:value={phase.summary} />
                            <div class="grid grid-cols-2 gap-2">
                                <Input type="date" aria-label="Phase {i + 1} start" bind:value={phase.start} required />
                                <Input type="date" aria-label="Phase {i + 1} end" bind:value={phase.end} required />
                            </div>
                        </div>
                    {/each}
                    <Button type="button" variant="outline" onclick={() => draft!.phases.push({ name: "", summary: "", start: lastDate(), end: lastDate() })}><Plus /> Add phase</Button>
                </fieldset>

                <fieldset class="grid gap-2">
                    <legend class="font-semibold mb-1">Milestones</legend>
                    {#each draft.milestones as milestone, i (i)}
                        <div class="grid grid-cols-[auto_1fr_auto_auto] items-center gap-2">
                            <Checkbox aria-label="{milestone.title || `Milestone ${i + 1}`} done" bind:checked={milestone.done} />
                            <Input aria-label="Milestone {i + 1} title" placeholder="Milestone" bind:value={milestone.title} required />
                            <Input type="date" class="w-40" aria-label="Milestone {i + 1} date" bind:value={milestone.date} required />
                            <Button type="button" variant="ghost" size="icon" aria-label="Remove {milestone.title || `milestone ${i + 1}`}" onclick={() => draft!.milestones.splice(i, 1)}><Trash /></Button>
                        </div>
                    {:else}
                        <p class="text-sm text-muted-foreground">No milestones yet.</p>
                    {/each}
                    <Button type="button" variant="outline" onclick={() => draft!.milestones.push({ title: "", date: draft!.phases[0]?.start ?? draft!.competition.date, done: false })}><Plus /> Add milestone</Button>
                </fieldset>
            </div>

            <SheetFooter class="border-t mt-6">
                {#if problem}<p class="text-sm text-stop" role="status">{problem}</p>{/if}
                <div class="flex gap-2 justify-end">
                    <Button type="button" variant="outline" onclick={onClose}>Cancel</Button>
                    <Button type="submit" disabled={Boolean(problem) || saving}>Save season</Button>
                </div>
            </SheetFooter>
        </form>
        {/if}
    </SheetContent>
</Sheet>
