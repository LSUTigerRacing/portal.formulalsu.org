<script lang="ts">
    import { dev } from "$app/environment";
    import { page } from "$app/state";

    import ExternalLink from "@lucide/svelte/icons/external-link";
    import FolderKanban from "@lucide/svelte/icons/folder-kanban";
    import House from "@lucide/svelte/icons/house";
    import KeyRound from "@lucide/svelte/icons/key-round";
    import LogOut from "@lucide/svelte/icons/log-out";
    import Package from "@lucide/svelte/icons/package";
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
        useSidebar
    } from "$lib/components/ui/sidebar";

    import DevIdentity from "$lib/components/layout/DevIdentity.svelte";

    import { teamApps } from "$lib/config/apps";
    import { canSeeRoster, isSuperadmin } from "$lib/permissions";
    import { initials } from "$lib/utils";

    import Logo from "$lib/img/logos/logo.webp";

    const workspace = [
        { title: "Home", href: "/dashboard", icon: House },
        { title: "Roadmap", href: "/roadmap", icon: Route },
        { title: "Projects", href: "/projects", icon: FolderKanban },
        { title: "Orders", href: "/orders", icon: Package }
    ];

    // Signed-in person and their apps, from the (app) layout's server load. Sample data in local dev without Supabase.
    // The Google profile (with photo) when signed in, else the member record (the sample member in local dev).
    const me = $derived(page.data.member ?? page.data.me);
    const apps = $derived([...(page.data.apps ?? []), ...teamApps]);

    const sidebar = useSidebar();

    // Close the mobile drawer after picking a page, so the page is visible.
    const close = (): void => sidebar.setOpenMobile(false);
    const isActive = (href: string): boolean => page.url.pathname === href || page.url.pathname.startsWith(`${href}/`);
</script>

{#snippet navItem(item: (typeof workspace)[number])}
    <SidebarMenuItem>
        <SidebarMenuButton isActive={isActive(item.href)} size="lg" class="h-10">
            {#snippet child({ props })}
                <a href={item.href} onclick={close} aria-current={isActive(item.href) ? "page" : undefined} {...props}>
                    <item.icon />
                    <span>{item.title}</span>
                </a>
            {/snippet}
        </SidebarMenuButton>
    </SidebarMenuItem>
{/snippet}

<Sidebar>
    <SidebarHeader class="px-4 pt-5 pb-3">
        <a href="/dashboard" onclick={close} class="block w-fit rounded-md">
            <img src={Logo} alt="TigerRacing home" class="h-7" />
        </a>
    </SidebarHeader>

    <SidebarContent>
        <SidebarGroup>
            <SidebarGroupContent>
                <SidebarMenu>
                    {#each workspace as item (item.href)}
                        {@render navItem(item)}
                    {/each}
                </SidebarMenu>
            </SidebarGroupContent>
        </SidebarGroup>

        <!-- Leads and admins. In local development the sample member is a Superadmin, so these can be tested. -->
        {#if page.data.me && canSeeRoster(page.data.me)}
            <SidebarGroup>
                <SidebarGroupLabel>Admin</SidebarGroupLabel>
                <SidebarGroupContent>
                    <SidebarMenu>
                        {@render navItem({ title: "Members", href: "/members", icon: Users })}
                        {#if page.data.member && isSuperadmin(page.data.me)}
                            {@render navItem({ title: "App access", href: "/access", icon: KeyRound })}
                        {/if}
                    </SidebarMenu>
                </SidebarGroupContent>
            </SidebarGroup>
        {/if}

        <SidebarGroup>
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
        {#if dev && page.data.sampleMe}<DevIdentity />{/if}
        <SidebarMenu>
            <SidebarMenuItem>
                <SidebarMenuButton isActive={isActive("/profile")} size="lg">
                    {#snippet child({ props })}
                        <a href="/profile" onclick={close} {...props}>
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
                        <SidebarMenuButton>
                            {#snippet child({ props })}
                                <button type="submit" {...props}>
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
