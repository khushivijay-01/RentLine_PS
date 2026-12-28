using RentLine.Helpers;
using RentLine.Models;
using RentLine.Repositories;
using RentLine.Services;
using RentLine.Services.Interfaces;

namespace UnitTests;

public sealed class AuthFixture : IDisposable
{
    public string DirectoryPath { get; }
    public IAuthService Auth { get; }
    public IUserService Users { get; }
    public IRoleService Roles { get; }
    public IInviteService Invites { get; }
    public IBuildingService Building { get; }
    public IBuildingStaffService BuildingStaff { get; }
    public IOccupancyService Occupancy { get; }
    public FakeEmailSender Email { get; }
    public FakeClock Clock { get; }
    public IUserRepository UserRepository { get; }
    private readonly SessionStore _sessions;

    public AuthFixture()
    {
        DirectoryPath = Path.Combine(Path.GetTempPath(), "rentline-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(DirectoryPath);
        var paths = AppPaths.FromDirectory(DirectoryPath);
        var connections = new SqliteConnectionFactory(paths.DatabasePath);
        new DatabaseInitializer(connections).CreateTables();
        UserRepository = new UserRepository(connections);
        Email = new FakeEmailSender();
        Clock = new FakeClock();
        _sessions = new SessionStore(paths.SessionPath);
        var sessions = _sessions;
        Auth = new AuthService(
            UserRepository,
            new AuthNoticeSender(Email, new EmailLogRepository(connections), Clock),
            new PasswordHasher(),
            new VerificationTokenFactory(),
            sessions,
            new SignupValidator(),
            new JwtTokenFactory("unit-test-jwt-secret-at-least-32-characters"),
            new SessionCurrentUser(sessions),
            Clock);
        var roleRepository = new RoleRepository(connections);
        Users = new UserService(
            UserRepository,
            roleRepository,
            Auth,
            new RoleChangeRule(),
            new UserListRule(),
            new UserReadRule(),
            new UserUpdateRule(),
            new UserDeleteRule(),
            new ProfileValidator(),
            Clock);
        Roles = new RoleService(roleRepository, Users, Auth);
        Invites = new InviteService(
            UserRepository,
            roleRepository,
            Auth,
            new EmailLogRepository(connections),
            Email,
            new PasswordHasher(),
            new VerificationTokenFactory(),
            new InviteValidator(),
            new InviteRule(),
            Clock);
        Building = new BuildingService(
            new BuildingRepository(connections),
            Auth,
            new BuildingOwnerRule(),
            new BuildingValidator(),
            new BuildingFlatQuery(),
            Clock);
        BuildingStaff = new BuildingStaffService(
            new BuildingRepository(connections),
            new BuildingStaffRepository(connections),
            UserRepository,
            Auth,
            new BuildingOwnerRule(),
            Clock);
        Occupancy = new OccupancyService(
            new OccupancyRepository(connections),
            new BuildingRepository(connections),
            new BuildingStaffRepository(connections),
            UserRepository,
            Auth,
            new BuildingOwnerRule(),
            new OccupancyViewRule(),
            new OccupancyApplyRule(),
            new OccupancyValidator(),
            Clock);
    }

    public SignupRequest OwnerSignup() =>
        new()
        {
            FirstName = "Riya",
            LastName = "Shah",
            Email = "owner@example.com",
            Phone = "9876543210",
            Password = "Pass1!abcdef"
        };

    public SignupRequest TenantSignup() =>
        new()
        {
            FirstName = "Asha",
            LastName = "Menon",
            Email = "asha@example.com",
            Phone = "9123456780",
            Password = "Pass1!abcdef"
        };

    public void SignupAndVerify(SignupRequest request)
    {
        Auth.Signup(request);
        Auth.Verify(request.Email, Email.LastToken());
    }

    public void Become(string email)
    {
        var user = UserRepository.GetByEmail(email)!;
        _sessions.Save(new UserSession
        {
            UserId = user.Id,
            Email = user.Email,
            Role = RoleNames.NameOf(user.RoleId)
        });
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        if (Directory.Exists(DirectoryPath))
        {
            Directory.Delete(DirectoryPath, recursive: true);
        }
    }
}
