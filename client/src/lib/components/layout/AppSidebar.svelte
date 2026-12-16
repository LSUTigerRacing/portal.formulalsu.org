<script lang="ts">
    import { page } from "$app/state";

    import ExternalLink from "@lucide/svelte/icons/external-link";
    import FolderKanban from "@lucide/svelte/icons/folder-kanban";
    import House from "@lucide/svelte/icons/house";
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

    import { teamApps } from "$lib/config/apps";
    import { sampleMe } from "$lib/sample";
    import { initials } from "$lib/utils";

    import Logo from "$lib/img/logos/logo.webp";

    const workspace = [
        { title: "Home", href: "/dashboard", icon: House },
        { title: "Roadmap", href: "/roadmap", icon: Route },
        { title: "Projects", href: "/projects", icon: FolderKanban },
        { title: "Orders", href: "/orders", icon: Package }
    ];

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

        <SidebarGroup>
            <SidebarGroupLabel>Admin</SidebarGroupLabel>
            <SidebarGroupContent>
                <SidebarMenu>
                    {@render navItem({ title: "Members", href: "/members", icon: Users })}
                </SidebarMenu>
            </SidebarGroupContent>
        </SidebarGroup>

        <SidebarGroup>
            <SidebarGroupLabel>Team apps</SidebarGroupLabel>
            <SidebarGroupContent>
                <SidebarMenu>
                    {#each teamApps as app (app.url)}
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
        <SidebarMenu>
            <SidebarMenuItem>
                <SidebarMenuButton isActive={isActive("/profile")} size="lg">
                    {#snippet child({ props })}
                        <a href="/profile" onclick={close} {...props}>
                            <Avatar class="size-8">
                                <AvatarImage src={sampleMe.avatar} alt="" />
                                <AvatarFallback class="bg-secondary text-secondary-foreground text-xs font-semibold">{initials(sampleMe.name)}</AvatarFallback>
                            </Avatar>
                            <span class="flex flex-col leading-tight">
                                <span class="font-semibold text-foreground">{sampleMe.name}</span>
                                <span class="text-xs text-muted-foreground">My profile</span>
                            </span>
                        </a>
                    {/snippet}
                </SidebarMenuButton>
            </SidebarMenuItem>
        </SidebarMenu>
    </SidebarFooter>
</Sidebar>
