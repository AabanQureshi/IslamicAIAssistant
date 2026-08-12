using System.Text;
using IslamCopilot.Common.Enums;
using IslamCopilot.ServiceContracts.Features.Seo;
using Microsoft.AspNetCore.Mvc;

namespace IslamCopilot.Server.DataServices.Controllers;

[ApiController]
[Route("")]
public class SeoController : ControllerBase
{
    private static readonly string[] HrefLangs = [ContentLanguages.English, ContentLanguages.Urdu, ContentLanguages.Arabic];

    // robots.txt must be served on the root path exactly.
    [Route("robots.txt")]
    public IActionResult Robots() =>
        Content("User-agent: *\nAllow: /\n\nSitemap: " + BaseUrl + "/sitemap.xml\n", "text/plain");

    [Route("sitemap.xml")]
    public IActionResult Sitemap()
    {
        var baseUrl = BaseUrl;
        var sb = new StringBuilder();
        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
        sb.Append("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\" xmlns:xhtml=\"http://www.w3.org/1999/xhtml\">");
        foreach (var page in SeoPageCatalog.Pages)
        {
            sb.Append("<url><loc>").Append(baseUrl).Append(page.Route).Append("</loc>");
            sb.Append("<xhtml:link rel=\"alternate\" hreflang=\"en\" href=\"").Append(baseUrl).Append(page.Route).Append("\"/>");
            foreach (var lang in HrefLangs.Where(l => l != ContentLanguages.English))
            {
                sb.Append("<xhtml:link rel=\"alternate\" hreflang=\"").Append(lang).Append("\" href=\"")
                  .Append(baseUrl).Append(page.Route).Append("?lang=").Append(lang).Append("\"/>");
            }
            sb.Append("</url>");
        }
        sb.Append("</urlset>");
        return Content(sb.ToString(), "application/xml");
    }

    private string BaseUrl => $"{Request.Scheme}://{Request.Host.Value}";
}