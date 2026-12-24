namespace RentLine.Helpers;

public sealed class SessionCurrentUser : ICurrentUser
{
    private readonly SessionStore _sessions;

    public SessionCurrentUser(SessionStore sessions)
    {
        _sessions = sessions;
    }

    public int? UserId => _sessions.Read()?.UserId;
}
