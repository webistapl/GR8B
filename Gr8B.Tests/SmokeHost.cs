namespace Gr8B.Tests;

/// <summary>
/// Ręczny host smoke testów przeglądarkowych (TSK-067). Domyślnie pomijany.
/// Uruchomienie: GR8B_SMOKE_DIR=&lt;katalog&gt; dotnet test --filter SmokeHost. Host działa na izolowanym
/// SQLite in-memory (bez bazy użytkownika), zapisuje url.txt/credentials.txt do katalogu i czeka na plik stop.
/// </summary>
public class SmokeHost
{
    [Fact]
    public async Task Run()
    {
        var dir = Environment.GetEnvironmentVariable("GR8B_SMOKE_DIR");
        if (string.IsNullOrEmpty(dir)) return; // brak zmiennej = test nic nie robi

        Directory.CreateDirectory(dir);
        using var factory = new AppFactory();
        factory.UseKestrel(0);
        factory.StartServer();
        await factory.InitializeAuthAsync();
        // AppDbContext (modele ERP) nie jest tworzony na SQLite (sekwencje); ekrany ERP wymagają PostgreSQL (US-004).

        var password = "Sm0ke!" + Guid.NewGuid().ToString("N")[..12];
        await factory.SeedUserAsync("smoke-admin", password, "Admin");
        await factory.SeedUserAsync("smoke-user", password, "User"); // rola "User" potrzebna formularzowi tworzenia konta

        var server = factory.Services.GetRequiredService<Microsoft.AspNetCore.Hosting.Server.IServer>();
        var url = server.Features.Get<Microsoft.AspNetCore.Hosting.Server.Features.IServerAddressesFeature>()!.Addresses.First();
        File.WriteAllText(Path.Combine(dir, "credentials.txt"), "smoke-admin\n" + password);
        File.WriteAllText(Path.Combine(dir, "url.txt"), url);

        var stop = Path.Combine(dir, "stop");
        for (var i = 0; i < 1800 && !File.Exists(stop); i++) await Task.Delay(1000);
    }
}