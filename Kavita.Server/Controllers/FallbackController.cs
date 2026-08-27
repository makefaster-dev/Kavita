using System;
using System.IO;
using Kavita.API.Attributes;
using Microsoft.Net.Http.Headers;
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

        // The document must never be served stale after a deploy, but revalidation
        // should be a cheap 304 rather than a full download
        Response.Headers.CacheControl = "no-cache";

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
            return ServeWithValidators(sibling, "text/html");
        }

        return ServeWithValidators(indexHtmlPath, "text/html");
    }

    private PhysicalFileResult ServeWithValidators(string path, string contentType)
    {
        var fileInfo = new FileInfo(path);
        var etag = new EntityTagHeaderValue($"\"{fileInfo.LastWriteTimeUtc.Ticks:x}-{fileInfo.Length:x}\"");
        return PhysicalFile(path, contentType, fileInfo.LastWriteTimeUtc, etag);
    }

    private static readonly (string Encoding, string Suffix)[] PrecompressedEncodings =
    [
        ("br", ".br"),
        ("gzip", ".gz")
    ];
}

