using System.Runtime.Serialization;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using JsonStringEnumMemberName = System.Text.Json.Serialization.JsonStringEnumMemberNameAttribute;

namespace TRFSAE.MemberPortal.API.Enums;

[JsonConverter(typeof(StringEnumConverter))]
public enum TRSystem
{
    Chassis,
    Powertrain,
    Software,
    Business
}

[JsonConverter(typeof(StringEnumConverter))]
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

[JsonConverter(typeof(StringEnumConverter))]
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

[JsonConverter(typeof(StringEnumConverter))]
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

[JsonConverter(typeof(StringEnumConverter))]
public enum ProjectPriority
{
    Low,
    Medium,
    High
}

[JsonConverter(typeof(StringEnumConverter))]
public enum ProjectStatus
{
    Draft,
    Active,
    [EnumMember(Value = "On Hold"), JsonStringEnumMemberName("On Hold")]
    OnHold,
    Completed
}

[JsonConverter(typeof(StringEnumConverter))]
public enum OrderStatus
{
    Pending,
    Denied,
    Approved,
    Delivering,
    Delivered,
    Claimed
}

[JsonConverter(typeof(StringEnumConverter))]
public enum ProjectTaskPriority
{
    Backlog,
    Low,
    Medium,
    High
}
