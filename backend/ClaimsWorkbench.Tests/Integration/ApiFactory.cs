using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ClaimsWorkbench.Tests.Integration;

// Starts the real API in memory against a throwaway SQLite database and upload folder.
// Startup seeds the database, so tests run against the same demo data as a fresh clone.
public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "claims-tests-" + Guid.NewGuid().ToString("N"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        Directory.CreateDirectory(_root);
        // Pooling off so the database file is released and can be deleted when the tests finish.
        builder.UseSetting("ConnectionStrings:ClaimsDb", $"Data Source={Path.Combine(_root, "claims.db")};Pooling=False");
        builder.UseSetting("FileStorage:RootPath", Path.Combine(_root, "uploads"));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }
}
