<script lang="ts">
    import { Button } from "$lib/components/ui/button";

    import Hero from "$lib/img/backgrounds/hero.webp";
    import Logo from "$lib/img/logos/logo_white.webp";
</script>

<svelte:head>
    <title>TigerRacing team portal</title>
</svelte:head>

<main class="relative min-h-dvh grid place-items-center bg-board bg-cover bg-center px-6" style="background-image: url({Hero});">
    <div class="absolute inset-0 bg-board/75" aria-hidden="true"></div>
    <div class="relative flex flex-col items-center text-center text-board-foreground">
        <img src={Logo} alt="TigerRacing" class="w-full max-w-md" />
        <h1 class="mt-6 text-xl font-medium text-board-muted">The team portal for LSU Tiger Racing</h1>
        <div class="mt-8 flex flex-col sm:flex-row gap-3">
            <Button href="/login" size="lg" class="bg-secondary text-secondary-foreground hover:bg-secondary/90 font-semibold">Sign in</Button>
            <Button href="https://formulalsu.org/join" size="lg" variant="outline" class="bg-transparent text-board-foreground border-board-muted hover:bg-white/10 hover:text-board-foreground">Apply to join</Button>
        </div>
        <a href="/privacy" class="mt-8 text-sm text-board-muted hover:underline underline-offset-4">Privacy</a>
    </div>
</main>
