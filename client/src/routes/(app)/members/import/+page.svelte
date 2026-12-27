<script lang="ts">
    import ArrowLeft from "@lucide/svelte/icons/arrow-left";

    import { Button } from "$lib/components/ui/button";
    import { Input } from "$lib/components/ui/input";
    import { Label } from "$lib/components/ui/label";
    import { NativeSelect, NativeSelectOption } from "$lib/components/ui/native-select";

    import PageHeader from "$lib/components/layout/PageHeader.svelte";

    import { guessColumns, parseCsv, toImportRows, type Columns } from "$lib/member-import";
    import { api, type ImportResult } from "$lib/modules/API";
    import { saveChange } from "$lib/save.ts";

    const { data } = $props();

    const fields: Array<{ key: keyof Columns, label: string, optional?: boolean }> = [
        { key: "name", label: "Name" },
        { key: "lastName", label: "Last name, if asked separately", optional: true },
        { key: "email", label: "LSU email" },
        { key: "sid", label: "89 number" },
        { key: "gradYear", label: "Graduation year" }
    ];

    let headers = $state<string[]>([]);
    let rows = $state.raw<string[][]>([]);
    let columns = $state<Columns>(guessColumns([]));
    let problem = $state("");
    let saving = $state(false);
    let result = $state<ImportResult>();

    const matched = $derived(fields.every(({ key, optional }) => optional || columns[key] >= 0));
    const members = $derived(new Set(data.users.map(user => user.email.toLowerCase())));
    const people = $derived(matched ? toImportRows(rows, columns, members) : []);
    const ready = $derived(people.filter(person => !person.skip));
    const skipped = $derived(people.filter(person => person.skip));

    async function open(event: Event & { currentTarget: HTMLInputElement }): Promise<void> {
        const file = event.currentTarget.files?.[0];
        result = undefined;
        problem = "";
        headers = [];
        rows = [];
        if (!file) return;
        const [first, ...rest] = parseCsv(await file.text());
        if (!first || first.length < 2 || !rest.length) {
            problem = "That file has no answers in it. Choose the .csv file from Google Forms or Sheets.";
            return;
        }
        headers = first;
        rows = rest;
        columns = guessColumns(first);
    }

    async function add(): Promise<void> {
        saving = true;
        const batch = ready.map(({ name, email, sid, gradYear }) => ({ name, email, sid, gradYear }));
        let outcome: ImportResult = { added: batch.length, existing: [], archived: [] };
        const saved = await saveChange(
            data.sample,
            async () => { outcome = (await api.importUsers(batch)).data; },
            () => { result = outcome; },
            "Import finished"
        );
        saving = false;
        if (saved) rows = [];
    }
</script>

<Button href="/members" variant="ghost" class="-ms-3 mb-2 text-muted-foreground"><ArrowLeft /> Back to members</Button>
<PageHeader title="Import members" description="Add everyone from your interest form at once. You check the list before anyone is added." sample={data.sample} />

<section class="grid gap-3 rounded-lg border bg-card p-5">
    <Label for="import-file" class="text-base font-semibold">Choose the form's answers</Label>
    <p class="text-sm text-muted-foreground">In Google Forms, open Responses, then the three-dot menu, and pick "Download responses (.csv)". If you get a .zip file, open it first and choose the .csv inside.</p>
    <Input id="import-file" type="file" accept=".csv,text/csv" class="max-w-md" onchange={open} />
    {#if problem}<p class="text-sm text-stop" role="alert">{problem}</p>{/if}
</section>

{#if result}
    <section class="mt-6 grid gap-3 rounded-lg border bg-card p-5" role="status">
        <h2 class="text-lg font-semibold">{result.added} {result.added === 1 ? "person" : "people"} added</h2>
        <p class="text-sm text-muted-foreground">They can sign in to the portal now. They have no subsystem yet; you can find them on Members under "No subsystem".</p>
        {#if result.existing.length}
            <p class="text-sm">Already members, left as they were: {result.existing.join(", ")}</p>
        {/if}
        {#if result.archived.length}
            <p class="text-sm">On the team before, not added: {result.archived.join(", ")}. To bring someone back, use "Add member" with their email and check their old record.</p>
        {/if}
        <Button href="/members" class="w-fit">See members</Button>
    </section>
{:else if rows.length}
    <section class="mt-6 rounded-lg border bg-card p-5">
        <h2 class="text-lg font-semibold">Match the questions</h2>
        <p class="text-sm text-muted-foreground">Check that each detail comes from the right question on your form.</p>
        <div class="mt-4 grid gap-4 @lg:grid-cols-2 @4xl:grid-cols-3">
            {#each fields as { key, label, optional } (key)}
                <div class="grid min-w-0 content-start gap-2">
                    <Label for="column-{key}">{label}</Label>
                    <NativeSelect id="column-{key}" class="w-full" bind:value={columns[key]}>
                        <NativeSelectOption value={-1}>{optional ? "Not asked" : "Choose a question"}</NativeSelectOption>
                        {#each headers as header, i (i)}
                            <NativeSelectOption value={i}>{header || `Column ${i + 1}`}</NativeSelectOption>
                        {/each}
                    </NativeSelect>
                </div>
            {/each}
        </div>
    </section>

    {#if matched}
        {#snippet list(title: string, group: typeof people)}
            <h2 class="mt-6 mb-2 text-lg font-semibold">{title} <span class="font-sans text-sm font-medium text-muted-foreground tabular-nums">{group.length}</span></h2>
            <!-- A focusable box, so the keyboard can scroll a long list. -->
            <!-- svelte-ignore a11y_no_noninteractive_tabindex -->
            <div class="max-h-96 overflow-auto rounded-lg border bg-card" role="region" aria-label={title} tabindex="0">
                <table class="w-full text-sm">
                    <thead class="sticky top-0 bg-card text-left text-muted-foreground shadow-[0_1px_0_var(--border)]">
                        <tr>
                            <th scope="col" class="px-4 py-2.5 font-medium">Name</th>
                            <th scope="col" class="px-4 py-2.5 font-medium hidden @2xl:table-cell">89 number</th>
                            <th scope="col" class="px-4 py-2.5 font-medium">{group[0]?.skip ? "Why" : "Class of"}</th>
                        </tr>
                    </thead>
                    <tbody class="divide-y">
                        {#each group as person, i (i)}
                            <tr>
                                <td class="px-4 py-2.5"><span class="block font-semibold">{person.name || "No name"}</span><span class="block text-xs text-muted-foreground break-all">{person.email || "No email"}</span></td>
                                <td class="px-4 py-2.5 tabular-nums hidden @2xl:table-cell">{person.sid || "–"}</td>
                                <td class="px-4 py-2.5 tabular-nums">{person.skip ?? person.gradYear}</td>
                            </tr>
                        {/each}
                    </tbody>
                </table>
            </div>
        {/snippet}
        {#if skipped.length}{@render list("Won't be added", skipped)}{/if}
        {#if ready.length}{@render list("Ready to add", ready)}{/if}

        <div class="sticky bottom-4 z-10 mt-6 flex flex-wrap items-center justify-end gap-3 rounded-lg border bg-card p-3 shadow-lg">
            <p class="grow text-sm text-muted-foreground">{ready.length ? "They join as Members with no subsystem and can sign in right away." : "Nobody in this file can be added."}</p>
            <Button disabled={!ready.length || saving} onclick={add}>{saving ? "Adding…" : `Add ${ready.length} ${ready.length === 1 ? "member" : "members"}`}</Button>
        </div>
    {/if}
{/if}
