using System.Security.Claims;

namespace RentLine.Helpers;

public sealed class ApiCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _http;

    public ApiCurrentUser(IHttpContextAccessor http)
    {
        _http = http;
    }

    public int? UserId
    {
        get
        {
            var claim = _http.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(claim, out var userId) ? userId : null;
        }
    }
}
