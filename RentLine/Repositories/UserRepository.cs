using Microsoft.Data.Sqlite;
using RentLine.Entities;
using RentLine.Helpers;

namespace RentLine.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly SqliteConnectionFactory _connections;

    public UserRepository(SqliteConnectionFactory connections)
    {
        _connections = connections;
    }

    public User? GetByEmail(string email)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, FirstName, LastName, Email, Phone, PasswordHash, RoleId, Verified, VerificationToken, VerificationExpiry, RefreshToken, RefreshTokenExpiry, ResetToken, ResetExpiry, CreatedBy, ModifiedBy
            FROM Users
            WHERE Email = $email
            """;
        command.Parameters.AddWithValue("$email", email);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadUser(reader) : null;
    }

    public User? GetById(int id)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, FirstName, LastName, Email, Phone, PasswordHash, RoleId, Verified, VerificationToken, VerificationExpiry, RefreshToken, RefreshTokenExpiry, ResetToken, ResetExpiry, CreatedBy, ModifiedBy
            FROM Users
            WHERE Id = $id
            """;
        command.Parameters.AddWithValue("$id", id);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadUser(reader) : null;
    }

    public IReadOnlyList<User> GetAll()
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, FirstName, LastName, Email, Phone, PasswordHash, RoleId, Verified, VerificationToken, VerificationExpiry, RefreshToken, RefreshTokenExpiry, ResetToken, ResetExpiry, CreatedBy, ModifiedBy
            FROM Users
            ORDER BY Id
            """;
        using var reader = command.ExecuteReader();
        var users = new List<User>();
        while (reader.Read())
        {
            users.Add(ReadUser(reader));
        }

        return users;
    }

    public int Insert(User user, string createdAt, string createdBy)
    {
        using var connection = _connections.Open();
        return InsertUser(connection, user, createdAt, createdBy);
    }

    public (int UserId, int RoleId) InsertSignup(User user, string createdAt, string createdBy)
    {
        using var connection = _connections.Open();
        Execute(connection, "BEGIN IMMEDIATE");
        try
        {
            var roleId = CountOwners(connection) == 0 ? RoleIds.Owner : RoleIds.Tenant;
            var userId = InsertUser(connection, WithRole(user, roleId), createdAt, createdBy);
            Execute(connection, "COMMIT");
            return (userId, roleId);
        }
        catch
        {
            Execute(connection, "ROLLBACK");
            throw;
        }
    }

    public void SaveVerification(int userId, string token, string expiry, string modifiedAt, string modifiedBy)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Users
            SET VerificationToken = $token, VerificationExpiry = $expiry, ModifiedAt = $modifiedAt, ModifiedBy = $modifiedBy
            WHERE Id = $id
            """;
        command.Parameters.AddWithValue("$token", token);
        command.Parameters.AddWithValue("$expiry", expiry);
        command.Parameters.AddWithValue("$modifiedAt", modifiedAt);
        command.Parameters.AddWithValue("$modifiedBy", modifiedBy);
        command.Parameters.AddWithValue("$id", userId);
        command.ExecuteNonQuery();
    }

    public void MarkVerified(int userId, string modifiedAt, string modifiedBy)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Users
            SET Verified = 1, VerificationToken = NULL, VerificationExpiry = NULL, ModifiedAt = $modifiedAt, ModifiedBy = $modifiedBy
            WHERE Id = $id
            """;
        command.Parameters.AddWithValue("$modifiedAt", modifiedAt);
        command.Parameters.AddWithValue("$modifiedBy", modifiedBy);
        command.Parameters.AddWithValue("$id", userId);
        command.ExecuteNonQuery();
    }

    public void UpdateProfile(int userId, string firstName, string lastName, string phone, string modifiedAt, string modifiedBy)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Users
            SET FirstName = $firstName, LastName = $lastName, Phone = $phone, ModifiedAt = $modifiedAt, ModifiedBy = $modifiedBy
            WHERE Id = $id
            """;
        command.Parameters.AddWithValue("$firstName", firstName);
        command.Parameters.AddWithValue("$lastName", lastName);
        command.Parameters.AddWithValue("$phone", phone);
        command.Parameters.AddWithValue("$modifiedAt", modifiedAt);
        command.Parameters.AddWithValue("$modifiedBy", modifiedBy);
        command.Parameters.AddWithValue("$id", userId);
        command.ExecuteNonQuery();
    }

    public void UpdateRole(int userId, int roleId, string modifiedAt, string modifiedBy)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Users
            SET RoleId = $roleId, ModifiedAt = $modifiedAt, ModifiedBy = $modifiedBy
            WHERE Id = $id
            """;
        command.Parameters.AddWithValue("$roleId", roleId);
        command.Parameters.AddWithValue("$modifiedAt", modifiedAt);
        command.Parameters.AddWithValue("$modifiedBy", modifiedBy);
        command.Parameters.AddWithValue("$id", userId);
        command.ExecuteNonQuery();
    }

    public void SaveRefreshToken(int userId, string tokenHash, string expiry, string modifiedAt, string modifiedBy)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Users
            SET RefreshToken = $token, RefreshTokenExpiry = $expiry, ModifiedAt = $modifiedAt, ModifiedBy = $modifiedBy
            WHERE Id = $id
            """;
        command.Parameters.AddWithValue("$token", tokenHash);
        command.Parameters.AddWithValue("$expiry", expiry);
        command.Parameters.AddWithValue("$modifiedAt", modifiedAt);
        command.Parameters.AddWithValue("$modifiedBy", modifiedBy);
        command.Parameters.AddWithValue("$id", userId);
        command.ExecuteNonQuery();
    }

    public void ClearRefreshToken(int userId, string modifiedAt, string modifiedBy)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Users
            SET RefreshToken = NULL, RefreshTokenExpiry = NULL, ModifiedAt = $modifiedAt, ModifiedBy = $modifiedBy
            WHERE Id = $id
            """;
        command.Parameters.AddWithValue("$modifiedAt", modifiedAt);
        command.Parameters.AddWithValue("$modifiedBy", modifiedBy);
        command.Parameters.AddWithValue("$id", userId);
        command.ExecuteNonQuery();
    }

    public void SaveResetToken(int userId, string tokenHash, string expiry, string modifiedAt, string modifiedBy)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Users
            SET ResetToken = $token, ResetExpiry = $expiry, ModifiedAt = $modifiedAt, ModifiedBy = $modifiedBy
            WHERE Id = $id
            """;
        command.Parameters.AddWithValue("$token", tokenHash);
        command.Parameters.AddWithValue("$expiry", expiry);
        command.Parameters.AddWithValue("$modifiedAt", modifiedAt);
        command.Parameters.AddWithValue("$modifiedBy", modifiedBy);
        command.Parameters.AddWithValue("$id", userId);
        command.ExecuteNonQuery();
    }

    public void UpdatePassword(int userId, string passwordHash, string modifiedAt, string modifiedBy)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Users
            SET PasswordHash = $passwordHash, ResetToken = NULL, ResetExpiry = NULL, ModifiedAt = $modifiedAt, ModifiedBy = $modifiedBy
            WHERE Id = $id
            """;
        command.Parameters.AddWithValue("$passwordHash", passwordHash);
        command.Parameters.AddWithValue("$modifiedAt", modifiedAt);
        command.Parameters.AddWithValue("$modifiedBy", modifiedBy);
        command.Parameters.AddWithValue("$id", userId);
        command.ExecuteNonQuery();
    }

    public User? GetByRefreshToken(string tokenHash)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, FirstName, LastName, Email, Phone, PasswordHash, RoleId, Verified, VerificationToken, VerificationExpiry, RefreshToken, RefreshTokenExpiry, ResetToken, ResetExpiry, CreatedBy, ModifiedBy
            FROM Users
            WHERE RefreshToken = $token
            """;
        command.Parameters.AddWithValue("$token", tokenHash);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadUser(reader) : null;
    }

    public void Delete(int userId)
    {
        using var connection = _connections.Open();
        using (var emailLog = connection.CreateCommand())
        {
            emailLog.CommandText = "DELETE FROM EmailLog WHERE RelatedId = $id";
            emailLog.Parameters.AddWithValue("$id", userId);
            emailLog.ExecuteNonQuery();
        }

        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Users WHERE Id = $id";
        command.Parameters.AddWithValue("$id", userId);
        command.ExecuteNonQuery();
    }

    public bool HasOwner()
    {
        return CountOwners() > 0;
    }

    public int CountOwners()
    {
        using var connection = _connections.Open();
        return CountOwners(connection);
    }

    private static int CountOwners(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Users WHERE RoleId = $roleId";
        command.Parameters.AddWithValue("$roleId", RoleIds.Owner);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static int InsertUser(SqliteConnection connection, User user, string createdAt, string createdBy)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Users (
                FirstName, LastName, Email, Phone, PasswordHash, RoleId, Verified,
                VerificationToken, VerificationExpiry, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
            VALUES (
                $firstName, $lastName, $email, $phone, $passwordHash, $roleId, $verified,
                $token, $expiry, $createdAt, $modifiedAt, $createdBy, $createdBy);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$firstName", user.FirstName);
        command.Parameters.AddWithValue("$lastName", user.LastName);
        command.Parameters.AddWithValue("$email", user.Email);
        command.Parameters.AddWithValue("$phone", user.Phone);
        command.Parameters.AddWithValue("$passwordHash", user.PasswordHash);
        command.Parameters.AddWithValue("$roleId", user.RoleId);
        command.Parameters.AddWithValue("$verified", user.Verified ? 1 : 0);
        command.Parameters.AddWithValue("$token", (object?)user.VerificationToken ?? DBNull.Value);
        command.Parameters.AddWithValue("$expiry", (object?)user.VerificationExpiry ?? DBNull.Value);
        command.Parameters.AddWithValue("$createdAt", createdAt);
        command.Parameters.AddWithValue("$modifiedAt", createdAt);
        command.Parameters.AddWithValue("$createdBy", createdBy);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static User WithRole(User user, int roleId)
    {
        return new User
        {
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            Phone = user.Phone,
            PasswordHash = user.PasswordHash,
            RoleId = roleId,
            Verified = user.Verified,
            VerificationToken = user.VerificationToken,
            VerificationExpiry = user.VerificationExpiry
        };
    }

    private static void Execute(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static User ReadUser(SqliteDataReader reader)
    {
        return new User
        {
            Id = reader.GetInt32(0),
            FirstName = reader.GetString(1),
            LastName = reader.GetString(2),
            Email = reader.GetString(3),
            Phone = reader.GetString(4),
            PasswordHash = reader.GetString(5),
            RoleId = reader.GetInt32(6),
            Verified = reader.GetInt32(7) == 1,
            VerificationToken = reader.IsDBNull(8) ? null : reader.GetString(8),
            VerificationExpiry = reader.IsDBNull(9) ? null : reader.GetString(9),
            RefreshToken = reader.IsDBNull(10) ? null : reader.GetString(10),
            RefreshTokenExpiry = reader.IsDBNull(11) ? null : reader.GetString(11),
            ResetToken = reader.IsDBNull(12) ? null : reader.GetString(12),
            ResetExpiry = reader.IsDBNull(13) ? null : reader.GetString(13),
            CreatedBy = reader.GetString(14),
            ModifiedBy = reader.GetString(15)
        };
    }
}
