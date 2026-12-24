using System.Security.Claims;

namespace RentLine.Helpers;

public sealed class ApiCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _http;
    private readonly SessionStore _sessions;

    public ApiCurrentUser(IHttpContextAccessor http, SessionStore sessions)
    {
        _http = http;
        _sessions = sessions;
    }

    public int? UserId
    {
        get
        {
            var claim = _http.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(claim, out var userId))
            {
                return userId;
            }

            return _sessions.Read()?.UserId;
        }
    }
}
