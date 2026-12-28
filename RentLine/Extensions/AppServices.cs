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
    public IOccupancyService Occupancy { get; }

    private AppServices(
        SqliteConnectionFactory connections,
        RentLineController controller,
        IAuthService auth,
        IUserService users,
        IRoleService roles,
        IInviteService invites,
        IBuildingService building,
        IBuildingStaffService buildingStaff,
        IOccupancyService occupancy)
    {
        Connections = connections;
        Controller = controller;
        Auth = auth;
        Users = users;
        Roles = roles;
        Invites = invites;
        Building = building;
        BuildingStaff = buildingStaff;
        Occupancy = occupancy;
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
            clock);
        var roleService = new RoleService(roles, userService, auth);
        var buildingService = new BuildingService(
            new BuildingRepository(connections), auth, new BuildingOwnerRule(), new BuildingValidator(), new BuildingFlatQuery(), clock);
        var buildingStaffService = new BuildingStaffService(
            new BuildingRepository(connections), new BuildingStaffRepository(connections), users, auth, new BuildingOwnerRule(), clock);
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
        return new AppServices(connections, controller, auth, userService, roleService, inviteService, buildingService, buildingStaffService, occupancyService);
    }
}
