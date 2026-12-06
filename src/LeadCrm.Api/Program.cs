using LeadCrm.Agents;
using LeadCrm.Api.Endpoints;
using LeadCrm.Core.Constants;
using LeadCrm.Services;
using LeadCrm.Tools;
using Microsoft.AspNetCore.Http.Features;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddLeadCrmServices()
    .AddLeadCrmAgents(builder.Configuration)
    .AddLeadCrmTools(builder.Configuration);
builder.Services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");
builder.Services.Configure<FormOptions>(options =>
    options.MultipartBodyLengthLimit = DocumentLimits.MaxFileSizeBytes + 65536);

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAntiforgery();

app.MapLeadEndpoints();
app.MapAgentEndpoints();
app.MapAntiforgeryEndpoint();
app.MapDocumentEndpoints();

app.Run();

/// <summary>Exposed so the functional tests can host the app with WebApplicationFactory.</summary>
public partial class Program { }
