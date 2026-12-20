/**
 * The season roadmap. It changes about once a season, so it lives here rather than in the database.
 * Update the dates and milestones at the start of each season.
 */
export interface Milestone {
    title: string;
    /** ISO date (YYYY-MM-DD). */
    date: string;
    done: boolean;
}

export interface Phase {
    name: string;
    summary: string;
    /** ISO dates (YYYY-MM-DD), inclusive. */
    start: string;
    end: string;
    milestones: Milestone[];
}

export const season = {
    name: "2026–27 season",
    competition: { name: "FSAE Michigan EV", date: "2027-05-12" },
    phases: [
        {
            name: "Design",
            summary: "Concepts, CAD, and design reviews for every subsystem.",
            start: "2026-06-01",
            end: "2026-09-30",
            milestones: [
                { title: "Concept freeze", date: "2026-07-15", done: true },
                { title: "Preliminary design review", date: "2026-08-20", done: true },
                { title: "Critical design review", date: "2026-09-25", done: true }
            ]
        },
        {
            name: "Manufacturing",
            summary: "Order parts, machine, weld, and lay up the car.",
            start: "2026-10-01",
            end: "2027-01-31",
            milestones: [
                { title: "Frame welded", date: "2026-11-15", done: true },
                { title: "Accumulator built", date: "2026-12-20", done: false },
                { title: "Rolling chassis", date: "2027-01-25", done: false }
            ]
        },
        {
            name: "Testing",
            summary: "Shakedown, tuning, and driver practice.",
            start: "2027-02-01",
            end: "2027-04-30",
            milestones: [
                { title: "First drive", date: "2027-02-10", done: false },
                { title: "Endurance simulation", date: "2027-03-28", done: false },
                { title: "Tech inspection dry run", date: "2027-04-20", done: false }
            ]
        },
        {
            name: "Competition",
            summary: "Static events, dynamic events, and endurance.",
            start: "2027-05-01",
            end: "2027-05-16",
            milestones: [{ title: "FSAE Michigan EV", date: "2027-05-12", done: false }]
        }
    ] satisfies Phase[]
};

const DAY = 24 * 60 * 60 * 1000;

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
    const time = (iso: string): number => new Date(`${iso}T00:00:00`).getTime();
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
