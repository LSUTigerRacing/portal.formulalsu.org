<script lang="ts">
    import { Label } from "$lib/components/ui/label";
    import { NativeSelect, NativeSelectOptGroup, NativeSelectOption } from "$lib/components/ui/native-select";

    import { IDENTITY_KEY, sampleMe, sampleUsers } from "$lib/sample";

    import { Role } from "@/common/config/enums.ts";

    import type { TRAPI } from "@/common/typings/api.ts";

    /**
     * Local development without sign-in only: become another sample member, to see what each role sees.
     * With sample data it changes what pages show. With `bun dev:local` you're really that member to the local API, so its
     * rules apply too. A real API ignores it.
     */
    const byRole = Object.values(Role)
        .map(role => ({ role, users: sampleUsers.filter(u => u.role === role) }))
        .filter(group => group.users.length);

    const describe = (u: TRAPI.User): string =>
        `${u.name} (${u.subsystem ?? "no subsystem"}${u.canCreateProjects ? ", can create projects" : ""})`;

    function become(id: string): void {
        localStorage.setItem(IDENTITY_KEY, id);
        location.reload();
    }
</script>

<div class="grid gap-1.5 rounded-lg border border-dashed p-2 group-data-[collapsible=icon]:hidden">
    <Label for="dev-identity" class="text-xs text-muted-foreground">View as (dev only): {sampleMe.role}</Label>
    <NativeSelect id="dev-identity" class="w-full bg-card" value={sampleMe.id} onchange={event => become(event.currentTarget.value)}>
        {#each byRole as { role, users } (role)}
            <NativeSelectOptGroup label={role}>
                {#each users as user (user.id)}
                    <NativeSelectOption value={user.id}>{describe(user)}</NativeSelectOption>
                {/each}
            </NativeSelectOptGroup>
        {/each}
    </NativeSelect>
</div>
