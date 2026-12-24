using RentLine.Controllers;
using RentLine.EmailTemplates;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Repositories;
using RentLine.Services;
using RentLine.Services.Interfaces;

namespace RentLine.Extensions;

public sealed class AppServices
{
    public SqliteConnectionFactory Connections { get; }
    public RentLineController Controller { get; }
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

    private AppServices(
        SqliteConnectionFactory connections,
        RentLineController controller,
        IAuthService auth,
        IUserService users,
        IRoleService roles,
        IInviteService invites,
        IBuildingService building,
        IBuildingStaffService buildingStaff,
        IBuildingOverviewService buildingOverview,
        IOccupancyService occupancy,
        ILedgerService ledger,
        IComplaintService complaints,
        IRepairService repairs,
        IGateService gate,
        IVisitorLogService visitors,
        IEmailLogService emailLogService,
        IDueReminderService dueReminders)
    {
        Connections = connections;
        Controller = controller;
        Auth = auth;
        Users = users;
        Roles = roles;
        Invites = invites;
        Building = building;
        BuildingStaff = buildingStaff;
        BuildingOverview = buildingOverview;
        Occupancy = occupancy;
        Ledger = ledger;
        Complaints = complaints;
        Repairs = repairs;
        Gate = gate;
        Visitors = visitors;
        EmailLog = emailLogService;
        DueReminders = dueReminders;
    }

    public static AppServices Create(AppPaths paths, ICurrentUser? currentUser = null)
    {
        var connections = new SqliteConnectionFactory(paths.DatabasePath);
        var users = new UserRepository(connections);
        var roles = new RoleRepository(connections);
        var emailLog = new EmailLogRepository(connections);
        var smtpDirectory = Path.GetDirectoryName(paths.DatabasePath) ?? AppContext.BaseDirectory;
        var smtpSettings = SmtpSettings.Load(smtpDirectory);
        var emailSender = new ConfiguredEmailSender(
            new SmtpEmailSender(smtpSettings),
            new FileEmailSender(paths.OutboxPath),
            smtpSettings);
        var sessions = new SessionStore(paths.SessionPath);
        var clock = new SystemClock();
        var auth = new AuthService(
            users,
            new AuthNoticeSender(emailSender, emailLog, clock),
            new PasswordHasher(),
            new VerificationTokenFactory(),
            sessions,
            new SignupValidator(),
            new JwtTokenFactory(JwtSecret.Load(Path.GetDirectoryName(paths.DatabasePath) ?? AppContext.BaseDirectory)),
            currentUser ?? new SessionCurrentUser(sessions),
            clock);
        var notices = new NoticeSender(emailSender, emailLog, clock);
        var dispatch = new NoticeDispatch(notices, users, new BuildingRepository(connections), new BuildingStaffRepository(connections));
        var userService = new UserService(
            users,
            roles,
            auth,
            new RoleChangeRule(),
            new UserListRule(),
            new UserReadRule(),
            new UserUpdateRule(),
            new UserDeleteRule(),
            new ProfileValidator(),
            dispatch,
            clock);
        var roleService = new RoleService(roles, userService, auth);
        var buildingService = new BuildingService(
            new BuildingRepository(connections), auth, new BuildingOwnerRule(), new BuildingValidator(), new BuildingFlatQuery(), dispatch, clock);
        var buildingStaffService = new BuildingStaffService(
            new BuildingRepository(connections), new BuildingStaffRepository(connections), users, auth, new BuildingOwnerRule(), dispatch, clock);
        var buildingOverviewService = new BuildingOverviewService(
            new BuildingRepository(connections), new BuildingStaffRepository(connections), users, auth);
        var stayRepository = new StayRepository(connections);
        var ledgerRepository = new LedgerRepository(connections);
        var auditLog = new AuditLogRepository(connections);
        var occupancyService = new OccupancyService(
            new OccupancyRepository(connections),
            new BuildingRepository(connections),
            new BuildingStaffRepository(connections),
            users,
            auth,
            new BuildingOwnerRule(),
            new OccupancyViewRule(),
            new OccupancyApplyRule(),
            new OccupancyValidator(),
            stayRepository,
            ledgerRepository,
            new ComplaintRepository(connections),
            new DamagePosting(),
            auditLog,
            dispatch,
            clock);
        var ledgerService = new LedgerService(
            ledgerRepository,
            stayRepository,
            new BuildingRepository(connections),
            new BuildingStaffRepository(connections),
            users,
            auth,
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
            clock);
        var complaintService = new ComplaintService(
            new ComplaintRepository(connections),
            new RepairRepository(connections),
            stayRepository,
            new BuildingRepository(connections),
            new BuildingStaffRepository(connections),
            users,
            auth,
            new CurrentTenantRule(),
            new DuplicateComplaintRule(),
            new ComplaintCloseRule(),
            notices,
            dispatch,
            clock);
        var repairService = new RepairService(
            new RepairRepository(connections),
            stayRepository,
            new BuildingRepository(connections),
            new BuildingStaffRepository(connections),
            auth,
            auditLog,
            dispatch,
            clock);
        var gateService = new GateService(
            new GateRepository(connections),
            stayRepository,
            new RepairRepository(connections),
            new BuildingRepository(connections),
            new BuildingStaffRepository(connections),
            auth,
            new CurrentTenantRule(),
            new GuestCheckInRule(),
            new WorkerCheckInRule(),
            new GateApprovalDateRule(),
            new GateCheckInOnceRule(),
            new GateCheckOutRule(),
            dispatch,
            clock);
        var visitorLogService = new VisitorLogService(
            new VisitorLogRepository(connections),
            new BuildingRepository(connections),
            new BuildingStaffRepository(connections),
            auth,
            dispatch,
            clock);
        var dueReminderService = new DueReminderService(
            new BuildingRepository(connections),
            stayRepository,
            ledgerRepository,
            users,
            new BuildingStaffRepository(connections),
            emailLog,
            new OldestOpenChargeAllocation(),
            dispatch,
            clock);
        var inviteService = new InviteService(
            users,
            roles,
            auth,
            emailLog,
            emailSender,
            new PasswordHasher(),
            new VerificationTokenFactory(),
            new InviteValidator(),
            new InviteRule(),
            clock);
        var commands = new CommandReader();
        var textPrompt = new TextPrompt();
        var passwordPrompt = new PasswordPrompt();
        var roleMenu = new RoleMenuController(auth, userService, inviteService, textPrompt);
        var interactive = new InteractiveAppController(auth, userService, roleMenu, textPrompt, passwordPrompt, paths.OutboxPath);
        var controller = new RentLineController(
            interactive,
            new SignupController(auth, commands, textPrompt, passwordPrompt),
            new VerifyController(auth, commands, textPrompt),
            new LoginController(auth, commands, textPrompt, passwordPrompt),
            new LogoutController(auth),
            new RoleController(userService, commands, textPrompt),
            new UserController(userService, commands, textPrompt));
        var emailLogService = new EmailLogService(emailLog, auth, new BuildingOwnerRule());
        return new AppServices(connections, controller, auth, userService, roleService, inviteService, buildingService, buildingStaffService, buildingOverviewService, occupancyService, ledgerService, complaintService, repairService, gateService, visitorLogService, emailLogService, dueReminderService);
    }
}
