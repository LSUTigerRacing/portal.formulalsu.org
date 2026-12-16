<script lang="ts">
    import CalendarClock from "@lucide/svelte/icons/calendar-clock";
    import CalendarDays from "@lucide/svelte/icons/calendar-days";
    import ClipboardList from "@lucide/svelte/icons/clipboard-list";
    import Clock from "@lucide/svelte/icons/clock";
    import Folder from "@lucide/svelte/icons/folder";
    import GraduationCap from "@lucide/svelte/icons/graduation-cap";
    import ListChecks from "@lucide/svelte/icons/list-checks";
    import Megaphone from "@lucide/svelte/icons/megaphone";
    import Presentation from "@lucide/svelte/icons/presentation";
    import ShoppingCart from "@lucide/svelte/icons/shopping-cart";
    import UserCog from "@lucide/svelte/icons/user-cog";

    import { Avatar, AvatarFallback, AvatarImage } from "$lib/components/ui/avatar";
    import {
        Card,
        CardContent,
        CardHeader,
        CardTitle
    } from "$lib/components/ui/card";
    import {
        Empty,
        EmptyDescription,
        EmptyHeader,
        EmptyMedia,
        EmptyTitle
    } from "$lib/components/ui/empty";
    import { Separator } from "$lib/components/ui/separator";

    import AnnouncementCard from "$lib/components/pages/dashboard/AnnouncementCard.svelte";
    import DeadlineCard from "$lib/components/pages/dashboard/DeadlineCard.svelte";
    import EventCard from "$lib/components/pages/dashboard/EventCard.svelte";
    import SidebarButton from "$lib/components/pages/dashboard/SidebarButton.svelte";
    import TaskCard from "$lib/components/pages/dashboard/TaskCard.svelte";

    const data = $state({
        name: "Car McCarface",
        avatar: "",
        tasks: [],
        announcements: [],
        deadlines: [],
        events: []
    });
</script>

