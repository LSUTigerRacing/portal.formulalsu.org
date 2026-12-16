import { ProjectTaskPriority } from "@/common/config/enums.ts";

export enum ViewMode {
    Board = "Board",
    List = "List"
}

export const priorityTone: Record<ProjectTaskPriority, string> = {
    [ProjectTaskPriority.High]: "bg-stop-soft text-destructive",
    [ProjectTaskPriority.Medium]: "bg-caution-soft text-caution",
    [ProjectTaskPriority.Low]: "bg-muted text-muted-foreground",
    [ProjectTaskPriority.Backlog]: "border text-muted-foreground"
};

/** Column colours are stored as integers in the database. */
export const hex = (color: number): string => `#${color.toString(16).padStart(6, "0")}`;
