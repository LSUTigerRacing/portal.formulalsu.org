<script lang="ts" module>
    import type { TRAPI } from "@/common/typings/api.ts";

    export type ProjectDraft = Pick<TRAPI.Project, "title" | "subsystem" | "priority" | "status" | "onRoadmap" | "startDate" | "deadline"> & {
        description: string
        /** Emails. */
        members: string[]
    };
</script>

<script lang="ts">
    import X from "@lucide/svelte/icons/x";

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
    import { Badge } from "$lib/components/ui/badge";
    import { Button } from "$lib/components/ui/button";
    import { Checkbox } from "$lib/components/ui/checkbox";
    import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "$lib/components/ui/dialog";
    import { Input } from "$lib/components/ui/input";
    import { Label } from "$lib/components/ui/label";
    import { NativeSelect, NativeSelectOptGroup, NativeSelectOption } from "$lib/components/ui/native-select";
    import { Textarea } from "$lib/components/ui/textarea";

    import { page } from "$app/state";

    import { config } from "@/common/config/config.ts";
    import { ProjectPriority, ProjectStatus, Subsystem } from "@/common/config/enums.ts";

    /** Creates a project, or edits `project` when it's given. */
    const { open, project, deadline = "", onClose, onSubmit, onDelete }: {
        open: boolean
        project?: TRAPI.Project
        /** The due date a new project starts with. */
        deadline?: string
        onClose: () => void
        /** Returns whether it saved; if not, the form stays open with what was typed. */
        onSubmit: (draft: ProjectDraft) => Promise<boolean>
        onDelete?: () => Promise<void>
    } = $props();

    const blank = (): ProjectDraft => ({
        title: project?.title ?? "",
        description: project?.description ?? "",
        subsystem: project?.subsystem ?? page.data.me.subsystem ?? Subsystem.Frame,
        priority: project?.priority ?? ProjectPriority.Medium,
        status: project?.status ?? ProjectStatus.Draft,
        onRoadmap: project?.onRoadmap ?? true,
        // The API sends dates as midnight UTC, and date inputs want just the day.
        startDate: project?.startDate.slice(0, 10) ?? new Date().toLocaleDateString("en-CA"),
        deadline: project?.deadline.slice(0, 10) ?? deadline,
        members: project?.users.map(user => user.email) ?? []
    });

    let draft = $state(blank());
    let email = $state("");
    let saving = $state(false);
    let confirmDelete = $state(false);

    // Start from what's saved each time the form opens.
    $effect.pre(() => {
        if (!open) return;
        draft = blank();
        email = "";
    });

    const nameOf = (address: string): string => project?.users.find(user => user.email === address)?.name ?? address;

    function addMember(): void {
        const address = email.trim().toLowerCase();
        if (address && !draft.members.some(member => member.toLowerCase() === address)) draft.members.push(address);
        email = "";
    }

    async function submit(event: SubmitEvent): Promise<void> {
        event.preventDefault();
        // Someone typed an address and went straight to Save.
        addMember();
        saving = true;
        if (await onSubmit($state.snapshot(draft))) onClose();
        saving = false;
    }
</script>

