<script lang="ts">
    import { Toaster } from "$lib/components/ui/sonner";
    import TooltipProvider from "$lib/components/ui/tooltip/tooltip-provider.svelte";

    import "../lib/css/index.css";

    const { children } = $props();
</script>

<TooltipProvider>
    {@render children()}
</TooltipProvider>
<!-- Toasts confirm actions (saved, approved, ...) from any page. -->
<!-- Bottom-left keeps toasts clear of the action buttons at the foot of side sheets. -->
<Toaster position="bottom-left" />
