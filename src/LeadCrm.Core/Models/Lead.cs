using LeadCrm.Core.Constants;

namespace LeadCrm.Core.Models;

/// <summary>A sales lead and the documents submitted for it.</summary>
public sealed class Lead
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }
    public string? Company { get; set; }
    public string? Source { get; set; }
    public string Status { get; set; } = LeadStatuses.New;
    public DateTimeOffset CreatedAt { get; set; }
    public List<LeadDocument> Documents { get; set; } = [];
}
