using System;
using System.IO;
using Kavita.API.Attributes;
using Kavita.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kavita.Server.Controllers;

[AllowAnonymous]
public class FallbackController : Controller
{

    [SkipDeviceTracking]
    public IActionResult Index()
    {
        if (HttpContext.Request.Path.StartsWithSegments("/api"))
        {
            return NotFound();
        }

        var indexHtmlPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "index.html");

        // Prefer the max-quality precompressed siblings generated at startup over
        // compressing the document at runtime on every request
        var acceptEncoding = HttpContext.Request.Headers.AcceptEncoding.ToString();
        foreach (var (encoding, suffix) in PrecompressedEncodings)
        {
            if (!acceptEncoding.Contains(encoding, StringComparison.OrdinalIgnoreCase)) continue;
            var sibling = indexHtmlPath + suffix;
            if (!System.IO.File.Exists(sibling)) continue;

            Response.Headers.ContentEncoding = encoding;
            Response.Headers.Vary = "Accept-Encoding";
            return PhysicalFile(sibling, "text/html");
        }

        return PhysicalFile(indexHtmlPath, "text/HTML");
    }

    private static readonly (string Encoding, string Suffix)[] PrecompressedEncodings =
    [
        ("br", ".br"),
        ("gzip", ".gz")
    ];
}

