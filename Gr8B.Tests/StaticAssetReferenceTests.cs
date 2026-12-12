using System.Text.RegularExpressions;

namespace Gr8B.Tests;

/// <summary>
/// TSK-067: każdy lokalny zasób wskazany z widoków (<c>~/...</c>) musi istnieć w wwwroot
/// (z uwzględnieniem wielkości liter, jak na Linuksie w CI). Znane, wcześniej istniejące braki
/// są jawną listą bazową — nowe braki oraz usunięcie braku z listy (naprawa) zmieniają wynik testu.
/// </summary>
public class StaticAssetReferenceTests
{
    // Stan zastany przed TSK-067 (zob. docs/process/static-assets.md); naprawa to osobne zadanie UI.
    private static readonly string[] KnownMissing =
    {
        "lib/Chart.js/chart.umd.js",
        "lib/jquery-validation/dist/jquery.validate.min.js",
        "lib/jquery-validation-unobtrusive/dist/jquery.validate.unobtrusive.min.js",
        "lib/bootstrap/dist/js/bootstrap.bundle.min.js",
    };

    private static string ProjectDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Gr8B.sln"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "Gr8B");
    }

    private static bool ExistsCaseSensitive(string root, string relative)
    {
        var current = root;
        foreach (var part in relative.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            var match = Directory.EnumerateFileSystemEntries(current)
                .FirstOrDefault(e => string.Equals(Path.GetFileName(e), part, StringComparison.Ordinal));
            if (match == null) return false;
            current = match;
        }
        return true;
    }

    [Fact]
    public void ViewsReferenceOnlyExistingStaticAssets_ExceptKnownBaseline()
    {
        var project = ProjectDir();
        var wwwroot = Path.Combine(project, "wwwroot");
        var rx = new Regex(@"(?:src|href)\s*=\s*""~/(?<p>[^""?#]+)", RegexOptions.IgnoreCase);

        var missing = Directory.EnumerateFiles(Path.Combine(project, "Views"), "*.cshtml", SearchOption.AllDirectories)
            .SelectMany(f => rx.Matches(File.ReadAllText(f)).Select(m => m.Groups["p"].Value))
            .Where(p => !p.StartsWith("Views/", StringComparison.OrdinalIgnoreCase)
                        && Path.HasExtension(p)
                        && !ExistsCaseSensitive(wwwroot, p))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(p => p, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(KnownMissing.OrderBy(p => p, StringComparer.Ordinal), missing);
    }

    [Theory]
    [InlineData("css/sb-admin-2.min.css")]
    [InlineData("css/sb-admin-2.css")]
    [InlineData("js/sb-admin-2.min.js")]
    [InlineData("js/csrf.js")]
    public void RequiredLocalAssetsExist(string relative)
        => Assert.True(ExistsCaseSensitive(Path.Combine(ProjectDir(), "wwwroot"), relative), relative);

    /// <summary>
    /// Manifest LibMan (odtwarzanie bibliotek) musi odpowiadać katalogom w wwwroot/lib; wycofane
    /// biblioteki nie mogą wrócić przez „libman restore”. Porównanie bez rozróżniania wielkości liter,
    /// bo istniejący katalog chart.js jest odtwarzany jako Chart.js (zob. static-assets.md).
    /// </summary>
    [Fact]
    public void LibmanManifestMatchesLibDirectories_AndExcludesRetiredLibraries()
    {
        var project = ProjectDir();
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(project, "libman.json")));
        var destinations = doc.RootElement.GetProperty("libraries").EnumerateArray()
            .Select(l => l.GetProperty("destination").GetString()!.Trim('/').Replace('\\', '/'))
            .ToList();

        Assert.All(destinations, d => Assert.StartsWith("wwwroot/lib/", d));
        var manifestDirs = destinations.Select(d => d["wwwroot/lib/".Length..].Trim('/'))
            .OrderBy(d => d, StringComparer.OrdinalIgnoreCase).ToArray();
        var diskDirs = Directory.GetDirectories(Path.Combine(project, "wwwroot", "lib"))
            .Select(d => Path.GetFileName(d))
            .OrderBy(d => d, StringComparer.OrdinalIgnoreCase).ToArray();
        Assert.Equal(diskDirs, manifestDirs, StringComparer.OrdinalIgnoreCase);

        string[] retired = { "jquery-easing", "popper.js", "datatables-plugins", "jquery-validation-engine", "datatables", "bootstrap-modal" };
        Assert.Empty(manifestDirs.Intersect(retired, StringComparer.OrdinalIgnoreCase));
    }
}