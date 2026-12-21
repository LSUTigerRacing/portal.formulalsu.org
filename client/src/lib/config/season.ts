import { ProjectStatus } from "@/common/config/enums.ts";

/**
 * The season's frame: its phases and competition. It changes once a season, so it lives here rather than in
 * the database. Update the dates at the start of each season. What fills the phases is the projects that count
 * toward the roadmap (`project.onRoadmap`), placed by their deadline.
 */
export interface Phase {
    name: string;
    summary: string;
    /** ISO dates (YYYY-MM-DD), inclusive. */
    start: string;
    end: string;
}

export const season = {
    name: "2026–27 season",
    competition: { name: "FSAE Michigan EV", date: "2027-05-12" },
    phases: [
        {
            name: "Design",
            summary: "Concepts, CAD, and design reviews for every subsystem.",
            start: "2026-06-01",
            end: "2026-09-30"
        },
        {
            name: "Manufacturing",
            summary: "Order parts, machine, weld, and lay up the car.",
            start: "2026-10-01",
            end: "2027-01-31"
        },
        {
            name: "Testing",
            summary: "Shakedown, tuning, and driver practice.",
            start: "2027-02-01",
            end: "2027-04-30"
        },
        {
            name: "Competition",
            summary: "Static events, dynamic events, and endurance.",
            start: "2027-05-01",
            end: "2027-05-16"
        }
    ] satisfies Phase[]
};

const DAY = 24 * 60 * 60 * 1000;
const time = (iso: string): number => new Date(iso.length === 10 ? `${iso}T00:00:00` : iso).getTime();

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
export function seasonStatus(now = new Date()): SeasonStatus {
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

/** A project's deadline as local midnight of its calendar date. Deadlines are dates saved at midnight UTC. */
const due = (project: { deadline: string }): number => time(project.deadline.slice(0, 10));

interface RoadmapProject {
    title: string;
    deadline: string;
    status: ProjectStatus;
    onRoadmap: boolean;
}

/**
 * The projects that count toward the roadmap, grouped under the phase their deadline falls in. Projects due
 * outside this season's phases are left out, so last season's projects drop off once `season` is updated.
 */
export function roadmapPhases<P extends RoadmapProject>(projects: P[]): Array<Phase & { projects: P[] }> {
    const counted = projects.filter(project => project.onRoadmap).toSorted((a, b) => due(a) - due(b));
    return season.phases.map(phase => ({
        ...phase,
        projects: counted.filter(project => due(project) >= time(phase.start) && due(project) < time(phase.end) + DAY)
    }));
}

/** The roadmap project due soonest that isn't completed or past due, if any. */
export const nextOnRoadmap = <P extends RoadmapProject>(projects: P[], now = new Date()): P | undefined =>
    roadmapPhases(projects)
        .flatMap(phase => phase.projects)
        .find(project => project.status !== ProjectStatus.Completed && due(project) >= now.getTime());
