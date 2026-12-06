namespace LeadCrm.Services.Documents;

/// <summary>An uploaded file as the service sees it, independent of ASP.NET's IFormFile.</summary>
public sealed record DocumentUpload(string FileName, long Length, Stream Content);
