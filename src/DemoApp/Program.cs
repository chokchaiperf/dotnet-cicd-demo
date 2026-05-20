using System.Reflection;

// Read version from assembly (patched by CI/CD pipeline)
var version = Assembly.GetExecutingAssembly()
    .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
    ?.InformationalVersion ?? "0.0.0";

var env = Environment.GetEnvironmentVariable("APP_ENV") ?? "local";

Console.WriteLine("╔══════════════════════════════════════╗");
Console.WriteLine("║        dotnet-cicd-demo app          ║");
Console.WriteLine("╚══════════════════════════════════════╝");
Console.WriteLine();
Console.WriteLine($"  Version : {version}");
Console.WriteLine($"  Env     : {env}");
Console.WriteLine($"  Built   : {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
Console.WriteLine();

// Simulate environment-specific behavior
switch (env.ToLower())
{
    case "dev":
        Console.WriteLine("  [DEV] Running in development environment.");
        Console.WriteLine("  [DEV] Simulating Firebase Dev Distribute upload... ✓");
        break;
    case "tester":
        Console.WriteLine("  [TESTER] Running tester build for QA review.");
        break;
    case "staging":
        Console.WriteLine("  [STAGING] Staging build ready.");
        Console.WriteLine("  [STAGING] Simulating Firebase (prod) distribute... ✓");
        Console.WriteLine("  [STAGING] Notifying testers via Firebase App Distribution... ✓");
        break;
    case "sandbox":
        Console.WriteLine("  [SANDBOX] Sandbox build ready.");
        Console.WriteLine("  [SANDBOX] Simulating sandbox deployment... ✓");
        break;
    case "production":
        Console.WriteLine("  [PRODUCTION] Production build ready.");
        Console.WriteLine("  [PRODUCTION] Simulating store submission (zip + review slot)... ✓");
        break;
    default:
        Console.WriteLine("  [LOCAL] Running locally.");
        break;
}

Console.WriteLine();
Console.WriteLine("  App exited successfully.");
