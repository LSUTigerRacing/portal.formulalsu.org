import { api } from "$lib/modules/API";
import { orSample, sampleColumns, sampleProjects } from "$lib/sample";
import { error } from "@sveltejs/kit";
import { isAxiosError } from "axios";

import type { PageLoad } from "./$types.js";
import type { TRAPI } from "@/common/typings/api.ts";

export const load = (async ({ params }) => {
    const id = Number(params.id);
    const summary = sampleProjects.find(project => project.id === id);

    // Sample fallback: the matching sample project, with the sample board for the first one.
    const fallback: TRAPI.Project | undefined = summary && {
        ...summary,
        // The first member made it, so "View as" can try a creator who isn't a lead or admin (Olivia, on Rear wing).
        authorId: summary.users[0]?.id ?? "1",
        description:
            id === 1
                ? "Six-segment battery pack: cells, monitoring, and enclosure, ready for the shakedown."
                : undefined,
        startDate: "2026-10-01",
        columns: id === 1 ? sampleColumns : sampleColumns.map(column => ({ ...column, tasks: [] })),
        createdAt: "",
        updatedAt: ""
    };

    const missing = "This project doesn't exist. It may have been deleted.";
    if (!Number.isInteger(id)) error(404, missing);
    const project = await orSample(api.fetchProject(id), fallback as TRAPI.Project).catch(err => {
        if (isAxiosError(err) && err.response?.status === 404) error(404, missing);
        throw err;
    });
    if (!project.data) error(404, missing);

    return { project: project.data, sample: project.sample };
}) satisfies PageLoad;
