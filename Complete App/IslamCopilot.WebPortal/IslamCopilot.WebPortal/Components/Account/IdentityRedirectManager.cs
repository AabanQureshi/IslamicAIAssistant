using Microsoft.AspNetCore.Components;

namespace IslamCopilot.WebPortal.Components.Account
{
    internal sealed class IdentityRedirectManager(NavigationManager navigationManager)
    {
        public const string StatusCookieName = "Identity.StatusMessage";

        private static readonly CookieBuilder StatusCookieBuilder = new()
        {
            SameSite = SameSiteMode.Strict,
            HttpOnly = true,
            IsEssential = true,
            MaxAge = TimeSpan.FromSeconds(5),
        };

        /// <summary>
        /// Safely redirects to the specified URI without throwing NavigationException to callers.
        /// The NavigationException is caught internally and handled by the Blazor framework as a redirect.
        /// </summary>
        public void RedirectTo(string? uri)
        {
            uri ??= "";

            // Prevent open redirects.
            if (!Uri.IsWellFormedUriString(uri, UriKind.Relative))
            {
                uri = navigationManager.ToBaseRelativePath(uri);
            }

            try
            {
                navigationManager.NavigateTo(uri);
            }
            catch (NavigationException)
            {
                // Expected behavior - NavigationException is how Blazor signals a redirect in static components.
                // The framework will handle the actual navigation, so we suppress this exception here.
            }
        }

        /// <summary>
        /// Safely redirects to the specified URI with query parameters.
        /// </summary>
        public void RedirectTo(string uri, Dictionary<string, object?> queryParameters)
        {
            var uriWithoutQuery = navigationManager.ToAbsoluteUri(uri).GetLeftPart(UriPartial.Path);
            var newUri = navigationManager.GetUriWithQueryParameters(uriWithoutQuery, queryParameters);
            RedirectTo(newUri);
        }

        /// <summary>
        /// Safely redirects to the specified URI and sets a status message cookie.
        /// </summary>
        public void RedirectToWithStatus(string uri, string message, HttpContext context)
        {
            context.Response.Cookies.Append(StatusCookieName, message, StatusCookieBuilder.Build(context));
            RedirectTo(uri);
        }

        private string CurrentPath => navigationManager.ToAbsoluteUri(navigationManager.Uri).GetLeftPart(UriPartial.Path);
    }
}