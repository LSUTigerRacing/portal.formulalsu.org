import { expect, test } from "bun:test";

import { fromSeasonDraft, toSeasonDraft } from "./season-draft.ts";

import type { TRAPI } from "@/common/typings/api.ts";

const season: TRAPI.Season = {
    id: "s",
    name: "2026–27",
    competition: { name: "Michigan", date: "2027-05-12" },
    phases: [
        { name: "Design", summary: "", start: "2026-06-01", end: "2026-09-30" },
        { name: "Build", summary: "", start: "2026-10-01", end: "2027-01-31" }
    ],
    milestones: [
        { title: "Kickoff party", date: "2026-05-01", done: true },
        { title: "Design review", date: "2026-09-30", done: true },
        { title: "Welded", date: "2026-11-15", done: false }
    ]
};

test("editing groups milestones by phase, and saving loses none", () => {
    const draft = toSeasonDraft(season);
    expect(draft.phases.map(phase => phase.milestones.map(m => m.title))).toEqual([["Design review"], ["Welded"]]);
    expect(draft.unplaced.map(m => m.title)).toEqual(["Kickoff party"]);
    expect(fromSeasonDraft(season, draft)).toEqual(season);
});
