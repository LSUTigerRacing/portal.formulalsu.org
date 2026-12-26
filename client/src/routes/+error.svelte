<script lang="ts">
    import { page } from "$app/state";

    import { Button } from "$lib/components/ui/button";

    // SvelteKit's own wording for these says nothing useful. Everything else was written by a page's load.
    const generic: Record<string, string> = {
        "Not Found": "There's nothing at this address. The link may be old or mistyped.",
        "Internal Error": "Something went wrong on our side. Try again in a moment."
    };
    const message = $derived(page.error?.message ?? "Internal Error");
    const title = $derived(page.status === 404 ? "Not found" : page.status === 403 ? "No access" : "Something went wrong");
</script>

<svelte:head>
    <title>{title} | TigerRacing</title>
</svelte:head>

<main class="grid min-h-[70dvh] place-items-center px-6 text-center">
    <div class="max-w-md">
        <p class="text-sm font-semibold text-muted-foreground tabular-nums">{page.status}</p>
        <h1 class="mt-1 text-3xl font-semibold">{title}</h1>
        <p class="mt-2 text-muted-foreground">{generic[message] ?? message}</p>
        <div class="mt-6 flex justify-center gap-2">
            <Button href="/dashboard">Go to Home</Button>
            <!-- The way out for someone signed in with an account that has no member record. -->
            <form method="POST" action="/logout"><Button type="submit" variant="outline">Sign out</Button></form>
        </div>
    </div>
</main>
