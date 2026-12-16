<script lang="ts">
    import { dev } from "$app/environment";

    import { Button } from "$lib/components/ui/button";

    import Logo from "$lib/img/logos/logo_white.webp";
    import LoginBg from "$lib/img/backgrounds/login.webp";
    import Google from "$lib/img/logos/google.svg";
</script>

<svelte:head>
    <title>Sign in | TigerRacing</title>
</svelte:head>

<div class="min-h-dvh grid lg:grid-cols-[minmax(24rem,32rem)_1fr]">
    <main class="flex flex-col bg-board text-board-foreground px-8 py-10 sm:px-12">
        <a href="/" class="w-fit rounded-md">
            <img src={Logo} alt="TigerRacing home" class="h-10" />
        </a>

        <div class="my-auto py-16 max-w-sm">
            <h1 class="text-3xl font-semibold">Sign in to the team portal</h1>
            <p class="mt-2 text-board-muted">Use your LSU Google account. Members only.</p>

            <!-- The auth endpoint is served by the API, so skip the SvelteKit router with a full page load. -->
            <Button href="/api/auth/google" data-sveltekit-reload size="lg" class="mt-8 w-full h-12 bg-card text-foreground hover:bg-card/90 text-base font-semibold">
                <img src={Google} alt="" class="size-5" />
                Continue with Google
            </Button>

            {#if dev}
                <!-- `dev` is a build-time constant, so production builds drop this button entirely. -->
                <Button href="/dashboard" variant="outline" size="lg" class="mt-3 w-full h-12 bg-transparent text-board-foreground border-dashed border-board-muted hover:bg-white/10 hover:text-board-foreground">
                    Skip sign-in (dev only)
                </Button>
            {/if}

            <p class="mt-6 text-sm text-board-muted">
                Not on the team yet?
                <a class="font-semibold text-secondary hover:underline underline-offset-4" href="https://formulalsu.org/join">Apply to join</a>
            </p>
        </div>

        <p class="text-xs text-board-muted">LSU Tiger Racing, Formula SAE Electric</p>
    </main>
    <div class="hidden lg:block bg-cover bg-center" style="background-image: url({LoginBg});" role="img" aria-label="The TigerRacing car on track"></div>
</div>
