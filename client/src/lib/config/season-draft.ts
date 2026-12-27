import type { TRAPI } from "@/common/typings/api.ts";

export type Phase = TRAPI.Season["phases"][number];

const day = (iso: string): string => iso.slice(0, 10);

/** Whether a date is in a phase, counting its first and last day. ISO dates sort as text. */
export const within = (iso: string, phase: Phase): boolean =>
    day(iso) >= day(phase.start) && day(iso) <= day(phase.end);

/** The phase a date falls in, if any. */
export const phaseOn = <P extends Phase>(phases: P[], iso: string): P | undefined =>
    phases.find(phase => within(iso, phase));

type Milestones = TRAPI.Season["milestones"];

/** The season as the roadmap's edit mode shows it: each milestone under its phase, or in `unplaced`. */
export interface SeasonDraft extends Pick<TRAPI.Season, "name" | "competition"> {
    phases: Array<Phase & { milestones: Milestones }>;
    unplaced: Milestones;
}

export function toSeasonDraft({ name, competition, phases, milestones }: TRAPI.Season): SeasonDraft {
    return {
        name,
        competition,
        phases: phases.map(phase => ({
            ...phase,
            milestones: milestones.filter(milestone => phaseOn(phases, milestone.date) === phase)
        })),
        unplaced: milestones.filter(milestone => !phaseOn(phases, milestone.date))
    };
}

/** Back to the flat shape the API saves, milestones in date order. */
export const fromSeasonDraft = (season: TRAPI.Season, { phases, unplaced, ...rest }: SeasonDraft): TRAPI.Season => ({
    ...season,
    ...rest,
    phases: phases.map(({ name, summary, start, end }) => ({ name, summary, start, end })),
    milestones: [...phases.flatMap(phase => phase.milestones), ...unplaced].toSorted((a, b) =>
        a.date.localeCompare(b.date)
    )
});
