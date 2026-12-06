using LeadCrm.Core.Constants;
using LeadCrm.Core.Models;
using LeadCrm.Data;
using LeadCrm.Services.Results;
using LeadCrm.Services.Validation;

namespace LeadCrm.Services.Leads;

/// <summary>Lead workflows: search, create-or-update by email, and status changes.</summary>
public sealed class LeadService
{
    private readonly LeadStore _store;

    public LeadService(LeadStore store)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
    }

    /// <summary>Filters by free-text search (name, email, company) and by status, both case-insensitive.</summary>
    public async Task<IReadOnlyList<Lead>> ListAsync(string? search, string? status)
    {
        IEnumerable<Lead> leads = await _store.GetAllAsync();

        if (!string.IsNullOrWhiteSpace(search))
        {
            leads = leads.Where(lead =>
                lead.FirstName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                lead.LastName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                lead.Email.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                (lead.Company?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            leads = leads.Where(lead => lead.Status.Equals(status, StringComparison.OrdinalIgnoreCase));
        }

        return leads.ToList();
    }

    public Task<Lead?> GetAsync(Guid id) => _store.GetByIdAsync(id);

    /// <summary>
    /// Creates a lead, or updates the existing lead with the same email (case-insensitive).
    /// An update keeps the lead's ID, status and creation date.
    /// </summary>
    public async Task<ServiceResult<Lead>> CreateOrUpdateAsync(CreateLeadRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.FirstName))
        {
            errors["firstName"] = ["First name is required."];
        }

        if (string.IsNullOrWhiteSpace(request.LastName))
        {
            errors["lastName"] = ["Last name is required."];
        }

        if (!InputRules.IsValidEmail(request.Email))
        {
            errors["email"] = ["Enter a valid email address."];
        }

        if (errors.Count > 0)
        {
            return ServiceResult<Lead>.Invalid(errors);
        }

        var lead = new Lead
        {
            Id = Guid.NewGuid(),
            FirstName = request.FirstName!.Trim(),
            LastName = request.LastName!.Trim(),
            Email = request.Email!.Trim(),
            Phone = InputRules.CleanOptionalValue(request.Phone),
            Company = InputRules.CleanOptionalValue(request.Company),
            Source = InputRules.CleanOptionalValue(request.Source),
            Status = LeadStatuses.New,
            CreatedAt = DateTimeOffset.UtcNow
        };

        var result = await _store.UpsertAsync(lead);
        return result.IsNew
            ? ServiceResult<Lead>.Created(result.Lead)
            : ServiceResult<Lead>.Ok(result.Lead);
    }

    public async Task<ServiceResult<Lead>> UpdateStatusAsync(Guid id, UpdateLeadStatusRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var status = LeadStatuses.All.FirstOrDefault(
            candidate => candidate.Equals(request.Status?.Trim(), StringComparison.OrdinalIgnoreCase));

        if (status is null)
        {
            return ServiceResult<Lead>.Invalid("status", $"Choose one of: {string.Join(", ", LeadStatuses.All)}.");
        }

        var lead = await _store.UpdateStatusAsync(id, status);
        return lead is null ? ServiceResult<Lead>.NotFound() : ServiceResult<Lead>.Ok(lead);
    }
}
