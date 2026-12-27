import { systemOf } from "$lib/permissions";

import { ProjectStatus, System, type Subsystem } from "@/common/config/enums.ts";

export const statusTone: Record<ProjectStatus, string> = {
    [ProjectStatus.Active]: "bg-go-soft text-go",
    [ProjectStatus.OnHold]: "bg-caution-soft text-caution",
    [ProjectStatus.Draft]: "bg-muted text-muted-foreground",
    [ProjectStatus.Completed]: "bg-accent text-accent-foreground"
};

/** One hue per system, away from the green, amber and red that mean status and priority. */
const systemTone: Record<System, string> = {
    [System.Chassis]: "bg-sky-100 text-sky-800",
    [System.Powertrain]: "bg-violet-100 text-violet-800",
    [System.Software]: "bg-teal-100 text-teal-800",
    [System.Business]: "bg-pink-100 text-pink-800"
};

/** A subsystem wears its system's colour, so related projects group by eye. */
export const subsystemTone = (subsystem: Subsystem): string => systemTone[systemOf(subsystem)];

const systemDot: Record<System, string> = {
    [System.Chassis]: "bg-sky-500",
    [System.Powertrain]: "bg-violet-500",
    [System.Software]: "bg-teal-500",
    [System.Business]: "bg-pink-500"
};

/** The same colour as a small dot, for lists where a tag on every row would be too loud. */
export const subsystemDot = (subsystem: Subsystem): string => systemDot[systemOf(subsystem)];

/** Column widths of a project row, shared with the list's heading so they line up. The name takes the rest. */
export const projectColumns = {
    priority: "@3xl:w-20",
    progress: "@3xl:w-40",
    due: "@3xl:w-32",
    members: "@3xl:w-16"
};