<Dialog {open} onOpenChange={next => !next && onClose()}>
    <DialogContent class="sm:max-w-2xl max-h-[90dvh] overflow-y-auto">
        <form onsubmit={submit} class="grid gap-5">
            <DialogHeader>
                <DialogTitle>{project ? "Edit project" : "New project"}</DialogTitle>
                <DialogDescription>{project ? "Changes show for everyone on the team." : "It starts with a To do, In progress, Done board."}</DialogDescription>
            </DialogHeader>

            <div class="grid gap-4 sm:grid-cols-6">
                <div class="grid gap-2 sm:col-span-6">
                    <Label for="project-title">Project name</Label>
                    <Input id="project-title" bind:value={draft.title} placeholder="Rear uprights" required autocomplete="off" />
                </div>
                <div class="grid gap-2 sm:col-span-6">
                    <Label for="project-description">Description <span class="text-muted-foreground font-normal">(optional)</span></Label>
                    <Textarea id="project-description" bind:value={draft.description} placeholder="What it is, and what finished looks like." />
                </div>
                <div class="grid gap-2 sm:col-span-2">
                    <Label for="project-subsystem">Subsystem</Label>
                    <NativeSelect id="project-subsystem" class="w-full" bind:value={draft.subsystem}>
                        {#each Object.entries(config.systems) as [system, subsystems] (system)}
                            <NativeSelectOptGroup label={system}>
                                {#each subsystems as subsystem (subsystem)}
                                    <NativeSelectOption value={subsystem}>{subsystem}</NativeSelectOption>
                                {/each}
                            </NativeSelectOptGroup>
                        {/each}
                    </NativeSelect>
                </div>
                <div class="grid gap-2 sm:col-span-2">
                    <Label for="project-status">Status</Label>
                    <NativeSelect id="project-status" class="w-full" bind:value={draft.status}>
                        {#each Object.values(ProjectStatus) as status (status)}
                            <NativeSelectOption value={status}>{status}</NativeSelectOption>
                        {/each}
                    </NativeSelect>
                </div>
                <div class="grid gap-2 sm:col-span-2">
                    <Label for="project-priority">Priority</Label>
                    <NativeSelect id="project-priority" class="w-full" bind:value={draft.priority}>
                        {#each Object.values(ProjectPriority) as priority (priority)}
                            <NativeSelectOption value={priority}>{priority}</NativeSelectOption>
                        {/each}
                    </NativeSelect>
                </div>
                <div class="grid gap-2 sm:col-span-3">
                    <Label for="project-start">Start date</Label>
                    <Input id="project-start" type="date" bind:value={draft.startDate} required />
                </div>
                <div class="grid gap-2 sm:col-span-3">
                    <Label for="project-deadline">Due date</Label>
                    <Input id="project-deadline" type="date" min={draft.startDate} bind:value={draft.deadline} required />
                </div>
            </div>

            <div class="grid gap-2">
                <Label for="project-member">Members</Label>
                {#if draft.members.length}
                    <ul class="flex flex-wrap gap-1.5">
                        {#each draft.members as member, i (member)}
                            <li>
                                <Badge variant="secondary" class="bg-accent text-accent-foreground py-1 ps-2.5 pe-1 text-sm">
                                    <span title={member}>{nameOf(member)}</span>
                                    <button type="button" class="grid place-items-center size-6 rounded-full hover:bg-primary/10" aria-label="Remove {nameOf(member)}" onclick={() => draft.members.splice(i, 1)}><X class="size-3.5" /></button>
                                </Badge>
                            </li>
                        {/each}
                    </ul>
                {/if}
                <div class="flex gap-2">
                    <Input
                        id="project-member"
                        type="email"
                        bind:value={email}
                        placeholder="name@lsu.edu"
                        autocomplete="off"
                        onkeydown={event => {
                            // Enter adds the person instead of submitting the whole form.
                            if (event.key === "Enter" && email) {
                                event.preventDefault();
                                addMember();
                            }
                        }}
                    />
                    <Button type="button" variant="outline" onclick={addMember} disabled={!email}>Add</Button>
                </div>
                <p class="text-xs text-muted-foreground">{project ? "Tasks can be assigned to anyone here." : "You're added automatically."} Anyone you add needs a member record first.</p>
            </div>

            <div class="flex items-start gap-3">
                <Checkbox id="project-roadmap" bind:checked={draft.onRoadmap} class="mt-0.5" />
                <div class="grid gap-1">
                    <Label for="project-roadmap">Counts toward the season roadmap</Label>
                    <p class="text-sm text-muted-foreground">Untick for projects that aren't part of building the car.</p>
                </div>
            </div>

            <DialogFooter>
                {#if onDelete}<Button type="button" variant="ghost" class="sm:me-auto text-destructive hover:text-destructive" onclick={() => (confirmDelete = true)}>Delete project</Button>{/if}
                <Button type="button" variant="outline" onclick={onClose}>Cancel</Button>
                <Button type="submit" disabled={saving}>{saving ? "Saving…" : project ? "Save changes" : "Create project"}</Button>
            </DialogFooter>
        </form>
    </DialogContent>
</Dialog>

<AlertDialog bind:open={confirmDelete}>
    <AlertDialogContent>
        <AlertDialogHeader>
            <AlertDialogTitle>Delete {project?.title}?</AlertDialogTitle>
            <AlertDialogDescription>Its board and every task on it are deleted too. This can't be undone. To keep the record, set the status to Completed or On Hold instead.</AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
            <AlertDialogCancel>Keep project</AlertDialogCancel>
            <AlertDialogAction class="bg-destructive text-white hover:bg-destructive/90" onclick={() => { confirmDelete = false; void onDelete?.(); }}>Delete project</AlertDialogAction>
        </AlertDialogFooter>
    </AlertDialogContent>
</AlertDialog>
