using RentLine.Entities;

namespace RentLine.Repositories;

public interface IUserRepository
{
    User? GetByEmail(string email);
    User? GetById(int id);
    IReadOnlyList<User> GetAll();
    int Insert(User user, string createdAt, string createdBy);
    (int UserId, int RoleId) InsertSignup(User user, string createdAt, string createdBy);
    void UpdateProfile(int userId, string firstName, string lastName, string phone, string modifiedAt, string modifiedBy);
    void SaveVerification(int userId, string token, string expiry, string modifiedAt, string modifiedBy);
    void MarkVerified(int userId, string modifiedAt, string modifiedBy);
    void UpdateRole(int userId, int roleId, string modifiedAt, string modifiedBy);
    void SaveRefreshToken(int userId, string tokenHash, string expiry, string modifiedAt, string modifiedBy);
    void ClearRefreshToken(int userId, string modifiedAt, string modifiedBy);
    void SaveResetToken(int userId, string tokenHash, string expiry, string modifiedAt, string modifiedBy);
    void UpdatePassword(int userId, string passwordHash, string modifiedAt, string modifiedBy);
    User? GetByRefreshToken(string tokenHash);
    bool HasOwner();
    int CountOwners();
    void Delete(int userId);
}
