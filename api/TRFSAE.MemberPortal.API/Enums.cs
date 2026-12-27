using System.Runtime.Serialization;
using JsonStringEnumMemberName = System.Text.Json.Serialization.JsonStringEnumMemberNameAttribute;

namespace TRFSAE.MemberPortal.API.Enums;

public enum TRSystem
{
    Chassis,
    Powertrain,
    Software,
    Business
}

public enum Subsystem
{
    // Chassis
    Frame,
    Aerodynamics,
    Ergonomics,
    Brakes,
    Suspension,

    // Powertrain
    Battery,
    Electronics,
    [EnumMember(Value = "Low Voltage"), JsonStringEnumMemberName("Low Voltage")]
    LowVoltage,
    [EnumMember(Value = "Tractive System"), JsonStringEnumMemberName("Tractive System")]
    TractiveSystem,

    // Software
    [EnumMember(Value = "App Development"), JsonStringEnumMemberName("App Development")]
    App,
    [EnumMember(Value = "Embedded Systems"), JsonStringEnumMemberName("Embedded Systems")]
    Embedded,
    [EnumMember(Value = "Data Acquisition"), JsonStringEnumMemberName("Data Acquisition")]
    Data,

    // Business
    Finance,
    [EnumMember(Value = "Public Relations"), JsonStringEnumMemberName("Public Relations")]
    PublicRelations
}

public enum ShirtSize
{
    [EnumMember(Value = "Extra Small"), JsonStringEnumMemberName("Extra Small")]
    XS,
    [EnumMember(Value = "Small"), JsonStringEnumMemberName("Small")]
    S,
    [EnumMember(Value = "Medium"), JsonStringEnumMemberName("Medium")]
    M,
    [EnumMember(Value = "Large"), JsonStringEnumMemberName("Large")]
    L,
    [EnumMember(Value = "Extra Large"), JsonStringEnumMemberName("Extra Large")]
    XL,
    [EnumMember(Value = "Extra Extra Large"), JsonStringEnumMemberName("Extra Extra Large")]
    XXL
}

public enum Role
{
    [EnumMember(Value = "Superadmin"), JsonStringEnumMemberName("Superadmin")]
    SuperAdmin,
    Admin,
    [EnumMember(Value = "System Lead"), JsonStringEnumMemberName("System Lead")]
    SystemLead,
    [EnumMember(Value = "Subsystem Lead"), JsonStringEnumMemberName("Subsystem Lead")]
    SubsystemLead,
    Member
}

public enum ProjectPriority
{
    Low,
    Medium,
    High
}

public enum ProjectStatus
{
    Draft,
    Active,
    [EnumMember(Value = "On Hold"), JsonStringEnumMemberName("On Hold")]
    OnHold,
    Completed
}

public enum OrderStatus
{
    Pending,
    Denied,
    Approved,
    Delivering,
    Delivered,
    Claimed
}

public enum ProjectTaskPriority
{
    Backlog,
    Low,
    Medium,
    High
}

/// <summary>How much a member uses the portal. Worked out from their dates (`UserDetailDto`), not stored.</summary>
public enum Activity
{
    Active,
    /// <summary>They visit, but haven't changed anything lately. A prompt to ask, not proof that they don't contribute.</summary>
    [EnumMember(Value = "Viewing only"), JsonStringEnumMemberName("Viewing only")]
    ViewingOnly,
    /// <summary>They haven't visited lately, or ever.</summary>
    Inactive
}
