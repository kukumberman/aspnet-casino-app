using Microsoft.AspNetCore.StaticFiles;
using System.Diagnostics.CodeAnalysis;

namespace Api.Utils
{
    public sealed class CustomContentTypeProvider : IContentTypeProvider
    {
        private readonly IContentTypeProvider _defaultProvider =
            new FileExtensionContentTypeProvider();

        public bool TryGetContentType(string subpath, [MaybeNullWhen(false)] out string contentType)
        {
            var subpathLowercase = subpath.ToLower();

            if (subpathLowercase.EndsWith(".php"))
            {
                contentType = "text/html";
                return true;
            }

            return _defaultProvider.TryGetContentType(subpath, out contentType);
        }
    }
}
