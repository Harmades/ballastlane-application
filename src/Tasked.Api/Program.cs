using System.Text.Json;
using System.Text.Json.Serialization;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Scalar.AspNetCore;
using Tasked.Api.Http;
using Tasked.Api.OpenApi;
using Tasked.Api.Security;
using Tasked.Application.Tasks;
using Tasked.Application.Users;
using Tasked.Domain.Common;
using Tasked.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddInfrastructure();

var services = builder.Services;
services.AddSingleton<TaskService>();
services.AddSingleton<UserService>();
services.AddSingleton<AuthService>();

// Errors (TR-55, TR-59): one shape for ours and the framework's.
services.AddSingleton<IProblemDetailsWriter, OAuthProblemWriter>();
services.AddProblemDetails(options => options.CustomizeProblemDetails = Problems.Complete);
services.AddExceptionHandler<UnhandledExceptionHandler>();

// TR-54. Request bodies are read by hand (RequestBody); these govern responses and the generated schemas.
static void ConfigureJson(JsonSerializerOptions json)
{
    json.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    json.NumberHandling = JsonNumberHandling.Strict;
    json.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
    // Enums are strings through [JsonConverter] on each wire enum, which keeps their exact spellings.
}

services.ConfigureHttpJsonOptions(options => ConfigureJson(options.SerializerOptions));
services.AddControllers()
    .AddJsonOptions(options => ConfigureJson(options.JsonSerializerOptions))
    .ConfigureApiBehaviorOptions(options =>
    {
        // Bodies are never model-bound, so binding errors can only come from query parameters or headers.
        options.InvalidModelStateResponseFactory = context =>
        {
            var name = context.ModelState.First(e => e.Value?.Errors.Count > 0).Key;
            return ProblemResults.Problem(context.HttpContext, Problems.Create(
                StatusCodes.Status400BadRequest, ErrorCodes.InvalidQueryParameter, $"The value of '{name}' is invalid."));
        };
    });

// TR-53: required ?api-version=2026-12-01.
services.AddApiVersioning(options =>
    {
        options.DefaultApiVersion = new ApiVersion(new DateOnly(2026, 12, 1));
        options.AssumeDefaultVersionWhenUnspecified = false;
        options.ReportApiVersions = false;
        options.ApiVersionReader = new QueryStringApiVersionReader("api-version");
    })
    .AddMvc()
    .AddApiExplorer(options =>
    {
        options.GroupNameFormat = "yyyy'-'MM'-'dd";
        options.SubstituteApiVersionInUrl = false;

        // Documents are grouped by API (tasks, identity), not by version (TR-52).
        options.FormatGroupName = (group, _) => group;
    });

// TR-52: two documents generated from code; compared with the YAML by CT-01.
services.AddOpenApi(ApiDocuments.Tasks, ContractTransformers.Apply);
services.AddOpenApi(ApiDocuments.Identity, ContractTransformers.Apply);

services.AddJwtAuthentication();
services.AddTokenRateLimiting(builder.Configuration);

// TR-46: only the SPA origin, which Aspire provides.
var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(origins)
    .AllowAnyHeader()
    .WithMethods("GET", "POST", "PATCH", "DELETE")
    .WithExposedHeaders("ETag", "Location", "x-error-code", "Retry-After")));

var app = builder.Build();

await app.Services.InitializeDatabaseAsync();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseTokenFormBuffering();
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi("/openapi/{documentName}.json").AllowAnonymous();
    app.MapSpecDocuments();
    app.MapScalarApiReference("/scalar", (options, context) =>
        {
            options.WithTitle("Tasked API")
                .AddDocument("tasks", "Tasks API", "/openapi/tasks.yaml")
                .AddDocument("identity", "Identity API", "/openapi/identity.yaml")
                .AddPreferredSecuritySchemes("bearerAuth");

            // The YAML's server port is illustrative (Aspire assigns the real one): send live requests to this host.
            options.Servers = [new ScalarServer($"{context.Request.Scheme}://{context.Request.Host}", "This host")];
        })
        .AllowAnonymous();

    // The API's own URL opens the docs (TR-51); kept out of the generated document, which must match the YAML (CT-01).
    app.MapGet("/", () => Results.Redirect("/scalar")).AllowAnonymous().ExcludeFromDescription();
}

app.MapDefaultEndpoints();
app.MapControllers();

await app.RunAsync();

public partial class Program;
