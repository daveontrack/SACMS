using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SCMS.Tests.Integration;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        Environment.SetEnvironmentVariable("SUPABASE_DB_HOST", "aws-1-ap-south-1.pooler.supabase.com");
        Environment.SetEnvironmentVariable("SUPABASE_DB_PORT", "5432");
        Environment.SetEnvironmentVariable("SUPABASE_DB_NAME", "postgres");
        Environment.SetEnvironmentVariable("SUPABASE_DB_USERNAME", "postgres.teehakftrkuhprxrhplb");
        Environment.SetEnvironmentVariable("SUPABASE_DB_PASSWORD", "e0EmeewSbpNPKOOo");
        Environment.SetEnvironmentVariable("JWT_SECRET", "Y8C8vyqgtwD4AcEkeSpfTKu1o87JTCm57SrtmXpZKQTw3ggAhMCfOk8lPbOr8XuTK0OsRbnUfLj99UoB6QbF3w==");
        Environment.SetEnvironmentVariable("JWT_ISSUER", "SCMS");
        Environment.SetEnvironmentVariable("JWT_AUDIENCE", "SCMS");
        Environment.SetEnvironmentVariable("ADMIN_EMAIL", "admin@scms.local");
        Environment.SetEnvironmentVariable("ADMIN_PASSWORD", "Admin@12345");
        Environment.SetEnvironmentVariable("ADMIN_FULLNAME", "Super Administrator");
    }
}