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
    public IBuildingOverviewService BuildingOverview { get; }
    public IOccupancyService Occupancy { get; }
    public ILedgerService Ledger { get; }
    public IComplaintService Complaints { get; }
    public IRepairService Repairs { get; }
    public IGateService Gate { get; }
    public IVisitorLogService Visitors { get; }
    public IEmailLogService EmailLog { get; }
    public IDueReminderService DueReminders { get; }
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
        var notices = new NoticeSender(Email, new EmailLogRepository(connections), Clock);
        var dispatch = new NoticeDispatch(notices, UserRepository, new BuildingRepository(connections), new BuildingStaffRepository(connections));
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
            dispatch,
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
            dispatch,
            Clock);
        BuildingStaff = new BuildingStaffService(
            new BuildingRepository(connections),
            new BuildingStaffRepository(connections),
            UserRepository,
            Auth,
            new BuildingOwnerRule(),
            dispatch,
            Clock);
        BuildingOverview = new BuildingOverviewService(
            new BuildingRepository(connections),
            new BuildingStaffRepository(connections),
            UserRepository,
            Auth);
        var stays = new StayRepository(connections);
        var ledgerRepository = new LedgerRepository(connections);
        var auditLog = new AuditLogRepository(connections);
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
            stays,
            ledgerRepository,
            new ComplaintRepository(connections),
            new DamagePosting(),
            auditLog,
            dispatch,
            Clock);
        Ledger = new LedgerService(
            ledgerRepository,
            stays,
            new BuildingRepository(connections),
            new BuildingStaffRepository(connections),
            UserRepository,
            Auth,
            new GuardAmountRule(),
            new StayAccessRule(),
            new LedgerValidator(),
            new OldestOpenChargeAllocation(),
            new BuildingLateFeeRule(),
            new RentRunPosting(),
            new PaymentPosting(),
            new AdjustmentPosting(),
            new DepositPosting(),
            new LateFeePosting(),
            new DepositAppliedPosting(),
            notices,
            dispatch,
            auditLog,
            Clock);
        Complaints = new ComplaintService(
            new ComplaintRepository(connections),
            new RepairRepository(connections),
            stays,
            new BuildingRepository(connections),
            new BuildingStaffRepository(connections),
            UserRepository,
            Auth,
            new CurrentTenantRule(),
            new DuplicateComplaintRule(),
            new ComplaintCloseRule(),
            notices,
            dispatch,
            Clock);
        Repairs = new RepairService(
            new RepairRepository(connections),
            stays,
            new BuildingRepository(connections),
            new BuildingStaffRepository(connections),
            Auth,
            auditLog,
            dispatch,
            Clock);
        Gate = new GateService(
            new GateRepository(connections),
            stays,
            new RepairRepository(connections),
            new BuildingRepository(connections),
            new BuildingStaffRepository(connections),
            Auth,
            new CurrentTenantRule(),
            new GuestCheckInRule(),
            new WorkerCheckInRule(),
            new GateApprovalDateRule(),
            new GateCheckInOnceRule(),
            new GateCheckOutRule(),
            dispatch,
            Clock);
        Visitors = new VisitorLogService(
            new VisitorLogRepository(connections),
            new BuildingRepository(connections),
            new BuildingStaffRepository(connections),
            Auth,
            dispatch,
            Clock);
        DueReminders = new DueReminderService(
            new BuildingRepository(connections),
            stays,
            ledgerRepository,
            UserRepository,
            new BuildingStaffRepository(connections),
            new EmailLogRepository(connections),
            new OldestOpenChargeAllocation(),
            dispatch,
            Clock);
        EmailLog = new EmailLogService(new EmailLogRepository(connections), Auth, new BuildingOwnerRule());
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