<div class="flex flex-col xl:flex-row w-full xl:h-dvh">
    <!-- for accessibility scoring on dashboard -->
    <h1 class="hidden">Dashboard</h1>

    <!-- Sidebar -->
    <Card class="w-full xl:max-w-xs xl:dvh rounded-none bg-accent shadow-none gap-2">
        <CardHeader class="xl:mt-16.75">
            <CardTitle>Dashboard</CardTitle>
        </CardHeader>
        <CardContent>
            <div class="flex flex-col gap-2">
                <SidebarButton title="Projects" url="/projects" icon={Folder} />
                <SidebarButton title="Orders" url="/orders" icon={ShoppingCart} />
            </div>
        </CardContent>
        <CardHeader class="mt-4">
            <CardTitle>Quick Links</CardTitle>
        </CardHeader>
        <CardContent class="h-full">
            <div class="flex flex-col gap-2 h-full">
                <SidebarButton title="Wiki" url="https://wiki.formulalsu.org" icon={GraduationCap} />
                <div class="grow"></div>
                <SidebarButton title="Admin" url="/admin" icon={UserCog} />
            </div>
        </CardContent>
    </Card>

    <!-- Main Dashboard -->
    <div class="sm:px-4 xl:p-8 grow mt-16 overflow-auto">
        <div class="flex flex-col lg:flex-row gap-4">
            <Card class="bg-primary border-primary text-background rounded-sm lg:max-w-xs px-4 pt-8">
                <CardContent class="flex flex-col items-center">
                    <Avatar class="mb-4 max-w-xs w-64 h-64">
                        <AvatarImage src={data.avatar} alt="User profile picture" />
                        <AvatarFallback class="bg-secondary text-primary text-8xl">{data.name.split(" ").map(x => x.substring(0, 1)).join("") ?? "CM"}</AvatarFallback>
                    </Avatar>
                    <span class="mt-4 text-2xl">Hi, {data.name ?? "Car McCarface"}!</span>
                </CardContent>
            </Card>
            <Card class="bg-primary border-primary text-background rounded-sm grow">
                <CardHeader class="flex flex-col items-center">
                    <h2 class="flex items-center">
                        <ClipboardList class="me-2" />
                        My Tasks
                    </h2>
                    <Separator class="mt-1.75" />
                </CardHeader>
                <CardContent>
                    <div class="p-8 rounded-sm bg-background">
                        {#if data.tasks.length}
                            {#each data.tasks as x, i (i)}
                                <TaskCard data={x} />
                            {/each}
                        {:else}
                            <Empty>
                                <EmptyHeader>
                                    <EmptyMedia variant="icon" class="bg-accent">
                                        <ListChecks />
                                    </EmptyMedia>
                                    <EmptyTitle class="text-foreground">No Tasks</EmptyTitle>
                                    <EmptyDescription>You don't have any tasks!</EmptyDescription>
                                </EmptyHeader>
                            </Empty>
                        {/if}
                    </div>
                </CardContent>
            </Card>
        </div>
        <div class="flex flex-col lg:flex-row gap-4 my-4">
            <Card class="bg-background text-foreground rounded-sm grow">
                <CardHeader class="flex flex-col items-center">
                    <h2 class="flex items-center">
                        <CalendarClock class="me-2" />
                        Announcements
                    </h2>
                    <Separator class="mt-1.75" />
                </CardHeader>
                <CardContent>
                    <!-- TODO: Replace this with something else. -->
                    {#if data.announcements.length}
                        {#each data.announcements as x, i (i)}
                            <AnnouncementCard data={x} />
                        {/each}
                    {:else}
                        <Empty>
                            <EmptyHeader>
                                <EmptyMedia variant="icon" class="bg-accent">
                                    <Megaphone />
                                </EmptyMedia>
                                <EmptyTitle class="text-foreground">No Announcements</EmptyTitle>
                                <EmptyDescription>Nothing new today.</EmptyDescription>
                            </EmptyHeader>
                        </Empty>
                    {/if}
                </CardContent>
            </Card>
            <Card class="bg-background text-foreground rounded-sm grow">
                <CardHeader class="flex flex-col items-center">
                    <h2 class="flex items-center">
                        <CalendarClock class="me-2" />
                        Upcoming Deadlines
                    </h2>
                    <Separator class="mt-1.75" />
                </CardHeader>
                <CardContent>
                    <!-- TODO: Replace this with something else. -->
                    {#if data.deadlines.length}
                        {#each data.deadlines as x, i (i)}
                            <DeadlineCard data={x} />
                        {/each}
                    {:else}
                        <Empty>
                            <EmptyHeader>
                                <EmptyMedia variant="icon" class="bg-accent">
                                    <Clock />
                                </EmptyMedia>
                                <EmptyTitle class="text-foreground">No Upcoming Deadlines</EmptyTitle>
                                <EmptyDescription>You're all caught up!</EmptyDescription>
                            </EmptyHeader>
                        </Empty>
                    {/if}
                </CardContent>
            </Card>
            <Card class="bg-background text-foreground rounded-sm grow">
                <CardHeader class="flex flex-col items-center">
                    <h2 class="flex items-center">
                        <CalendarDays class="me-2" />
                        Upcoming Events
                    </h2>
                    <Separator class="mt-1.75" />
                </CardHeader>
                <CardContent>
                    {#if data.events.length}
                        {#each data.events as x, i (i)}
                            <EventCard data={x} />
                        {/each}
                    {:else}
                        <Empty>
                            <EmptyHeader>
                                <EmptyMedia variant="icon" class="bg-accent">
                                    <Presentation />
                                </EmptyMedia>
                                <EmptyTitle class="text-foreground">No Upcoming Events</EmptyTitle>
                                <EmptyDescription>Take it nice and easy.</EmptyDescription>
                            </EmptyHeader>
                        </Empty>
                    {/if}
                </CardContent>
            </Card>
        </div>
    </div>
</div>
