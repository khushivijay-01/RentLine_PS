using Microsoft.Data.Sqlite;
using RentLine.Entities;

namespace RentLine.Repositories;

public sealed class RoleRepository : IRoleRepository
{
    private readonly SqliteConnectionFactory _connections;

    public RoleRepository(SqliteConnectionFactory connections)
    {
        _connections = connections;
    }

    public Role? GetByName(string name)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Name FROM Roles WHERE Name = $name";
        command.Parameters.AddWithValue("$name", name);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadRole(reader) : null;
    }

    public Role? GetById(int id)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Name FROM Roles WHERE Id = $id";
        command.Parameters.AddWithValue("$id", id);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadRole(reader) : null;
    }

    public IReadOnlyList<Role> GetAll()
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Name FROM Roles ORDER BY Id";
        using var reader = command.ExecuteReader();
        var roles = new List<Role>();
        while (reader.Read())
        {
            roles.Add(ReadRole(reader));
        }

        return roles;
    }

    private static Role ReadRole(SqliteDataReader reader)
    {
        return new Role
        {
            Id = reader.GetInt32(0),
            Name = reader.GetString(1)
        };
    }
}
