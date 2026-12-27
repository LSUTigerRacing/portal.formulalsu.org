<script lang="ts">
    import { onMount } from "svelte";

    import { seasonStatus } from "$lib/config/season";
    import { formatDate } from "$lib/utils";

    import type { TRAPI } from "@/common/typings/api.ts";

    /**
     * The season drawn like a motorsport timing board: each phase is a sector.
     * Finished sectors are purple, the current one fills with gold, upcoming ones are empty track.
     */
    const { season, showLink = true, next }: {
        season: TRAPI.Season
        showLink?: boolean
        next?: { title: string, deadline: string }
    } = $props();

    const status = $derived(seasonStatus(season));

    // Fill the current sector once on load; the reduced-motion rule in index.css skips the animation.
    let filled = $state(false);
    onMount(() => {
        const frame = requestAnimationFrame(() => (filled = true));
        return (): void => cancelAnimationFrame(frame);
    });
</script>

<section aria-labelledby="season-heading" class="rounded-xl bg-board text-board-foreground p-6 @2xl:p-8">
    <div class="flex flex-wrap items-start justify-between gap-6">
        <div>
            <h2 id="season-heading" class="text-sm font-sans font-medium text-board-muted tracking-normal">{season.name}</h2>
            <p class="mt-1 font-display text-2xl @2xl:text-3xl font-semibold">
                {status.current ? `${status.current.name} phase` : "Off season"}
            </p>
        </div>
        <p class="@lg:text-end">
            <span class="block font-display text-4xl @2xl:text-5xl font-semibold tabular-nums leading-none">{status.daysToCompetition}</span>
            <span class="text-sm text-board-muted">days to {season.competition.name}</span>
        </p>
    </div>

    <ol class="mt-8 grid grid-cols-2 @2xl:grid-cols-4 gap-x-3 gap-y-6">
        <!-- By position: names can repeat for a moment while the season is being edited. -->
        {#each status.phases as phase, i (i)}
            <li aria-current={phase.state === "current" ? "step" : undefined}>
                <div
                    class="h-2.5 rounded-full bg-board-track overflow-hidden"
                    role="progressbar"
                    aria-label="{phase.name} progress"
                    aria-valuemin={0}
                    aria-valuemax={100}
                    aria-valuenow={Math.round(phase.progress * 100)}
                >
                    {#if phase.state === "done"}
                        <div class="h-full w-full bg-board-done"></div>
                    {:else if phase.state === "current"}
                        <div
                            class="h-full bg-secondary transition-[width] duration-1000 ease-out"
                            style:width={filled ? `${phase.progress * 100}%` : "0%"}
                        ></div>
                    {/if}
                </div>
                <p class="mt-3 font-display text-sm font-semibold" class:text-secondary={phase.state === "current"}>
                    {phase.name}
                    {#if phase.state === "current"}
                        <span class="font-sans font-medium tabular-nums">{Math.round(phase.progress * 100)}%</span>
                    {:else if phase.state === "done"}
                        <span class="sr-only">(complete)</span>
                    {/if}
                </p>
                <p class="text-xs text-board-muted tabular-nums">{formatDate(phase.start)} – {formatDate(phase.end)}</p>
            </li>
        {/each}
    </ol>

    {#if next || showLink}
        <div class="mt-8 pt-5 border-t border-board-track flex flex-wrap items-center justify-between gap-3 text-sm">
            {#if next}
                <p><span class="text-board-muted">Next on the roadmap</span> <span class="font-semibold">{next.title}</span> <span class="text-board-muted tabular-nums">{formatDate(next.deadline)}</span></p>
            {/if}
            {#if showLink}
                <a href="/roadmap" class="font-semibold text-secondary underline-offset-4 hover:underline focus-visible:underline rounded-sm">See full roadmap</a>
            {/if}
        </div>
    {/if}
</section>
