var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddControllers();

var app = builder.Build();

app.MapDefaultEndpoints();
app.MapControllers();

await app.RunAsync();

/// <summary>Entry point, exposed for WebApplicationFactory.</summary>
public partial class Program;
