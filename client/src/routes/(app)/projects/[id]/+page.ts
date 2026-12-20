import { api } from "$lib/modules/API";
import { orSample, sampleColumns, sampleProjects } from "$lib/sample";
import { error } from "@sveltejs/kit";

import type { PageLoad } from "./$types.js";
import type { TRAPI } from "@/common/typings/api.ts";

import { Subsystem } from "@/common/config/enums.ts";

export const load = (async ({ params }) => {
    const id = Number(params.id);
    const summary = sampleProjects.find(project => project.id === id);

    // Sample fallback: the matching sample project, with the sample board for the first one.
    const fallback: TRAPI.Project | undefined = summary && {
        ...summary,
        authorId: "1",
        subsystem: Subsystem.Battery,
        startDate: "2026-10-01",
        columns: id === 1 ? sampleColumns : sampleColumns.map(column => ({ ...column, tasks: [] })),
        users: [],
        createdAt: "",
        updatedAt: ""
    };

    const project = await orSample(api.fetchProject(id), fallback as TRAPI.Project);
    if (!project.data) error(404, "Project not found");

    return { project: project.data, sample: project.sample };
}) satisfies PageLoad;
