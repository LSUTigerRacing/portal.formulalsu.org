import { daysUntil } from "$lib/utils";

import type { TRAPI } from "@/common/typings/api.ts";

import { ProjectStatus } from "@/common/config/enums.ts";

/**
 * Where the season stands, from the season leads and admins edit on the roadmap page (`/api/season`).
 * Projects that count toward the roadmap (`project.onRoadmap`) and milestones fall in the phase their date is in.
 */
export type Phase = TRAPI.Season["phases"][number];

const DAY = 24 * 60 * 60 * 1000;
/** Local midnight of an ISO date's calendar day. Deadlines are dates saved at midnight UTC, so the time part is dropped. */
const time = (iso: string): number => new Date(`${iso.slice(0, 10)}T00:00:00`).getTime();
const within = (iso: string, phase: Phase): boolean =>
    time(iso) >= time(phase.start) && time(iso) < time(phase.end) + DAY;

export interface PhaseStatus extends Phase {
    /** 0 to 1: how much of the phase's date range has passed. */
    progress: number;
    state: "done" | "current" | "upcoming";
}

export interface SeasonStatus {
    phases: PhaseStatus[];
    current: PhaseStatus | undefined;
    daysToCompetition: number;
}

/**
 * Where the season stands on a given day: which phase is current and how far through it we are.
 */
export function seasonStatus(season: TRAPI.Season, now = new Date()): SeasonStatus {
    const phases = season.phases.map((phase): PhaseStatus => {
        const start = time(phase.start);
        const end = time(phase.end) + DAY;
        const progress = Math.min(1, Math.max(0, (now.getTime() - start) / (end - start)));
        return { ...phase, progress, state: progress >= 1 ? "done" : progress > 0 ? "current" : "upcoming" };
    });

    return {
        phases,
        current: phases.find(phase => phase.state === "current"),
        daysToCompetition: Math.max(0, Math.ceil((time(season.competition.date) - now.getTime()) / DAY))
    };
}

interface RoadmapProject {
    title: string;
    deadline: string;
    status: ProjectStatus;
    onRoadmap: boolean;
}

/**
 * Each phase with the milestones and roadmap projects dated in it. Projects due outside the season's phases are
 * left out, so last season's drop off once a new season starts.
 */
export function roadmapPhases<P extends RoadmapProject>(
    season: TRAPI.Season,
    projects: P[]
): Array<Phase & { milestones: TRAPI.Season["milestones"]; projects: P[] }> {
    const counted = projects
        .filter(project => project.onRoadmap)
        .toSorted((a, b) => time(a.deadline) - time(b.deadline));
    return season.phases.map(phase => ({
        ...phase,
        milestones: season.milestones.filter(milestone => within(milestone.date, phase)),
        projects: counted.filter(project => within(project.deadline, phase))
    }));
}

/** The roadmap project due soonest that isn't completed or past due, if any. */
export const nextOnRoadmap = <P extends RoadmapProject>(season: TRAPI.Season, projects: P[]): P | undefined =>
    roadmapPhases(season, projects)
        .flatMap(phase => phase.projects)
        .find(project => project.status !== ProjectStatus.Completed && daysUntil(project.deadline) >= 0);
