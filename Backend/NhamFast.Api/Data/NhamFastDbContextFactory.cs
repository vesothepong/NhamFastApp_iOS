using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace NhamFast.Api.Data;

public sealed class NhamFastDbContextFactory : IDesignTimeDbContextFactory<NhamFastDbContext>
{
    public NhamFastDbContext CreateDbContext(string[] args)
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";
        var workingDirectory = Directory.GetCurrentDirectory();
        var candidateDirectories = new[]
        {
            workingDirectory,
            Path.Combine(workingDirectory, "NhamFast.Api"),
            Path.Combine(workingDirectory, "Backend", "NhamFast.Api")
        };
        var configurationDirectory = candidateDirectories.FirstOrDefault(directory =>
            File.Exists(Path.Combine(directory, "NhamFast.Api.csproj"))) ?? workingDirectory;

        var configuration = new ConfigurationBuilder()
            .SetBasePath(configurationDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile($"appsettings.{environment}.json", optional: true)
            .AddJsonFile("appsettings.Local.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("NhamFast");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "Set ConnectionStrings:NhamFast in appsettings.Local.json or the environment before creating migrations.");

        var options = new DbContextOptionsBuilder<NhamFastDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        return new NhamFastDbContext(options);
    }
}
