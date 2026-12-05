var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithDataVolume()
    .WithPgAdmin();

var database = postgres.AddDatabase("taskdb");

builder.AddDotnetProject("api", "../Tasked.Api/Tasked.Api.csproj")
    .WithReference(database)
    .WaitFor(database);

await builder.Build().RunAsync();
