using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace TRFSAE.MemberPortal.API.DTOs;

/// <summary>
/// One person from a sign-up spreadsheet. The import page checks the same rules (`client/src/lib/member-import.ts`) and
/// leaves out rows that break them; change both together.
/// </summary>
public class ImportMemberDto
{
    [JsonPropertyName("name"), Required, StringLength(200)]
    public required string Name { get; set; }

    [JsonPropertyName("email"), RegularExpression(@"(?i)[^\s@]+@lsu\.edu")]
    public required string Email { get; set; }

    [JsonPropertyName("sid"), Range(890000000, 899999999)]
    public required int StudentId { get; set; }

    [JsonPropertyName("gradYear"), Range(2020, 2040)]
    public required int GradYear { get; set; }
}

public class ImportResultDto
{
    [JsonPropertyName("added")]
    public int Added { get; set; }

    /// <summary>Emails left out because they already have a member record.</summary>
    [JsonPropertyName("existing")]
    public List<string> Existing { get; set; } = [];

    /// <summary>Emails left out because they belong to an archived member, who is only restored one at a time.</summary>
    [JsonPropertyName("archived")]
    public List<string> Archived { get; set; } = [];
}
