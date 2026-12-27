<script lang="ts">
    import { navigating, page } from "$app/state";

    import { SidebarInset, SidebarProvider } from "$lib/components/ui/sidebar";

    import AppSidebar from "$lib/components/layout/AppSidebar.svelte";
    import MobileHeader from "$lib/components/layout/MobileHeader.svelte";

    const { children } = $props();

    // The sidebar saves whether it's collapsed in this cookie (`ui/sidebar`), but leaves reading it back to us.
    const sidebarOpen = !document.cookie.includes("sidebar:state=false");
    // A project board fills the window, with little padding; other pages are easier to read with a limit.
    const wide = $derived(page.route.id === "/(app)/projects/[id]");
</script>

<!-- Every page in the (app) group renders inside this shell: sidebar on the left, page on the right. -->
{#if navigating.to}
    <!-- Shows a page is loading after a click, so people don't click twice. -->
    <div class="fixed inset-x-0 top-0 z-50 h-0.5 overflow-hidden" role="progressbar" aria-label="Loading page">
        <div class="h-full w-1/3 bg-secondary animate-[loading_1s_ease-in-out_infinite]"></div>
    </div>
{/if}

<SidebarProvider open={sidebarOpen}>
    <AppSidebar />
    <SidebarInset class="bg-background min-w-0">
        <MobileHeader />
        <div class="w-full mx-auto px-4 {wide ? "py-4 md:px-6 md:h-svh" : "py-6 md:px-10 md:py-10 max-w-7xl"}">
            <!-- Pages size themselves with @lg:/@2xl:/@3xl:, which measure this box. sm:/md:/lg: measure the window, and the sidebar takes 16rem of it. -->
            <div class="@container" class:md:h-full={wide}>{@render children()}</div>
        </div>
    </SidebarInset>
</SidebarProvider>
