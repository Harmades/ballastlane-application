var builder = DistributedApplication.CreateBuilder(args);

// TR-03: pinned, so an Aspire upgrade cannot silently change the major version under the data volume.
var postgres = builder.AddPostgres("postgres").WithImageTag("18").WithDataVolume().WithPgAdmin();
var database = postgres.AddDatabase("taskdb");

// TR-43: generated once, persisted in the AppHost's user-secrets, never committed.
var jwtSigningKey = builder.AddParameter(
    "jwt-signing-key",
    new GenerateParameterDefault { MinLength = 48, Special = false },
    secret: true,
    persist: true);

var api = builder.AddDotnetProject("api", "../Tasked.Api/Tasked.Api.csproj")
    .WithReference(database)
    .WaitFor(database)
    .WithEnvironment("Jwt__SigningKey", jwtSigningKey)
    .WithUrlForEndpoint("https", _ => new ResourceUrlAnnotation { Url = "/scalar", DisplayText = "API docs" });

// TR-F08: `npm start` runs `prestart` (API types, then config.json from services__api__*), then `ng serve` on PORT.
var web = builder.AddJavaScriptApp("web", "../Tasked.Web", "start")
    .WithNpm()
    .WithReference(api)
    .WaitFor(api)
    .WithHttpEndpoint(env: "PORT")
    .WithExternalHttpEndpoints();

// TR-46: the API accepts cross-origin calls from the web app's origin only.
api.WithEnvironment("Cors__AllowedOrigins__0", web.GetEndpoint("http"));

await builder.Build().RunAsync();
