using System.Net;
using System.Text.RegularExpressions;

namespace Gr8B.Tests;

internal static class HttpHelpers
{
    public static HttpClient NewClient(AppFactory factory) =>
        factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });

    public static string FormToken(string html)
    {
        var m = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(m.Success, "Brak tokenu antiforgery w formularzu.");
        return WebUtility.HtmlDecode(m.Groups[1].Value);
    }

    public static string MetaToken(string html)
    {
        var m = Regex.Match(html, "<meta name=\"csrf-token\" content=\"([^\"]+)\"");
        Assert.True(m.Success, "Brak meta csrf-token.");
        return WebUtility.HtmlDecode(m.Groups[1].Value);
    }

    public static async Task<HttpResponseMessage> LoginAsync(HttpClient client, string user, string password)
    {
        var page = await client.GetStringAsync("/Account/Login");
        return await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Username"] = user,
            ["Password"] = password,
            ["__RequestVerificationToken"] = FormToken(page)
        }));
    }
}