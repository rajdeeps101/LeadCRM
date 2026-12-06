using LeadCrm.Core.Models;
using LeadCrm.Services.Leads;

namespace LeadCrm.Api.Endpoints;

/// <summary>/api/leads: list, get, create-or-update, change status.</summary>
public static class LeadEndpoints
{
    public static WebApplication MapLeadEndpoints(this WebApplication app)
    {
        app.MapGet("/api/leads", ListLeads);
        app.MapGet("/api/leads/{id:guid}", GetLead);
        app.MapPost("/api/leads", CreateLead);
        app.MapPut("/api/leads/{id:guid}/status", UpdateLeadStatus);
        return app;
    }

    private static async Task<IResult> ListLeads(string? search, string? status, LeadService leads) =>
        Results.Ok(await leads.ListAsync(search, status));

    private static async Task<IResult> GetLead(Guid id, LeadService leads)
    {
        var lead = await leads.GetAsync(id);
        return lead is null ? Results.NotFound() : Results.Ok(lead);
    }

    private static async Task<IResult> CreateLead(CreateLeadRequest request, LeadService leads) =>
        (await leads.CreateOrUpdateAsync(request)).ToHttpResult(lead => $"/api/leads/{lead.Id}");

    private static async Task<IResult> UpdateLeadStatus(Guid id, UpdateLeadStatusRequest request, LeadService leads) =>
        (await leads.UpdateStatusAsync(id, request)).ToHttpResult();
}
