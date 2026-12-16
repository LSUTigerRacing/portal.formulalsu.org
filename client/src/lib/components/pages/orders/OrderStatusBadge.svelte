<script lang="ts">
    import type { OrderStatus } from "@/common/config/enums.ts";

    import { orderStatus } from "./status.ts";

    const { status }: { status: OrderStatus } = $props();
</script>

<span class="inline-flex items-center gap-1.5 rounded-full px-2.5 py-0.5 text-xs font-semibold whitespace-nowrap {orderStatus[status].tone}">
    <span class="size-1.5 rounded-full bg-current" aria-hidden="true"></span>
    {orderStatus[status].label}
</span>
