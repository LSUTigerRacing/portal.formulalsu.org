using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Enums;

namespace TRFSAE.MemberPortal.API;

/// <summary>
/// Who may do what, from the caller's member record. This is the role table agreed in CLAUDE.md section 8.
/// The client mirrors these rules in `client/src/lib/permissions.ts` to decide what to show; change both together.
/// </summary>
public static class Permissions
{
    /// <summary>Admins and Superadmins are the portal's admins.</summary>
    public static bool IsAdmin(UserDetailDto me) => me.Role is Role.Admin or Role.SuperAdmin;

    /// <summary>Finance is the Finance subsystem: they review orders and move them along.</summary>
    public static bool IsFinance(UserDetailDto me) => me.Subsystem == Subsystem.Finance;

    /// <summary>The system each subsystem belongs to. Matches `config.systems` in `common/src/config/config.ts`.</summary>
    private static readonly IReadOnlyDictionary<Subsystem, TRSystem> SystemOf = new Dictionary<Subsystem, TRSystem>
    {
        [Subsystem.Frame] = TRSystem.Chassis,
        [Subsystem.Aerodynamics] = TRSystem.Chassis,
        [Subsystem.Ergonomics] = TRSystem.Chassis,
        [Subsystem.Brakes] = TRSystem.Chassis,
        [Subsystem.Suspension] = TRSystem.Chassis,
        [Subsystem.Battery] = TRSystem.Powertrain,
        [Subsystem.Electronics] = TRSystem.Powertrain,
        [Subsystem.LowVoltage] = TRSystem.Powertrain,
        [Subsystem.TractiveSystem] = TRSystem.Powertrain,
        [Subsystem.App] = TRSystem.Software,
        [Subsystem.Embedded] = TRSystem.Software,
        [Subsystem.Data] = TRSystem.Software,
        [Subsystem.PublicRelations] = TRSystem.Business,
        [Subsystem.Finance] = TRSystem.Business,
    };

    /// <summary>Whether the caller leads the area a subsystem is in: their own subsystem, or their whole system.</summary>
    /// <remarks>No subsystem means nobody's area, even for a lead who has none either.</remarks>
    public static bool Leads(UserDetailDto me, Subsystem? subsystem) => subsystem is { } area && me.Role switch
    {
        Role.SubsystemLead => me.Subsystem == area,
        Role.SystemLead => SystemOf[area] == me.System,
        _ => false
    };

    /// <summary>Leads and admins create projects by role. Admins can grant Members the right one by one.</summary>
    public static bool CanCreateProjects(UserDetailDto me) => me.Role != Role.Member || me.CanCreateProjects;

    /// <summary>A project's creator, the leads of its area, and admins can change or delete it and its board's columns.</summary>
    public static bool CanManageProject(UserDetailDto me, Guid? authorId, Subsystem subsystem) =>
        IsAdmin(me) || authorId == me.Id || Leads(me, subsystem);

    /// <summary>Everyone sees their own orders. Leads see their area's. Finance and admins see all.</summary>
    public static bool CanSeeOrder(UserDetailDto me, Guid requesterId, Subsystem subsystem) =>
        IsFinance(me) || IsAdmin(me) || requesterId == me.Id || Leads(me, subsystem);

    /// <summary>
    /// Everyone sees their own record. Leads see their area's members (read-only) and Members nobody has placed yet.
    /// Admins see all.
    /// </summary>
    public static bool CanSeeMember(UserDetailDto me, UserDetailDto member) =>
        IsAdmin(me) || member.Id == me.Id || Leads(me, member.Subsystem) || (IsUnplaced(member) && LeadsAnArea(me));

    /// <summary>Leads bring Members nobody has placed yet into their own area. Moving someone who has a subsystem is for admins.</summary>
    public static bool CanPlaceMember(UserDetailDto me, UserDetailDto member, TRSystem? system, Subsystem? subsystem) =>
        IsUnplaced(member) && Leads(me, subsystem) && SystemOf[subsystem!.Value] == system;

    private static bool IsUnplaced(UserDetailDto member) => member.Role == Role.Member && member.Subsystem is null;

    private static bool LeadsAnArea(UserDetailDto me) => me.Role switch
    {
        Role.SubsystemLead => me.Subsystem is not null,
        Role.SystemLead => me.System is not null,
        _ => false
    };

    /// <summary>Leads and admins edit the season roadmap: its phases, milestones and competition.</summary>
    public static bool CanEditSeason(UserDetailDto me) => IsAdmin(me) || me.Role is Role.SystemLead or Role.SubsystemLead;

    /// <summary>Only Superadmins start a new season: it archives graduates and resets everyone's dues.</summary>
    public static bool CanRollOver(UserDetailDto me) => me.Role == Role.SuperAdmin;

    /// <summary>Admins assign roles up to System Lead and manage everyone below Admin. Superadmins manage anyone.</summary>
    public static bool CanAssignRole(UserDetailDto me, Role role) =>
        me.Role == Role.SuperAdmin || (me.Role == Role.Admin && role is not (Role.Admin or Role.SuperAdmin));
}
