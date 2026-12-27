import type { TRAPI } from "@/common/typings/api.ts";

import { config } from "@/common/config/config.ts";
import { Role, Subsystem, type System } from "@/common/config/enums.ts";

/**
 * Who may do what, mirroring the API's `Permissions.cs` (the role table in CLAUDE.md section 8).
 * These only decide what the page shows: the API checks every request itself. Change both together.
 */
type Member = Pick<TRAPI.User, "id" | "role" | "system" | "subsystem" | "canCreateProjects">;

export const systemOf = (subsystem: Subsystem): System =>
    (Object.entries(config.systems) as Array<[System, Subsystem[]]>).find(([, subsystems]) =>
        subsystems.includes(subsystem)
    )![0];

/** Admins and Superadmins are the portal's admins. */
export const isAdmin = (me: Member): boolean => me.role === Role.Admin || me.role === Role.Superadmin;

export const isSuperadmin = (me: Member): boolean => me.role === Role.Superadmin;

/** Finance is the Finance subsystem: they review orders and move them along. */
export const isFinance = (me: Pick<Member, "subsystem">): boolean => me.subsystem === Subsystem.Finance;

/** Whether `me` leads the area a subsystem is in: their own subsystem, or their whole system. */
export const leads = (me: Member, subsystem: Subsystem | null): boolean =>
    // No subsystem means nobody's area, even for a lead who has none either.
    subsystem !== null &&
    (me.role === Role.SubsystemLead
        ? me.subsystem === subsystem
        : me.role === Role.SystemLead && systemOf(subsystem) === me.system);

export const isLead = (me: Member): boolean => me.role === Role.SubsystemLead || me.role === Role.SystemLead;

/** Leads and admins create projects by role. Admins can grant Members the right one by one. */
export const canCreateProjects = (me: Member): boolean => me.role !== Role.Member || me.canCreateProjects;

/** A project's creator, the leads of its area, and admins can edit or delete it and change its board's columns. */
export const canManageProject = (me: Member, project: Pick<TRAPI.Project, "authorId" | "subsystem">): boolean =>
    isAdmin(me) || project.authorId === me.id || leads(me, project.subsystem);

/** Admins see every member, leads see their area's (read-only), everyone else only themselves. */
export const canSeeRoster = (me: Member): boolean => isAdmin(me) || isLead(me);

/** The subsystems `me` can bring a member into: a lead's own area. Only Members nobody has placed yet can be brought in. */
export const placesFor = (me: Member, member: Pick<Member, "role" | "subsystem">): Subsystem[] =>
    member.role === Role.Member && member.subsystem === null
        ? Object.values(Subsystem).filter(subsystem => leads(me, subsystem))
        : [];

/** Everyone sees their own record, leads their area's and people nobody has placed yet, admins all. */
export const canSeeMember = (me: Member, member: Pick<Member, "id" | "role" | "subsystem">): boolean =>
    isAdmin(me) || member.id === me.id || leads(me, member.subsystem) || placesFor(me, member).length > 0;

/** Everyone sees their own orders, leads their area's, finance and admins all. */
export const canSeeOrder = (me: Member, order: Pick<TRAPI.Order, "requesterId" | "subsystem">): boolean =>
    isFinance(me) || isAdmin(me) || order.requesterId === me.id || leads(me, order.subsystem);

/** Whether `me` sees orders other than their own. */
export const seesOthersOrders = (me: Member): boolean => isFinance(me) || isAdmin(me) || isLead(me);

/** Leads and admins edit the season roadmap. */
export const canEditSeason = (me: Member): boolean => isAdmin(me) || isLead(me);

/** Admins assign roles up to System Lead and manage everyone below Admin. Superadmins manage anyone. */
export const canAssignRole = (me: Member, role: Role): boolean =>
    me.role === Role.Superadmin || (me.role === Role.Admin && role !== Role.Admin && role !== Role.Superadmin);
