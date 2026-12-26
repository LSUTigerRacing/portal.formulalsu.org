import { ProjectStatus } from "@/common/config/enums.ts";

export const statusTone: Record<ProjectStatus, string> = {
    [ProjectStatus.Active]: "bg-go-soft text-go",
    [ProjectStatus.OnHold]: "bg-caution-soft text-caution",
    [ProjectStatus.Draft]: "bg-muted text-muted-foreground",
    [ProjectStatus.Completed]: "bg-accent text-accent-foreground"
};
