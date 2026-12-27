<script lang="ts">
    import Check from "@lucide/svelte/icons/check";
    import CircleAlert from "@lucide/svelte/icons/circle-alert";
    import { toast } from "svelte-sonner";

    import { Avatar, AvatarFallback, AvatarImage } from "$lib/components/ui/avatar";
    import { Button } from "$lib/components/ui/button";
    import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "$lib/components/ui/dialog";
    import { Input } from "$lib/components/ui/input";
    import { Label } from "$lib/components/ui/label";
    import { NativeSelect, NativeSelectOption } from "$lib/components/ui/native-select";

    import PageHeader from "$lib/components/layout/PageHeader.svelte";

    import { membershipChecklist } from "$lib/membership.ts";
    import { api } from "$lib/modules/API";
    import { initials } from "$lib/utils";

    import { ShirtSize } from "@/common/config/enums.ts";

    const { data } = $props();

    // Follows `data.me`, but can be overwritten so a saved edit shows without reloading.
    let me = $derived(data.me);

    const checklist = $derived(membershipChecklist(me));
    const remaining = $derived(checklist.filter(item => !item.done).length);

    let editing = $state(false);
    let saving = $state(false);
    let draft = $state({ name: "", gradYear: 0, shirtSize: ShirtSize.M });

    function startEdit(): void {
        draft = { name: me.name, gradYear: me.gradYear, shirtSize: me.shirtSize };
        editing = true;
    }

    async function save(event: SubmitEvent): Promise<void> {
        event.preventDefault();
        saving = true;
        try {
            if (!data.sampleMe) await api.updateUser(me.id, draft);
            me = { ...me, ...draft };
            editing = false;
            toast.success("Profile saved", data.sampleMe ? { description: "Sample data: this change isn't saved." } : undefined);
        } catch {
            toast.error("Couldn't save your profile. Check your connection and try again.");
        } finally {
            saving = false;
        }
    }
</script>

<PageHeader title="Profile" description="Your details and membership status." sample={data.sampleMe}>
    {#snippet actions()}
        <Button variant="outline" onclick={startEdit}>Edit profile</Button>
    {/snippet}
</PageHeader>

<div class="grid gap-8 @3xl:grid-cols-5">
    <section aria-label="Your details" class="@3xl:col-span-3 rounded-lg border bg-card p-6">
        <div class="flex items-center gap-4">
            <Avatar class="size-16">
                <AvatarImage src={me.avatar} alt="" />
                <AvatarFallback class="bg-secondary text-secondary-foreground text-xl font-display font-semibold">{initials(me.name)}</AvatarFallback>
            </Avatar>
            <div>
                <h2 class="text-2xl font-semibold">{me.name}</h2>
                <p class="text-muted-foreground">{me.role}{me.subsystem ? `, ${me.subsystem}` : ""}</p>
            </div>
        </div>
        <dl class="mt-6 grid grid-cols-2 gap-x-6 gap-y-4 text-sm">
            <div><dt class="text-muted-foreground">Email</dt><dd class="font-medium break-all">{me.email}</dd></div>
            <div><dt class="text-muted-foreground">Student ID</dt><dd class="font-medium tabular-nums">{me.sid}</dd></div>
            <div><dt class="text-muted-foreground">System</dt><dd class="font-medium">{me.system ?? "Not assigned yet"}</dd></div>
            <div><dt class="text-muted-foreground">Subsystem</dt><dd class="font-medium">{me.subsystem ?? "Not assigned yet"}</dd></div>
            <div><dt class="text-muted-foreground">Graduation</dt><dd class="font-medium tabular-nums">{me.gradYear}</dd></div>
            <div><dt class="text-muted-foreground">Shirt size</dt><dd class="font-medium">{me.shirtSize ?? "Not set"}</dd></div>
        </dl>
    </section>

    <section aria-labelledby="checklist-heading" class="@3xl:col-span-2">
        <h2 id="checklist-heading" class="text-lg font-semibold">Membership checklist</h2>
        <p class="text-sm text-muted-foreground mb-3">
            {remaining ? `${remaining} ${remaining === 1 ? "item needs" : "items need"} your attention.` : "You're all set for the season."}
        </p>
        <ul class="rounded-lg border bg-card divide-y">
            {#each checklist as item (item.label)}
                <li class="flex gap-3 px-4 py-3">
                    {#if item.done}
                        <Check class="size-5 shrink-0 text-go" aria-hidden="true" />
                    {:else}
                        <CircleAlert class="size-5 shrink-0 text-caution" aria-hidden="true" />
                    {/if}
                    <div>
                        <p class="font-medium">{item.label} <span class="sr-only">{item.done ? "done" : "to do"}</span></p>
                        {#if !item.done}<p class="text-sm text-muted-foreground">{item.todo}</p>{/if}
                    </div>
                </li>
            {/each}
        </ul>
    </section>
</div>

<Dialog bind:open={editing}>
    <DialogContent>
        <form onsubmit={save} class="grid gap-5">
            <DialogHeader>
                <DialogTitle>Edit profile</DialogTitle>
                <DialogDescription>Changes are visible to leads and admins.</DialogDescription>
            </DialogHeader>
            <div class="grid gap-2">
                <Label for="profile-name">Full name</Label>
                <Input id="profile-name" bind:value={draft.name} required autocomplete="name" />
            </div>
            <div class="grid grid-cols-2 gap-4">
                <div class="grid gap-2">
                    <Label for="profile-grad">Graduation year</Label>
                    <Input id="profile-grad" type="number" min={2020} max={2040} bind:value={draft.gradYear} required />
                </div>
                <div class="grid gap-2">
                    <Label for="profile-shirt">Shirt size</Label>
                    <NativeSelect id="profile-shirt" bind:value={draft.shirtSize}>
                        {#each Object.values(ShirtSize) as size (size)}
                            <NativeSelectOption value={size}>{size}</NativeSelectOption>
                        {/each}
                    </NativeSelect>
                </div>
            </div>
            <DialogFooter>
                <Button variant="outline" type="button" onclick={() => (editing = false)}>Cancel</Button>
                <Button type="submit" disabled={saving}>{saving ? "Saving…" : "Save changes"}</Button>
            </DialogFooter>
        </form>
    </DialogContent>
</Dialog>
