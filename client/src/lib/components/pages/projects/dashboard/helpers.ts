import { getLocalTimeZone, today, type CalendarDate } from "@internationalized/date";

import type { TRAPI } from "@/common/typings/api.ts";

import { ProjectPriority, ProjectStatus, type Subsystem } from "@/common/config/enums.ts";

export interface NewProjectProps {
    title: TRAPI.Project["title"];
    description: TRAPI.Project["description"];
    subsystem: Subsystem | undefined;
    status: ProjectStatus;
    priority: ProjectPriority;
    onRoadmap: boolean;
    memberEmail: TRAPI.User["email"];
    members: Array<TRAPI.User["email"]>;
    startDateOpen: boolean;
    dueDateOpen: boolean;
    startDate: CalendarDate;
    dueDate: CalendarDate | undefined;
    page: number;
    error: string | undefined;
    loading: boolean;
}

/**
 * Fresh form state for a new project. A function, so every form starts clean (and today's date is current).
 */
export const initialNewProjectData = (): NewProjectProps => ({
    title: "",
    description: "",
    subsystem: undefined,
    status: ProjectStatus.Draft,
    priority: ProjectPriority.Medium,
    onRoadmap: true,
    memberEmail: "",
    members: [],
    startDateOpen: false,
    dueDateOpen: false,
    startDate: today(getLocalTimeZone()),
    dueDate: undefined,
    page: 0,
    error: undefined,
    loading: false
});
