using RentLine.Extensions;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Repositories;

try
{
    var paths = AppPaths.FromDirectory(AppContext.BaseDirectory);
    if (args.Length > 0 && string.Equals(args[0], "swagger", StringComparison.OrdinalIgnoreCase))
    {
        SwaggerHost.Run(paths);
        return 0;
    }

    var app = AppServices.Create(paths);
    new DatabaseInitializer(app.Connections).CreateTables();
    app.DueReminders.SendDueReminders();
    return app.Controller.Run(args);
}
catch (Exception)
{
    Console.WriteLine("The command could not be finished.");
    return ExitCode.Refused;
}
