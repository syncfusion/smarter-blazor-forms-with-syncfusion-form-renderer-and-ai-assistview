using Syncfusion.Blazor;
using FormRendererAISample.Components;

// Replace the placeholders locally; never commit a real API key.
string apiKey = "you api key here";
string deploymentName = "you deployment name here";
string endpoint = "https://your-resource-name.openai.azure.com/";

var builder = WebApplication.CreateBuilder(args);
apiKey = builder.Configuration["AzureOpenAI:ApiKey"] ?? apiKey;
deploymentName = builder.Configuration["AzureOpenAI:DeploymentName"] ?? deploymentName;
endpoint = builder.Configuration["AzureOpenAI:Endpoint"] ?? endpoint;
builder.Configuration["AzureOpenAI:ApiKey"] = apiKey;
builder.Configuration["AzureOpenAI:DeploymentName"] = deploymentName;
builder.Configuration["AzureOpenAI:Endpoint"] = endpoint;

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddSyncfusionBlazor();
builder.Services.AddHttpClient();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();

app.MapPost("/api/upload/save", async (HttpRequest request) =>
{
    var uploadedFile = (await request.ReadFormAsync()).Files.FirstOrDefault();
    if (uploadedFile is null)
    {
        return Results.BadRequest("The upload request did not contain a file.");
    }

    var extension = Path.GetExtension(uploadedFile.FileName);
    if (!string.Equals(extension, ".pdf", StringComparison.OrdinalIgnoreCase)
        && !string.Equals(extension, ".doc", StringComparison.OrdinalIgnoreCase)
        && !string.Equals(extension, ".docx", StringComparison.OrdinalIgnoreCase))
    {
        return Results.BadRequest("Only PDF, DOC, or DOCX resumes are allowed.");
    }

    const long maxFileSize = 30_000_000;
    if (uploadedFile.Length > maxFileSize)
    {
        return Results.BadRequest("The uploaded file exceeds the 30 MB limit.");
    }

    var uploadDirectory = Path.Combine(Path.GetTempPath(), "FormRendererAISampleResumes");
    Directory.CreateDirectory(uploadDirectory);
    var filePath = Path.Combine(uploadDirectory, Guid.NewGuid().ToString("N"));

    await using var output = new FileStream(filePath, FileMode.CreateNew, FileAccess.Write);
    await uploadedFile.CopyToAsync(output);

    return Results.Ok(new { fileName = Path.GetFileName(uploadedFile.FileName) });
}).DisableAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
