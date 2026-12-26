<script lang="ts">
    import { invalidateAll } from "$app/navigation";
    import Search from "@lucide/svelte/icons/search";

    import { Avatar, AvatarFallback, AvatarImage } from "$lib/components/ui/avatar";
    import { Button } from "$lib/components/ui/button";
    import { Input } from "$lib/components/ui/input";
    import { NativeSelect, NativeSelectOption } from "$lib/components/ui/native-select";

    import PageHeader from "$lib/components/layout/PageHeader.svelte";
    import MemberDialog from "$lib/components/pages/members/MemberDialog.svelte";
    import MemberSheet from "$lib/components/pages/members/MemberSheet.svelte";
    import RestoreDialog from "$lib/components/pages/members/RestoreDialog.svelte";

    import { api } from "$lib/modules/API";
    import { isAdmin } from "$lib/permissions";
    import { saveChange, type SaveArgs } from "$lib/save.ts";
    import { initials } from "$lib/utils";

    import { System } from "@/common/config/enums.ts";

    import type { TRAPI } from "@/common/typings/api.ts";

    type NewUser = Omit<TRAPI.User, "id" | "avatar" | "createdAt" | "updatedAt">;

    const { data } = $props();

    let users = $state<TRAPI.User[]>([]);
    $effect.pre(() => {
        users = structuredClone(data.users);
    });

    // The questions admins ask most, as one-tap filters.
    const views = [
        { label: "All members", match: () => true },
        { label: "Dues unpaid", match: (u: TRAPI.User) => !u.feeStatus },
        { label: "Certificate missing", match: (u: TRAPI.User) => !u.hazingStatus }
    ];
    let view = $state(0);
    let system = $state<System | "">("");
    let query = $state("");
    let openId = $state<string>();
    let adding = $state(false);
    /** Set while asking whether to restore the archived record behind the email being added. */
    let returning = $state<{ archived: TRAPI.User, details: NewUser }>();

    const visible = $derived(
        users
            .filter(views[view]!.match)
            .filter(u => !system || u.system === system)
            .filter(u => [u.name, u.email, u.subsystem].some(field => field.toLowerCase().includes(query.trim().toLowerCase())))
            .sort((a, b) => a.name.localeCompare(b.name))
    );
    const openUser = $derived(users.find(u => u.id === openId));

    const change = (...args: SaveArgs): Promise<boolean> => saveChange(data.sample, ...args);

    const update = (user: TRAPI.User, patch: Partial<TRAPI.User>, done: string): Promise<boolean> =>
        change(() => api.updateUser(user.id, patch), () => Object.assign(user, patch), done);

    async function remove(user: TRAPI.User): Promise<void> {
        if (await change(() => api.deleteUser(user.id), () => (users = users.filter(u => u.id !== user.id)), `Removed ${user.name}`)) openId = undefined;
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
                if (data.sample) users.push({ ...user, id: crypto.randomUUID(), avatar: "", createdAt: now, updatedAt: now });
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
    description={isAdmin(data.me) ? "Find members, check dues and paperwork, and manage roles." : "Check dues and paperwork for the members you lead."}
    sample={data.sample}
>
    {#snippet actions()}
        {#if isAdmin(data.me)}<Button onclick={() => (adding = true)}>Add member</Button>{/if}
    {/snippet}
</PageHeader>

<div class="flex flex-col gap-3 @3xl:flex-row @3xl:items-center @3xl:justify-between mb-4">
    <div role="group" aria-label="Filter members" class="flex flex-wrap gap-1">
        {#each views as v, i (v.label)}
            <button
                type="button"
                class="rounded-full px-3 py-1.5 text-sm font-medium border transition-colors"
                class:bg-primary={view === i}
                class:text-primary-foreground={view === i}
                class:border-primary={view === i}
                class:bg-card={view !== i}
                class:hover:bg-accent={view !== i}
                aria-pressed={view === i}
                onclick={() => (view = i)}
            >
                {v.label} <span class="tabular-nums opacity-70">{users.filter(v.match).length}</span>
            </button>
        {/each}
    </div>
    <div class="flex flex-col @lg:flex-row gap-2">
        <div class="shrink-0 @lg:w-40">
            <NativeSelect aria-label="System" bind:value={system} class="bg-card">
                <NativeSelectOption value="">All systems</NativeSelectOption>
                {#each Object.values(System) as s (s)}
                    <NativeSelectOption value={s}>{s}</NativeSelectOption>
                {/each}
            </NativeSelect>
        </div>
        <label class="relative @lg:w-64">
            <span class="sr-only">Search members</span>
            <Search class="absolute left-3 top-1/2 -translate-y-1/2 size-4 text-muted-foreground" aria-hidden="true" />
            <Input class="ps-9 bg-card" type="search" placeholder="Search members" bind:value={query} autocomplete="off" />
        </label>
    </div>
</div>

{#if visible.length}
    <div class="rounded-lg border bg-card overflow-x-auto">
        <table class="w-full text-sm">
            <thead class="text-left text-muted-foreground">
                <tr class="border-b">
                    <th scope="col" class="font-medium px-4 py-2.5">Name</th>
                    <th scope="col" class="font-medium px-4 py-2.5 hidden @2xl:table-cell">Subsystem</th>
                    <th scope="col" class="font-medium px-4 py-2.5 hidden @3xl:table-cell">Role</th>
                    <th scope="col" class="font-medium px-4 py-2.5 hidden @lg:table-cell">Class of</th>
                    <th scope="col" class="font-medium px-4 py-2.5">Dues</th>
                    <th scope="col" class="font-medium px-4 py-2.5">Certificate</th>
                </tr>
            </thead>
            <tbody class="divide-y">
                {#each visible as user (user.id)}
                    <tr class="hover:bg-accent/40 cursor-pointer" onclick={() => (openId = user.id)}>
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
                        <td class="px-4 py-2.5 hidden @2xl:table-cell">{user.subsystem}<span class="block text-xs text-muted-foreground">{user.system}</span></td>
                        <td class="px-4 py-2.5 hidden @3xl:table-cell">{user.role}</td>
                        <td class="px-4 py-2.5 hidden @lg:table-cell tabular-nums">{user.gradYear}</td>
                        <td class="px-4 py-2.5">
                            <span class="text-xs font-semibold" class:text-go={user.feeStatus} class:text-caution={!user.feeStatus}>{user.feeStatus ? "Paid" : "Unpaid"}</span>
                        </td>
                        <td class="px-4 py-2.5">
                            <span class="text-xs font-semibold" class:text-go={user.hazingStatus} class:text-caution={!user.hazingStatus}>{user.hazingStatus ? "On file" : "Missing"}</span>
                        </td>
                    </tr>
                {/each}
            </tbody>
        </table>
    </div>
{:else}
    <div class="rounded-lg border border-dashed p-10 text-center">
        <p class="font-semibold">{users.length ? "No members match" : "No members yet"}</p>
        <p class="text-muted-foreground">{users.length ? "Try another filter or clear the search." : isAdmin(data.me) ? "Add the first member to get started." : "Nobody in your area has a member record yet."}</p>
    </div>
{/if}

<MemberSheet user={openUser} onClose={() => (openId = undefined)} onUpdate={update} onRemove={remove} />
<MemberDialog open={adding} onClose={() => (adding = false)} onSubmit={add} />
<RestoreDialog archived={returning?.archived} onCancel={() => (returning = undefined)} onRestore={restore} />
