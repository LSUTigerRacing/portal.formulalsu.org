<script lang="ts">
    import {
        AlertDialog,
        AlertDialogAction,
        AlertDialogCancel,
        AlertDialogContent,
        AlertDialogDescription,
        AlertDialogFooter,
        AlertDialogHeader,
        AlertDialogTitle
    } from "$lib/components/ui/alert-dialog";
    import { Button } from "$lib/components/ui/button";
    import { Label } from "$lib/components/ui/label";
    import { NativeSelect, NativeSelectOption } from "$lib/components/ui/native-select";
    import { Sheet, SheetContent, SheetDescription, SheetFooter, SheetHeader, SheetTitle } from "$lib/components/ui/sheet";
    import { Switch } from "$lib/components/ui/switch";

    import MemberDialog from "./MemberDialog.svelte";

    import { page } from "$app/state";
    import { canAssignRole, isAdmin } from "$lib/permissions";

    import { Role } from "@/common/config/enums.ts";

    import type { TRAPI } from "@/common/typings/api.ts";

    const { user, onClose, onUpdate, onRemove }: {
        user: TRAPI.User | undefined
        onClose: () => void
        onUpdate: (user: TRAPI.User, patch: Partial<TRAPI.User>, done: string) => Promise<boolean>
        onRemove: (user: TRAPI.User) => Promise<void>
    } = $props();

    const me = $derived(page.data.me);
    // Leads read their area's records. Admins change members below Admin; Superadmins change anyone.
    const editable = $derived(Boolean(user) && isAdmin(me) && (user!.id === me.id || canAssignRole(me, user!.role)));
    const removable = $derived(Boolean(user) && isAdmin(me) && user!.id !== me.id && canAssignRole(me, user!.role));

    let editing = $state(false);
    let confirmRemove = $state(false);
    // The switches and role picker change on click. If the save fails, redraw them from `user`, which didn't change.
    let redraw = $state(0);
    const save = async (patch: Partial<TRAPI.User>, done: string): Promise<void> => {
        if (user && !(await onUpdate(user, patch, done))) redraw++;
    };
</script>

<Sheet open={Boolean(user)} onOpenChange={open => !open && onClose()}>
    <SheetContent class="w-full sm:max-w-md overflow-y-auto">
        {#if user}
            <SheetHeader>
                <SheetTitle class="font-display text-xl">{user.name}</SheetTitle>
                <SheetDescription>{user.subsystem}, {user.system}</SheetDescription>
            </SheetHeader>
            <div class="grid gap-6 px-4">
                <dl class="grid grid-cols-2 gap-4 text-sm">
                    <div class="col-span-2"><dt class="text-muted-foreground">Email</dt><dd class="font-medium break-all"><a class="hover:underline underline-offset-4" href="mailto:{user.email}">{user.email}</a></dd></div>
                    <div><dt class="text-muted-foreground">Student ID</dt><dd class="font-medium tabular-nums">{user.sid}</dd></div>
                    <div><dt class="text-muted-foreground">Class of</dt><dd class="font-medium tabular-nums">{user.gradYear}</dd></div>
                    <div><dt class="text-muted-foreground">Shirt size</dt><dd class="font-medium">{user.shirtSize ?? "Not set"}</dd></div>
                </dl>
                {#if editable}<Button variant="outline" class="w-fit" onclick={() => (editing = true)}>Edit details</Button>{/if}

                {#key redraw}
                    <div class="grid gap-2">
                        <Label for="member-role">Role</Label>
                        <NativeSelect
                            id="member-role"
                            class="w-full"
                            value={user.role}
                            disabled={!editable}
                            onchange={event => save({ role: event.currentTarget.value as Role }, `${user.name} is now ${event.currentTarget.value}`)}
                        >
                            {#each Object.values(Role).filter(role => role === user.role || canAssignRole(me, role)) as role (role)}
                                <NativeSelectOption value={role}>{role}</NativeSelectOption>
                            {/each}
                        </NativeSelect>
                    </div>

                    <fieldset class="grid gap-3">
                        <legend class="text-sm font-medium mb-1">Membership</legend>
                        <div class="flex items-center justify-between gap-4 rounded-md border px-3 py-2.5">
                            <Label for="member-fee" class="font-normal">Dues paid</Label>
                            <Switch id="member-fee" disabled={!editable} checked={user.feeStatus} onCheckedChange={checked => save({ feeStatus: checked }, checked ? "Marked dues as paid" : "Marked dues as unpaid")} />
                        </div>
                        <div class="flex items-center justify-between gap-4 rounded-md border px-3 py-2.5">
                            <Label for="member-hazing" class="font-normal">Hazing certificate on file</Label>
                            <Switch id="member-hazing" disabled={!editable} checked={user.hazingStatus} onCheckedChange={checked => save({ hazingStatus: checked }, checked ? "Certificate marked on file" : "Certificate marked missing")} />
                        </div>
                    </fieldset>

                    {#if user.role === Role.Member}
                        <div class="flex items-center justify-between gap-4 rounded-md border px-3 py-2.5">
                            <div class="grid gap-0.5">
                                <Label for="member-projects" class="font-normal">Can create projects</Label>
                                <p class="text-xs text-muted-foreground">Leads and admins can already. Grant it to senior members.</p>
                            </div>
                            <Switch id="member-projects" disabled={!editable} checked={user.canCreateProjects} onCheckedChange={checked => save({ canCreateProjects: checked }, checked ? `${user.name} can create projects` : `${user.name} can't create projects`)} />
                        </div>
                    {/if}
                    {#if !editable}
                        <p class="text-sm text-muted-foreground">{isAdmin(me) ? "Only a Superadmin can change Admins and Superadmins." : "Only admins can change member records."}</p>
                    {/if}
                {/key}
            </div>
            {#if removable}
                <SheetFooter class="border-t">
                    <Button variant="outline" class="text-destructive hover:text-destructive" onclick={() => (confirmRemove = true)}>Remove from team</Button>
                </SheetFooter>
            {/if}
        {/if}
    </SheetContent>
</Sheet>

<MemberDialog
    open={editing}
    {user}
    onClose={() => (editing = false)}
    onSubmit={async ({ name, email, sid, system, subsystem, gradYear }) => {
        if (user && (await onUpdate(user, { name, email, sid, system, subsystem, gradYear }, `Saved ${name}'s details`))) editing = false;
    }}
/>

<AlertDialog bind:open={confirmRemove}>
    <AlertDialogContent>
        <AlertDialogHeader>
            <AlertDialogTitle>Remove {user?.name}?</AlertDialogTitle>
            <AlertDialogDescription>They lose access to the portal and every team app, and come off the roster and their projects. Projects and tasks they created stay. Their record is deleted, or archived if they've filed orders. This can't be undone.</AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
            <AlertDialogCancel>Keep member</AlertDialogCancel>
            <AlertDialogAction class="bg-destructive text-white hover:bg-destructive/90" onclick={() => { confirmRemove = false; if (user) void onRemove(user); }}>Remove member</AlertDialogAction>
        </AlertDialogFooter>
    </AlertDialogContent>
</AlertDialog>
