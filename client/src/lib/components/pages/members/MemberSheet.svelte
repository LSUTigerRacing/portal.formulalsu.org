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

    import { Role } from "@/common/config/enums.ts";

    import type { TRAPI } from "@/common/typings/api.ts";

    const { user, onClose, onUpdate, onRemove }: {
        user: TRAPI.User | undefined
        onClose: () => void
        onUpdate: (user: TRAPI.User, patch: Partial<TRAPI.User>, done: string) => Promise<boolean>
        onRemove: (user: TRAPI.User) => Promise<void>
    } = $props();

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

                {#key redraw}
                    <div class="grid gap-2">
                        <Label for="member-role">Role</Label>
                        <NativeSelect
                            id="member-role"
                            class="w-full"
                            value={user.role}
                            onchange={event => save({ role: event.currentTarget.value as Role }, `${user.name} is now ${event.currentTarget.value}`)}
                        >
                            {#each Object.values(Role) as role (role)}
                                <NativeSelectOption value={role}>{role}</NativeSelectOption>
                            {/each}
                        </NativeSelect>
                    </div>

                    <fieldset class="grid gap-3">
                        <legend class="text-sm font-medium mb-1">Membership</legend>
                        <div class="flex items-center justify-between gap-4 rounded-md border px-3 py-2.5">
                            <Label for="member-fee" class="font-normal">Dues paid</Label>
                            <Switch id="member-fee" checked={user.feeStatus} onCheckedChange={checked => save({ feeStatus: checked }, checked ? "Marked dues as paid" : "Marked dues as unpaid")} />
                        </div>
                        <div class="flex items-center justify-between gap-4 rounded-md border px-3 py-2.5">
                            <Label for="member-hazing" class="font-normal">Hazing certificate on file</Label>
                            <Switch id="member-hazing" checked={user.hazingStatus} onCheckedChange={checked => save({ hazingStatus: checked }, checked ? "Certificate marked on file" : "Certificate marked missing")} />
                        </div>
                    </fieldset>
                {/key}
            </div>
            <SheetFooter class="border-t">
                <Button variant="outline" class="text-destructive hover:text-destructive" onclick={() => (confirmRemove = true)}>Remove from team</Button>
            </SheetFooter>
        {/if}
    </SheetContent>
</Sheet>

<AlertDialog bind:open={confirmRemove}>
    <AlertDialogContent>
        <AlertDialogHeader>
            <AlertDialogTitle>Remove {user?.name}?</AlertDialogTitle>
            <AlertDialogDescription>They lose access to the portal and are taken off their projects. This can't be undone.</AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
            <AlertDialogCancel>Keep member</AlertDialogCancel>
            <AlertDialogAction class="bg-destructive text-white hover:bg-destructive/90" onclick={() => { confirmRemove = false; if (user) void onRemove(user); }}>Remove member</AlertDialogAction>
        </AlertDialogFooter>
    </AlertDialogContent>
</AlertDialog>
