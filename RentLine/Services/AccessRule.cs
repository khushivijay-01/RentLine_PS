using RentLine.Entities;
using RentLine.Models;

namespace RentLine.Services;

public abstract class AccessRule : IAccessRule
{
    public abstract CommandResult? Check(User? actor);

    protected static CommandResult Refuse(string message) => CommandResult.Refused(message);

    protected static CommandResult? RequireLogin(User? actor, string message)
    {
        return actor == null ? Refuse(message) : null;
    }
}
