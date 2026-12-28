using System.Text.Json;
using RentLine.Models;

namespace RentLine.Helpers;

public sealed class SessionStore
{
    private readonly string _path;

    public SessionStore(string path)
    {
        _path = path;
    }

    public void Save(UserSession session)
    {
        File.WriteAllText(_path, JsonSerializer.Serialize(session));
    }

    public UserSession? Read()
    {
        if (!File.Exists(_path))
        {
            return null;
        }

        return JsonSerializer.Deserialize<UserSession>(File.ReadAllText(_path));
    }

    public void Clear()
    {
        if (File.Exists(_path))
        {
            File.Delete(_path);
        }
    }
}
