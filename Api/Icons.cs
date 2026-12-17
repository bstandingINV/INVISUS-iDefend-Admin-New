using Microsoft.AspNetCore.Html;

namespace Invisus.Admin.Web.Api;

/// <summary>Small inline SVG icons (Tabler outline paths), so no script or font is needed.</summary>
public static class Icons
{
    static HtmlString Svg(string body) =>
        new($"<svg class=\"ico\" viewBox=\"0 0 24 24\" aria-hidden=\"true\">{body}</svg>");

    public static readonly HtmlString Mail = Svg("<rect x=\"3\" y=\"5\" width=\"18\" height=\"14\" rx=\"2\"/><path d=\"M3 7l9 6l9 -6\"/>");
    public static readonly HtmlString Phone = Svg("<path d=\"M5 4h4l2 5l-2.5 1.5a11 11 0 0 0 5 5l1.5 -2.5l5 2v4a2 2 0 0 1 -2 2a16 16 0 0 1 -15 -15a2 2 0 0 1 2 -2\"/>");
    public static readonly HtmlString Pin = Svg("<circle cx=\"12\" cy=\"11\" r=\"3\"/><path d=\"M17.657 16.657l-4.243 4.243a2 2 0 0 1 -2.827 0l-4.244 -4.243a8 8 0 1 1 11.314 0z\"/>");
    public static readonly HtmlString Briefcase = Svg("<rect x=\"3\" y=\"7\" width=\"18\" height=\"13\" rx=\"2\"/><path d=\"M8 7v-2a2 2 0 0 1 2 -2h4a2 2 0 0 1 2 2v2\"/><path d=\"M3 13a20 20 0 0 0 18 0\"/>");
    public static readonly HtmlString Key = Svg("<circle cx=\"8\" cy=\"15\" r=\"4\"/><path d=\"M10.85 12.15l7.15 -7.15\"/><path d=\"M18 5l3 3\"/><path d=\"M15 8l3 3\"/>");
}
