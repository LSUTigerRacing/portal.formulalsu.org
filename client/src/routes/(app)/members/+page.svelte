<script lang="ts">
    import { invalidateAll } from "$app/navigation";
    import ChevronDown from "@lucide/svelte/icons/chevron-down";
    import ListFilter from "@lucide/svelte/icons/list-filter";
    import Search from "@lucide/svelte/icons/search";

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
    import { Avatar, AvatarFallback, AvatarImage } from "$lib/components/ui/avatar";
    import { Button } from "$lib/components/ui/button";
    import { Checkbox } from "$lib/components/ui/checkbox";
    import {
        DropdownMenu,
        DropdownMenuContent,
        DropdownMenuGroup,
        DropdownMenuGroupHeading,
        DropdownMenuRadioGroup,
        DropdownMenuRadioItem,
        DropdownMenuSeparator,
        DropdownMenuTrigger
    } from "$lib/components/ui/dropdown-menu";
    import { Input } from "$lib/components/ui/input";
    import { NativeSelect, NativeSelectOption } from "$lib/components/ui/native-select";

    import PageHeader from "$lib/components/layout/PageHeader.svelte";
    import MemberDialog from "$lib/components/pages/members/MemberDialog.svelte";
    import MemberDetails from "$lib/components/pages/members/MemberDetails.svelte";
    import RestoreDialog from "$lib/components/pages/members/RestoreDialog.svelte";

    import { api } from "$lib/modules/API";
    import { isAdmin } from "$lib/permissions";
    import { saveChange, type SaveArgs } from "$lib/save.ts";
    import { initials, lastDate } from "$lib/utils";

    import { System } from "@/common/config/enums.ts";

    import type { TRAPI } from "@/common/typings/api.ts";

    type NewUser = Omit<TRAPI.User, "id" | "avatar" | "createdAt" | "updatedAt" | "lastSeenAt" | "lastContributedAt" | "activity">;

    const { data } = $props();

    let users = $state<TRAPI.User[]>([]);
    $effect.pre(() => {
        users = structuredClone(data.users);
    });

    interface View {
        label: string
        match: (user: TRAPI.User) => boolean
    }
    const ALL = "All members";
    const INACTIVE = "Inactive";
    const VIEWING = "Viewing only";
    // The questions admins ask most. Leads don't see activity: only admins act on it.
    const viewGroups = $derived<Array<{ title: string, views: View[] }>>([
        {
            title: "Paperwork",
            views: [
                { label: "Dues unpaid", match: u => !u.feeStatus },
                { label: "Certificate missing", match: u => !u.hazingStatus }
            ]
        },
        ...(isAdmin(data.me)
            ? [
                  {
                      title: "Activity, last 60 days",
                      views: [
                          { label: INACTIVE, match: (u: TRAPI.User) => u.activity === "Inactive" },
                          { label: VIEWING, match: (u: TRAPI.User) => u.activity === "Viewing only" }
                      ]
                  }
              ]
            : [])
    ]);
    let view = $state(ALL);
    const match = $derived(viewGroups.flatMap(group => group.views).find(({ label }) => label === view)?.match ?? (() => true));
    /** The two activity lists are for deciding who stays, so their rows can be ticked. */
    const reviewing = $derived(view === INACTIVE || view === VIEWING);

    const UNASSIGNED = "none";
    let system = $state<System | typeof UNASSIGNED | "">("");
    let query = $state("");
    let openId = $state<string>();
    let adding = $state(false);
    /** Set while asking whether to restore the archived record behind the email being added. */
    let returning = $state<{ archived: TRAPI.User, details: NewUser }>();

    const visible = $derived(
        users
            .filter(match)
            .filter(u => !system || (u.system ?? UNASSIGNED) === system)
            .filter(u => [u.name, u.email, u.subsystem ?? ""].some(field => field.toLowerCase().includes(query.trim().toLowerCase())))
            .sort((a, b) => a.name.localeCompare(b.name))
    );

    let ticked = $state<string[]>([]);
    // Only people on screen count, so a search can't hide someone who is about to be archived.
    const chosen = $derived(reviewing ? visible.filter(u => ticked.includes(u.id)) : []);
    const people = $derived(chosen.length === 1 ? chosen[0]!.name : `${chosen.length} members`);
    let confirmArchive = $state(false);
    let working = $state(false);
    const tick = (id: string, on: boolean): void => {
        ticked = on ? [...ticked, id] : ticked.filter(other => other !== id);
    };

    const openUser = $derived(users.find(u => u.id === openId));

    const change = (...args: SaveArgs): Promise<boolean> => saveChange(data.sample, ...args);

    const update = (user: TRAPI.User, patch: Partial<TRAPI.User>, done: string): Promise<boolean> =>
        change(() => api.updateUser(user.id, patch), () => Object.assign(user, patch), done);

    async function remove(user: TRAPI.User): Promise<void> {
        if (await change(() => api.deleteUser(user.id), () => (users = users.filter(u => u.id !== user.id)), `Removed ${user.name}`)) openId = undefined;
    }

    async function decide(keep: boolean): Promise<void> {
        const ids = chosen.map(u => u.id);
        working = true;
        const saved = await change(
            async () => {
                await (keep ? api.keepUsers(ids) : api.archiveInactive(ids));
                // The API works out who is active, so ask it again.
                await invalidateAll();
            },
            () => {
                if (!data.sample) return;
                if (keep) for (const user of users) user.activity = ids.includes(user.id) ? "Active" : user.activity;
                else users = users.filter(u => !ids.includes(u.id));
            },
            keep ? `Kept ${people}` : `Archived ${people}`
        );
        working = false;
        if (saved) ticked = [];
    }

    async function add(user: NewUser): Promise<void> {
        // If this lookup fails, carry on: the API refuses to add an archived email, so nobody is restored unasked.
        const archived = data.sample ? "" : await api.fetchArchivedUser(user.email).then(res => res.data, () => "" as const);
        if (archived) {
            returning = { archived, details: user };
            return;
        }
        const now = new Date().toISOString();
        const saved = await change(
            async () => {
                await api.createUser(user);
                // The server assigns the ID, so reload the list rather than guess it.
                await invalidateAll();
            },
            () => {
                if (data.sample) users.push({ ...user, id: crypto.randomUUID(), avatar: "", lastSeenAt: null, lastContributedAt: null, activity: "Active", createdAt: now, updatedAt: now });
            },
            `Added ${user.name}`
        );
        if (saved) adding = false;
    }

    async function restore(): Promise<void> {
        if (!returning) return;
        const { details } = returning;
        returning = undefined;
        const saved = await change(
            async () => {
                await api.restoreUser(details);
                await invalidateAll();
            },
            () => {},
            `Restored ${details.name}`
        );
        if (saved) adding = false;
    }
