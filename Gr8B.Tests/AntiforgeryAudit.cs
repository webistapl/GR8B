using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace Gr8B.Tests;

/// <summary>
/// Wykrywa wyłączenie walidacji antiforgery w obu mechanizmach: metadane endpointu (IAntiforgeryMetadata)
/// oraz filtry MVC ([IgnoreAntiforgeryToken] na akcji, kontrolerze lub globalnie widoczne w FilterDescriptors).
/// </summary>
internal static class AntiforgeryAudit
{
    public static List<ControllerActionDescriptor> Actions(IServiceProvider services) =>
        services.GetRequiredService<IActionDescriptorCollectionProvider>()
            .ActionDescriptors.Items.OfType<ControllerActionDescriptor>().ToList();

    public static string[] OptOuts(IEnumerable<ControllerActionDescriptor> actions) =>
        actions.Where(IsOptedOut)
            .Select(d => $"{d.ControllerName}.{d.ActionName}")
            .Distinct().OrderBy(x => x, StringComparer.Ordinal).ToArray();

    private static bool IsOptedOut(ControllerActionDescriptor d) =>
        d.EndpointMetadata.OfType<IAntiforgeryMetadata>().Any(m => !m.RequiresValidation)
        || d.FilterDescriptors.Select(f => f.Filter).OfType<IgnoreAntiforgeryTokenAttribute>().Any();
}

// Kontrolery próbne: dodawane do hosta wyłącznie na potrzeby kontrolowanej próby regresji (AppFactory(withProbe: true)).
[AllowAnonymous]
[Route("probe/action")]
public class ProbeActionController : Controller
{
    [HttpPost, IgnoreAntiforgeryToken]
    public IActionResult Post() => Ok();
}

[AllowAnonymous, IgnoreAntiforgeryToken]
[Route("probe/controller")]
public class ProbeControllerLevelController : Controller
{
    [HttpPost]
    public IActionResult Post() => Ok();
}