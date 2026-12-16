<script lang="ts">
    import Menu from "@lucide/svelte/icons/menu";

    import { Button } from "$lib/components/ui/button";
    import { useSidebar } from "$lib/components/ui/sidebar";

    import Logo from "$lib/img/logos/logo.webp";

    const sidebar = useSidebar();
</script>

<!-- Phones only: the sidebar becomes a drawer, opened from a labelled Menu button. -->
<header class="md:hidden flex items-center justify-between h-14 px-3 border-b bg-card sticky top-0 z-10">
    <a href="/dashboard" class="rounded-md"><img src={Logo} alt="TigerRacing home" class="h-6" /></a>
    <Button variant="ghost" onclick={() => sidebar.setOpenMobile(true)} aria-expanded={sidebar.openMobile}>
        <Menu aria-hidden="true" /> Menu
    </Button>
</header>
