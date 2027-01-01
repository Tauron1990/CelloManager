using System.Security.Claims;
using CelloManager.Core.Logic.Feedback;
using ColloManager.Services.Logic.Feedback;
using Microsoft.AspNetCore.Components.Authorization;

namespace CelloManager.UI.Hosting.Services;

/// <summary>
///     Passes the result of <see cref="FeedbackAccessMiddleware" /> on. A request sets it directly. A circuit has a scope of
///     its own, into which Blazor only carries the user of its connection, so the result travels there as a claim.
/// </summary>
public sealed class FeedbackAccessSource(AuthenticationStateProvider authentication) : IFeedbackAccessSource
{
    private const string ClaimType = "CelloManager.FeedbackAccess";

    private FeedbackAccess? _request;

    public async Task<FeedbackAccess> GetAccess()
    {
        if(_request is { } access)
        {
            return access;
        }

#pragma warning disable BL0013 // Asked again with every change, so the state cannot be outdated.
        AuthenticationState state = await authentication.GetAuthenticationStateAsync().ConfigureAwait(false);
#pragma warning restore BL0013
        return Enum.TryParse(state.User.FindFirst(ClaimType)?.Value, out FeedbackAccess carried) ? carried : FeedbackAccess.ReadOnly;
    }

    internal static void Set(HttpContext context, FeedbackAccess access)
    {
        context.RequestServices.GetRequiredService<FeedbackAccessSource>()._request = access;

        // Without an authentication type the user stays anonymous.
        context.User.AddIdentity(new ClaimsIdentity([new Claim(ClaimType, access.ToString())]));
    }
}
