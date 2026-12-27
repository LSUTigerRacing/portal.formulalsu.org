<script lang="ts">
    import { Button } from "$lib/components/ui/button";
    import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "$lib/components/ui/dialog";
    import { Input } from "$lib/components/ui/input";
    import { Label } from "$lib/components/ui/label";
    import { NativeSelect, NativeSelectOption } from "$lib/components/ui/native-select";

    import { config } from "@/common/config/config.ts";
    import { page } from "$app/state";
    import { canAssignRole } from "$lib/permissions";

    import { Role, ShirtSize, Subsystem, System } from "@/common/config/enums.ts";

    import type { TRAPI } from "@/common/typings/api.ts";

    type NewUser = Omit<TRAPI.User, "id" | "avatar" | "createdAt" | "updatedAt" | "lastSeenAt" | "lastContributedAt" | "activity">;

    /** Adds a member, or edits `user`'s details when it's given. Role, dues and paperwork are in `MemberDetails.svelte`. */
    const { open, user, onClose, onSubmit }: {
        open: boolean
        user?: TRAPI.User
        onClose: () => void
        onSubmit: (user: NewUser) => Promise<void>
    } = $props();

    const blank = (): NewUser => ({
        name: "",
        email: "",
        sid: 0,
        role: Role.Member,
        system: System.Chassis,
        subsystem: Subsystem.Frame,
        gradYear: new Date().getFullYear() + 2,
        shirtSize: ShirtSize.M,
        feeStatus: false,
        hazingStatus: false,
        canCreateProjects: false
    });

    let draft = $state(blank());
    // Kept as text so the field starts empty; converted to a number on submit.
    let sid = $state("");
    let submitting = $state(false);

    $effect.pre(() => {
        if (open) {
            draft = user ? { ...user } : blank();
            sid = user ? String(user.sid) : "";
        }
    });

    // Only offer subsystems that belong to the chosen system.
    const subsystems = $derived(draft.system ? config.systems[draft.system] : []);
    $effect(() => {
        if (!draft.subsystem || !subsystems.includes(draft.subsystem)) draft.subsystem = subsystems[0] ?? null;
    });

    async function submit(event: SubmitEvent): Promise<void> {
        event.preventDefault();
        submitting = true;
        try {
            // A text input gives back a string, so turn the ID into a number before sending it.
            await onSubmit({ ...$state.snapshot(draft), sid: Number(sid) });
        } finally {
            submitting = false;
        }
    }
</script>

<Dialog {open} onOpenChange={isOpen => !isOpen && onClose()}>
    <DialogContent class="sm:max-w-lg max-h-[90dvh] overflow-y-auto">
        <form onsubmit={submit} class="grid gap-5">
            <DialogHeader>
                <DialogTitle>{user ? "Edit details" : "Add member"}</DialogTitle>
                <DialogDescription>{user ? "They sign in with this email, so changing it moves their team app access to the new one." : "Adding them also lets them sign in to the portal with this email. Give them other team apps on App access."}</DialogDescription>
            </DialogHeader>
            <div class="grid gap-4 sm:grid-cols-2">
                <div class="grid gap-2 sm:col-span-2">
                    <Label for="new-name">Full name</Label>
                    <Input id="new-name" bind:value={draft.name} required autocomplete="off" />
                </div>
                <div class="grid gap-2">
                    <Label for="new-email">LSU email</Label>
                    <Input id="new-email" type="email" bind:value={draft.email} pattern=".+@lsu\.edu" title="Use an @lsu.edu address" placeholder="name@lsu.edu" required />
                </div>
                <div class="grid gap-2">
                    <Label for="new-sid">Student ID (89 number)</Label>
                    <Input id="new-sid" type="text" inputmode="numeric" pattern={"89[0-9]{7}"} title="9 digits starting with 89" bind:value={sid} required />
                </div>
                <div class="grid gap-2">
                    <Label for="new-system">System</Label>
                    <NativeSelect id="new-system" class="w-full" bind:value={() => draft.system ?? "", value => (draft.system = value || null)}>
                        <!-- Someone who has a subsystem can be moved, but not back to none. -->
                        {#if !user?.system}<NativeSelectOption value="">None yet</NativeSelectOption>{/if}
                        {#each Object.values(System) as s (s)}
                            <NativeSelectOption value={s}>{s}</NativeSelectOption>
                        {/each}
                    </NativeSelect>
                </div>
                <div class="grid gap-2">
                    <Label for="new-subsystem">Subsystem</Label>
                    <NativeSelect id="new-subsystem" class="w-full" bind:value={() => draft.subsystem ?? "", value => (draft.subsystem = value || null)} disabled={!draft.system}>
                        {#if !draft.system}<NativeSelectOption value="">None yet</NativeSelectOption>{/if}
                        {#each subsystems as s (s)}
                            <NativeSelectOption value={s}>{s}</NativeSelectOption>
                        {/each}
                    </NativeSelect>
                </div>
                {#if !user}<div class="grid gap-2">
                    <Label for="new-role">Role</Label>
                    <NativeSelect id="new-role" class="w-full" bind:value={draft.role}>
                        {#each Object.values(Role).filter(r => canAssignRole(page.data.me, r)) as r (r)}
                            <NativeSelectOption value={r}>{r}</NativeSelectOption>
                        {/each}
                    </NativeSelect>
                </div>{/if}
                <div class="grid gap-2">
                    <Label for="new-grad">Graduation year</Label>
                    <Input id="new-grad" type="number" min={2020} max={2040} bind:value={draft.gradYear} required />
                </div>
            </div>
            <DialogFooter>
                <Button type="button" variant="outline" onclick={onClose}>Cancel</Button>
                <Button type="submit" disabled={submitting}>{submitting ? "Saving…" : user ? "Save changes" : "Add member"}</Button>
            </DialogFooter>
        </form>
    </DialogContent>
</Dialog>
