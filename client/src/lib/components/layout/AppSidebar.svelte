<script lang="ts">
    import { dev } from "$app/environment";
    import { page } from "$app/state";

    import ExternalLink from "@lucide/svelte/icons/external-link";
    import FolderKanban from "@lucide/svelte/icons/folder-kanban";
    import House from "@lucide/svelte/icons/house";
    import KeyRound from "@lucide/svelte/icons/key-round";
    import LogOut from "@lucide/svelte/icons/log-out";
    // import Package from "@lucide/svelte/icons/package";
    import Route from "@lucide/svelte/icons/route";
    import Users from "@lucide/svelte/icons/users";

    import { Avatar, AvatarFallback, AvatarImage } from "$lib/components/ui/avatar";
    import {
        Sidebar,
        SidebarContent,
        SidebarFooter,
        SidebarGroup,
        SidebarGroupContent,
        SidebarGroupLabel,
        SidebarHeader,
        SidebarMenu,
        SidebarMenuButton,
        SidebarMenuItem,
        SidebarTrigger,
        useSidebar
    } from "$lib/components/ui/sidebar";

    import DevIdentity from "$lib/components/layout/DevIdentity.svelte";

    import { teamApps } from "$lib/config/apps";
    import { canSeeRoster, isSuperadmin } from "$lib/permissions";
    import { initials } from "$lib/utils";

    import Logo from "$lib/img/logos/logo.webp";

    interface NavItem {
        title: string
        href: string
        icon: typeof House
    }

    // Grouped by the job someone came to do, in the order a season runs: plan and build, look after the team.
    const groups = $derived<Array<{ label?: string, items: NavItem[] }>>([
        { items: [{ title: "Home", href: "/dashboard", icon: House }] },
        {
            label: "Plan and build",
            items: [
                { title: "Roadmap", href: "/roadmap", icon: Route },
                { title: "Projects", href: "/projects", icon: FolderKanban }
            ]
        },
        // v2 (orders), with the Package import above.
        // { label: "Parts", items: [{ title: "Orders", href: "/orders", icon: Package }] },
        // Leads and admins. In local development, "View as" in the footer switches roles.
        ...(page.data.me && canSeeRoster(page.data.me)
            ? [
                  {
                      label: "People",
                      items: [
                          { title: "Members", href: "/members", icon: Users },
                          ...(page.data.member && isSuperadmin(page.data.me) ? [{ title: "App access", href: "/access", icon: KeyRound }] : [])
                      ]
                  }
              ]
            : [])
    ]);

    // Signed-in person and their apps, from the (app) layout's server load. Sample data in local dev without Supabase.
    // The Google profile (with photo) when signed in, else the member record (the sample member in local dev).
    const me = $derived(page.data.member ?? page.data.me);
    const apps = $derived([...(page.data.apps ?? []), ...teamApps]);

    const sidebar = useSidebar();

    // Close the mobile drawer after picking a page, so the page is visible.
    const close = (): void => sidebar.setOpenMobile(false);
    const isActive = (href: string): boolean => page.url.pathname === href || page.url.pathname.startsWith(`${href}/`);
</script>

{#snippet navItem(item: NavItem)}
    <SidebarMenuItem>
        <SidebarMenuButton isActive={isActive(item.href)} class="h-10" tooltipContent={item.title}>
            {#snippet child({ props })}
                <!-- After the props, which carry the tooltip's own click handler. -->
                <a {...props} href={item.href} onclick={close} aria-current={isActive(item.href) ? "page" : undefined}>
                    <item.icon />
                    <span>{item.title}</span>
                </a>
            {/snippet}
        </SidebarMenuButton>
    </SidebarMenuItem>
{/snippet}

<!-- Collapses to a strip of icons, which gives a project board the room. Ctrl/Cmd+B works too. -->
<Sidebar collapsible="icon">
    <SidebarHeader class="flex-row items-center justify-between ps-4 pt-5 pb-3 group-data-[collapsible=icon]:px-2">
        <a href="/dashboard" onclick={close} class="block w-fit rounded-md group-data-[collapsible=icon]:hidden">
            <img src={Logo} alt="TigerRacing home" class="h-7" />
        </a>
        <SidebarTrigger class="size-8" title={sidebar.open ? "Collapse menu" : "Expand menu"} aria-expanded={sidebar.isMobile ? sidebar.openMobile : sidebar.open} />
    </SidebarHeader>

    <SidebarContent>
        {#each groups as { label, items } (items[0]!.href)}
            <SidebarGroup class="py-1.5">
                {#if label}<SidebarGroupLabel>{label}</SidebarGroupLabel>{/if}
                <SidebarGroupContent>
                    <SidebarMenu>
                        {#each items as item (item.href)}
                            {@render navItem(item)}
                        {/each}
                    </SidebarMenu>
                </SidebarGroupContent>
            </SidebarGroup>
        {/each}

        <!-- These have no icons of their own to shrink to. -->
        <SidebarGroup class="group-data-[collapsible=icon]:hidden">
            <SidebarGroupLabel>Team apps</SidebarGroupLabel>
            <SidebarGroupContent>
                <SidebarMenu>
                    {#each apps as app (app.url)}
                        <SidebarMenuItem>
                            <SidebarMenuButton>
                                {#snippet child({ props })}
                                    <a href={app.url} target="_blank" rel="noopener noreferrer" {...props}>
                                        <span>{app.name}</span>
                                        <ExternalLink class="ms-auto text-muted-foreground" aria-label="opens in a new tab" />
                                    </a>
                                {/snippet}
                            </SidebarMenuButton>
                        </SidebarMenuItem>
                    {/each}
                </SidebarMenu>
            </SidebarGroupContent>
        </SidebarGroup>
    </SidebarContent>

    <SidebarFooter class="border-t">
        {#if dev && !page.data.member}<DevIdentity />{/if}
        <SidebarMenu>
            <SidebarMenuItem>
                <SidebarMenuButton isActive={isActive("/profile")} size="lg" tooltipContent="My profile">
                    {#snippet child({ props })}
                        <a {...props} href="/profile" onclick={close}>
                            <Avatar class="size-8">
                                <AvatarImage src={me.avatar} alt="" />
                                <AvatarFallback class="bg-secondary text-secondary-foreground text-xs font-semibold">{initials(me.name)}</AvatarFallback>
                            </Avatar>
                            <span class="flex flex-col leading-tight">
                                <span class="font-semibold text-foreground">{me.name}</span>
                                <span class="text-xs text-muted-foreground">My profile</span>
                            </span>
                        </a>
                    {/snippet}
                </SidebarMenuButton>
            </SidebarMenuItem>
            {#if page.data.member}
                <SidebarMenuItem>
                    <form method="POST" action="/logout">
                        <SidebarMenuButton tooltipContent="Sign out">
                            {#snippet child({ props })}
                                <button {...props} type="submit">
                                    <LogOut />
                                    <span>Sign out</span>
                                </button>
                            {/snippet}
                        </SidebarMenuButton>
                    </form>
                </SidebarMenuItem>
            {/if}
        </SidebarMenu>
    </SidebarFooter>
</Sidebar>