</script>

<PageHeader
    title="Members"
    description={isAdmin(data.me) ? "Find members, check dues and paperwork, and manage roles." : "Check dues and paperwork for the members you lead, and add newcomers to your area."}
    sample={data.sample}
>
    {#snippet actions()}
        {#if isAdmin(data.me)}
            <div class="flex flex-wrap gap-2">
                <Button href="/members/import" variant="outline">Import from CSV</Button>
                <Button onclick={() => (adding = true)}>Add member</Button>
            </div>
        {/if}
    {/snippet}
</PageHeader>

{#snippet viewItem(label: string, count: number)}
    <DropdownMenuRadioItem value={label} closeOnSelect class="gap-6 py-1.5">
        <span class="grow">{label}</span>
        <span class="tabular-nums text-muted-foreground">{count}</span>
    </DropdownMenuRadioItem>
{/snippet}

<div class="flex flex-col gap-3 @3xl:flex-row @3xl:items-center @3xl:justify-between mb-4">
    <DropdownMenu>
        <DropdownMenuTrigger>
            {#snippet child({ props })}
                <Button {...props} variant="outline" class="justify-start bg-card">
                    <ListFilter aria-hidden="true" />
                    <span class="sr-only">Filter:</span>
                    {view}
                    <span class="tabular-nums text-muted-foreground">{users.filter(match).length}</span>
                    <ChevronDown class="ms-auto text-muted-foreground" aria-hidden="true" />
                </Button>
            {/snippet}
        </DropdownMenuTrigger>
        <DropdownMenuContent class="w-64">
            <DropdownMenuRadioGroup bind:value={view} onValueChange={() => (ticked = [])}>
                {@render viewItem(ALL, users.length)}
                {#each viewGroups as group (group.title)}
                    <DropdownMenuSeparator />
                    <DropdownMenuGroup>
                        <DropdownMenuGroupHeading>{group.title}</DropdownMenuGroupHeading>
                        {#each group.views as option (option.label)}
                            {@render viewItem(option.label, users.filter(option.match).length)}
                        {/each}
                    </DropdownMenuGroup>
                {/each}
            </DropdownMenuRadioGroup>
        </DropdownMenuContent>
    </DropdownMenu>
    <div class="flex flex-col @lg:flex-row gap-2">
        <div class="shrink-0 @lg:w-40">
            <NativeSelect aria-label="System" bind:value={system} class="bg-card">
                <NativeSelectOption value="">All systems</NativeSelectOption>
                {#each Object.values(System) as s (s)}
                    <NativeSelectOption value={s}>{s}</NativeSelectOption>
                {/each}
                <NativeSelectOption value={UNASSIGNED}>No subsystem</NativeSelectOption>
            </NativeSelect>
        </div>
        <label class="relative @lg:w-64">
            <span class="sr-only">Search members</span>
            <Search class="absolute left-3 top-1/2 -translate-y-1/2 size-4 text-muted-foreground" aria-hidden="true" />
            <Input class="ps-9 bg-card" type="search" placeholder="Search members" bind:value={query} autocomplete="off" />
        </label>
    </div>
</div>

{#if reviewing}
    <p class="mb-4 text-sm text-muted-foreground">
        {view === INACTIVE
            ? "They haven't opened the portal in 60 days."
            : "They visit, but haven't changed a project, task, order or the roadmap in 60 days. They may still be working in the shop, so ask before archiving."}
        Leads, admins and anyone who has paid dues are never listed.
    </p>
{/if}

{#if visible.length}
    <div class="rounded-lg border bg-card overflow-x-auto">
        <table class="w-full text-sm">
            <thead class="text-left text-muted-foreground">
                <tr class="border-b">
                    {#if reviewing}
                        <th scope="col" class="w-10 ps-4 py-2.5">
                            <Checkbox
                                class="bg-card"
                                aria-label="Tick everyone listed"
                                checked={chosen.length === visible.length}
                                indeterminate={chosen.length > 0 && chosen.length < visible.length}
                                onCheckedChange={on => (ticked = on ? visible.map(u => u.id) : [])}
                            />
                        </th>
                    {/if}
                    <th scope="col" class="font-medium px-4 py-2.5">Name</th>
                    <th scope="col" class="font-medium px-4 py-2.5 hidden @2xl:table-cell">Subsystem</th>
                    <th scope="col" class="font-medium px-4 py-2.5 hidden @3xl:table-cell">Role</th>
                    <th scope="col" class="font-medium px-4 py-2.5 hidden @lg:table-cell">Class of</th>
                    <th scope="col" class="font-medium px-4 py-2.5">{reviewing ? "Visited" : "Dues"}</th>
                    <th scope="col" class="font-medium px-4 py-2.5">{reviewing ? "Contributed" : "Certificate"}</th>
                </tr>
            </thead>
            <tbody class="divide-y">
                {#each visible as user (user.id)}
                    <tr class="hover:bg-accent/40 cursor-pointer" onclick={() => (openId = user.id)}>
                        {#if reviewing}
                            <td class="w-10 ps-4 py-2.5">
                                <Checkbox class="bg-card" aria-label="Tick {user.name}" checked={ticked.includes(user.id)} onclick={event => event.stopPropagation()} onCheckedChange={on => tick(user.id, on)} />
                            </td>
                        {/if}
                        <td class="px-4 py-2.5">
                            <span class="flex items-center gap-3">
                                <Avatar class="size-8">
                                    <AvatarImage src={user.avatar} alt="" />
                                    <AvatarFallback class="text-xs font-semibold bg-accent text-accent-foreground">{initials(user.name)}</AvatarFallback>
                                </Avatar>
                                <span class="min-w-0">
                                    <button type="button" class="block font-semibold hover:underline underline-offset-4 text-start rounded-sm" onclick={event => { event.stopPropagation(); openId = user.id; }}>{user.name}</button>
                                    <span class="block text-xs text-muted-foreground truncate">{user.email}</span>
                                </span>
                            </span>
                        </td>
                        <td class="px-4 py-2.5 hidden @2xl:table-cell">{user.subsystem ?? "None yet"}<span class="block text-xs text-muted-foreground">{user.system}</span></td>
                        <td class="px-4 py-2.5 hidden @3xl:table-cell">{user.role}</td>
                        <td class="px-4 py-2.5 hidden @lg:table-cell tabular-nums">{user.gradYear}</td>
                        {#if reviewing}
                            <td class="px-4 py-2.5 tabular-nums">{lastDate(user.lastSeenAt)}</td>
                            <td class="px-4 py-2.5 tabular-nums">{lastDate(user.lastContributedAt)}</td>
                        {:else}
                            <td class="px-4 py-2.5">
                                <span class="text-xs font-semibold" class:text-go={user.feeStatus} class:text-caution={!user.feeStatus}>{user.feeStatus ? "Paid" : "Unpaid"}</span>
                            </td>
                            <td class="px-4 py-2.5">
                                <span class="text-xs font-semibold" class:text-go={user.hazingStatus} class:text-caution={!user.hazingStatus}>{user.hazingStatus ? "On file" : "Missing"}</span>
                            </td>
                        {/if}
                    </tr>
                {/each}
            </tbody>
        </table>
    </div>
    {#if chosen.length}
        <div class="sticky bottom-4 z-10 mt-6 flex flex-wrap items-center justify-end gap-2 rounded-lg border bg-card p-3 shadow-lg">
            <p class="grow text-sm font-medium" role="status">{chosen.length} ticked</p>
            <Button variant="outline" disabled={working} onclick={() => decide(true)}>Keep for 60 days</Button>
            <Button variant="outline" class="text-destructive hover:text-destructive" disabled={working} onclick={() => (confirmArchive = true)}>Archive</Button>
        </div>
    {/if}
{:else}
    <div class="rounded-lg border border-dashed p-10 text-center">
        <p class="font-semibold">{reviewing && !users.some(match) ? "Nobody to review" : users.length ? "No members match" : "No members yet"}</p>
        <p class="text-muted-foreground">{reviewing && !users.some(match) ? "Everyone has been active, or was kept recently." : users.length ? "Try another filter or clear the search." : isAdmin(data.me) ? "Add the first member to get started." : "Nobody in your area has a member record yet."}</p>
    </div>
{/if}

<MemberDetails user={openUser} onClose={() => (openId = undefined)} onUpdate={update} onRemove={remove} />
<MemberDialog open={adding} onClose={() => (adding = false)} onSubmit={add} />
<RestoreDialog archived={returning?.archived} onCancel={() => (returning = undefined)} onRestore={restore} />

<AlertDialog bind:open={confirmArchive}>
    <AlertDialogContent class="max-h-[90dvh] overflow-y-auto">
        <AlertDialogHeader>
            <AlertDialogTitle>Archive {people}?</AlertDialogTitle>
            <AlertDialogDescription>They lose access to the portal and every team app, and come off the roster and their projects. Their records are kept, so you can restore someone later by adding their email again.</AlertDialogDescription>
        </AlertDialogHeader>
        <p class="text-sm">{chosen.map(u => u.name).join(", ")}</p>
        <AlertDialogFooter>
            <AlertDialogCancel>Cancel</AlertDialogCancel>
            <AlertDialogAction class="bg-destructive text-white hover:bg-destructive/90" onclick={() => { confirmArchive = false; void decide(false); }}>Archive</AlertDialogAction>
        </AlertDialogFooter>
    </AlertDialogContent>
</AlertDialog>
