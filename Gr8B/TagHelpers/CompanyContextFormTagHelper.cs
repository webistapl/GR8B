using Gr8B.Companies;
using Microsoft.AspNetCore.Razor.TagHelpers;
using System.Text.Encodings.Web;

namespace Gr8B.TagHelpers;

/// <summary>
/// Formularze POST zachowują spółkę, w której zostały otwarte: dopisują ukryte pole __Company.
/// Serwer porównuje je z członkostwem, więc zmiana spółki w innej karcie nie przepisze zapisu.
/// Formularz może to wyłączyć atrybutem data-no-company (np. sam wybór spółki).
/// </summary>
[HtmlTargetElement("form")]
public sealed class CompanyContextFormTagHelper : TagHelper
{
    private readonly ICompanyContext _company;

    public CompanyContextFormTagHelper(ICompanyContext company) => _company = company;

    public override int Order => 100;

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        if (output.Attributes.ContainsName("data-no-company"))
        {
            output.Attributes.RemoveAll("data-no-company");
            return;
        }

        var method = (output.Attributes["method"]?.Value ?? context.AllAttributes["method"]?.Value)?.ToString();
        if (!string.Equals(method, "post", StringComparison.OrdinalIgnoreCase))
            return;

        CompanyContextResult result;
        try { result = await _company.ResolveAsync(allowRemembered: true); }
        catch { return; } // brak pola = zapis zostanie odrzucony przez RequireCompany (fail closed)

        if (result.Resolved)
            output.PostContent.AppendHtml(
                $"<input type=\"hidden\" name=\"{CompanyContextNames.FormField}\" value=\"{HtmlEncoder.Default.Encode(result.Company!.DataAreaId)}\" />");
    }
}