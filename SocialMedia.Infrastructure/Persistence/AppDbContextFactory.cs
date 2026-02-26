using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace SocialMedia.Infrastructure.Persistence;

public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var current = Directory.GetCurrentDirectory();

        // Qayerdan dotnet ef ishlatganingga qarab API papkani topamiz:
        // 1) Agar hozirgi papkada appsettings.json bo'lsa => demak SocialMedia.Api ichidasan
        // 2) Aks holda solution rootdan ishlatyapsan => SocialMedia.Api/appsettings.json bo'ladi
        string apiDir;
        if (File.Exists(Path.Combine(current, "appsettings.json")))
            apiDir = current;
        else if (File.Exists(Path.Combine(current, "SocialMedia.Api", "appsettings.json")))
            apiDir = Path.Combine(current, "SocialMedia.Api");
        else
            throw new DirectoryNotFoundException(
                $"appsettings.json topilmadi. Current dir: {current}"
            );

        var config = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(apiDir, "appsettings.json"), optional: false)
            .Build();

        var cs = config.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(cs))
            throw new Exception("ConnectionStrings:Default topilmadi (appsettings.json ni tekshir).");

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(cs)
            .Options;

        return new AppDbContext(options);
    }
}