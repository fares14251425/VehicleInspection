using System.Collections.Concurrent;

namespace VehicleInspection;

/// <summary>قفل البرنامج بكلمة سر واحدة، والجلسات بتخلص لما البرنامج يتقفل ويترجع يطلبها تاني.</summary>
public static class AppAuth
{
    public const string Password = "1425";
    public const string CookieName = "vi.auth";

    private static readonly ConcurrentDictionary<string, DateTime> Sessions = new();

    public static bool Check(string? password) =>
        string.Equals(password?.Trim(), Password, StringComparison.Ordinal);

    public static void StartSession(HttpContext context)
    {
        var token = Guid.NewGuid().ToString("N");
        Sessions[token] = DateTime.Now.AddHours(12);

        context.Response.Cookies.Append(CookieName, token, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            IsEssential = true
        });
    }

    public static bool IsSignedIn(HttpContext context)
    {
        if (!context.Request.Cookies.TryGetValue(CookieName, out var token) ||
            string.IsNullOrWhiteSpace(token))
            return false;

        if (!Sessions.TryGetValue(token, out var expires))
            return false;

        if (expires < DateTime.Now)
        {
            Sessions.TryRemove(token, out _);
            return false;
        }

        return true;
    }

    public static void SignOut(HttpContext context)
    {
        if (context.Request.Cookies.TryGetValue(CookieName, out var token) &&
            !string.IsNullOrWhiteSpace(token))
            Sessions.TryRemove(token, out _);

        context.Response.Cookies.Delete(CookieName);
    }
}
