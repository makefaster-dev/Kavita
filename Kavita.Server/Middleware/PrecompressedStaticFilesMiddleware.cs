using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Hosting;
using Microsoft.Net.Http.Headers;

namespace Kavita.Server.Middleware;

/// <summary>
/// Rewrites requests for static assets to their precompressed <c>.br</c>/<c>.gz</c>
/// siblings (produced at build time by <c>UI/Web/precompress.js</c>) when the client
/// supports the encoding. Serving a max-quality precompressed file is both smaller and
/// cheaper than compressing on the fly, where a fast/low compression level is used.
/// Must run before <see cref="Microsoft.AspNetCore.Builder.StaticFileExtensions.UseStaticFiles(Microsoft.AspNetCore.Builder.IApplicationBuilder)"/>.
/// </summary>
public class PrecompressedStaticFilesMiddleware(RequestDelegate next, IHostEnvironment env)
{
    private static readonly FileExtensionContentTypeProvider ContentTypeProvider = new();
    private readonly string _webRoot = Path.Combine(env.ContentRootPath, "wwwroot");
    /// <summary>Caches which precompressed siblings exist; hashed filenames never change content.</summary>
    private readonly Dictionary<string, string?> _siblingCache = new();
    private readonly object _cacheLock = new();

    public async Task InvokeAsync(HttpContext context)
    {
        if (HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method))
        {
            var path = context.Request.Path.Value ?? string.Empty;
            var extension = Path.GetExtension(path);
            if (!string.IsNullOrEmpty(extension) && ContentTypeProvider.TryGetContentType(path, out var contentType))
            {
                var encodings = context.Request.Headers.AcceptEncoding.ToString();
                var encoding = encodings.Contains("br", StringComparison.OrdinalIgnoreCase) ? "br"
                    : encodings.Contains("gzip", StringComparison.OrdinalIgnoreCase) ? "gzip"
                    : null;

                if (encoding != null)
                {
                    var sibling = GetSibling(path, encoding == "br" ? ".br" : ".gz");
                    if (sibling != null)
                    {
                        context.Request.Path = path + (encoding == "br" ? ".br" : ".gz");
                        context.Response.Headers.ContentEncoding = encoding;
                        context.Response.Headers[HeaderNames.Vary] = "Accept-Encoding";
                        // The static-file middleware would infer the type from the .br/.gz
                        // extension; restore the original asset's type once headers are sent.
                        context.Response.OnStarting(() =>
                        {
                            context.Response.ContentType = contentType;
                            return Task.CompletedTask;
                        });
                    }
                }
            }
        }

        await next(context);
    }

    private string? GetSibling(string requestPath, string suffix)
    {
        var key = requestPath + suffix;
        lock (_cacheLock)
        {
            if (_siblingCache.TryGetValue(key, out var cached)) return cached;
        }

        string? result = null;
        var relative = requestPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        if (!relative.Contains("..", StringComparison.Ordinal))
        {
            var candidate = Path.Combine(_webRoot, relative + suffix);
            if (File.Exists(candidate)) result = key;
        }

        lock (_cacheLock)
        {
            _siblingCache[key] = result;
        }
        return result;
    }
}
