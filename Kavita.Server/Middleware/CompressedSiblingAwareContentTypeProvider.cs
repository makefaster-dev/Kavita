using System;
using Microsoft.AspNetCore.StaticFiles;

namespace Kavita.Server.Middleware;

/// <summary>
/// Resolves content types for precompressed sibling assets (<c>foo.js.br</c>,
/// <c>foo.css.gz</c>) from their inner extension, so a rewritten request keeps the
/// original asset's content type. Everything else defers to the wrapped provider.
/// </summary>
public class CompressedSiblingAwareContentTypeProvider(FileExtensionContentTypeProvider inner) : IContentTypeProvider
{
    public bool TryGetContentType(string subpath, out string contentType)
    {
        if (subpath.EndsWith(".br", StringComparison.OrdinalIgnoreCase))
        {
            return inner.TryGetContentType(subpath[..^3], out contentType);
        }
        if (subpath.EndsWith(".gz", StringComparison.OrdinalIgnoreCase))
        {
            return inner.TryGetContentType(subpath[..^3], out contentType);
        }
        return inner.TryGetContentType(subpath, out contentType);
    }
}
