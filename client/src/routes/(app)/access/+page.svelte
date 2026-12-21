<script lang="ts">
    import { toast } from "svelte-sonner";

    import { enhance } from "$app/forms";
    import type { SubmitFunction } from "@sveltejs/kit";

    import { Button } from "$lib/components/ui/button";
    import { Input } from "$lib/components/ui/input";
    import { Label } from "$lib/components/ui/label";
    import { NativeSelect, NativeSelectOption } from "$lib/components/ui/native-select";

    import PageHeader from "$lib/components/layout/PageHeader.svelte";

    const { data } = $props();

    // Bumped after a refused change, to redraw the table so each dropdown shows what's actually saved.
    let version = $state(0);

    const notify: SubmitFunction = () => async ({ result, update }) => {
        if (result.type === "success") toast.success(String(result.data?.message));
        if (result.type === "failure") {
            toast.error(String(result.data?.message));
            version++;
        }
        await update();
    };
</script>

<PageHeader title="App access" description="Choose who can use each team app. People see a change the next time they sign in, or within an hour." />

<form method="POST" action="?/add" use:enhance={notify} class="mb-8 flex flex-col gap-2 sm:flex-row sm:items-end">
    <div class="grid gap-2 grow max-w-md">
        <Label for="add-email">Add a person</Label>
        <Input id="add-email" name="email" type="email" required placeholder="their.name@gmail.com" autocomplete="off" />
    </div>
    <Button type="submit">Add to the portal</Button>
</form>

{#key version}
    <div class="overflow-x-auto rounded-lg border bg-card">
        <table class="w-full text-sm">
            <thead>
                <tr class="border-b text-left">
                    <th scope="col" class="px-4 py-3 font-semibold">Person</th>
                    {#each data.apps as app (app.key)}
                        <th scope="col" class="px-4 py-3 font-semibold">{app.name}</th>
                    {/each}
                </tr>
            </thead>
            <tbody class="divide-y">
                {#each data.people as person (person.email)}
                    <tr>
                        <th scope="row" class="px-4 py-2 text-left font-medium break-all">{person.email}</th>
                        {#each data.apps as app (app.key)}
                            <td class="px-4 py-2">
                                <form method="POST" action="?/set" use:enhance={notify}>
                                    <input type="hidden" name="email" value={person.email} />
                                    <input type="hidden" name="app" value={app.key} />
                                    <NativeSelect name="level" value={person.access[app.key] ?? ""} aria-label="{app.name} access for {person.email}" onchange={event => event.currentTarget.form?.requestSubmit()}>
                                        <NativeSelectOption value="">No access</NativeSelectOption>
                                        <NativeSelectOption value="member">Member</NativeSelectOption>
                                        <NativeSelectOption value="admin">Admin</NativeSelectOption>
                                    </NativeSelect>
                                </form>
                            </td>
                        {/each}
                    </tr>
                {:else}
                    <tr><td colspan={data.apps.length + 1} class="px-4 py-6 text-muted-foreground">Nobody has access yet. Add someone above.</td></tr>
                {/each}
            </tbody>
        </table>
    </div>
{/key}

<p class="mt-4 text-sm text-muted-foreground">
    Apps check only that a person has access. Portal admin rights come from the member's role on the Members page, not from this table.
</p>
