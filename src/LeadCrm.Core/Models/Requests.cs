namespace LeadCrm.Core.Models;

/// <summary>Body of <c>POST /api/leads</c>.</summary>
public sealed class CreateLeadRequest
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Company { get; set; }
    public string? Source { get; set; }
}

/// <summary>Body of <c>PUT /api/leads/{id}/status</c>.</summary>
public sealed class UpdateLeadStatusRequest
{
    public string? Status { get; set; }
}

/// <summary>Body of <c>PUT /api/leads/{id}/documents/{documentId}/review</c>.</summary>
public sealed class ReviewDocumentRequest
{
    public string? Status { get; set; }
    public string? Note { get; set; }
}
