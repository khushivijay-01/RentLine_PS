using RentLine.Controllers;
using RentLine.Extensions;
using RentLine.Helpers;

try
{
    var initializer = DatabaseStartup.CreateInitializer();
    initializer.CreateTables();
    return RentLineController.Run(args);
}
catch (Exception)
{
    Console.WriteLine("The database could not be prepared.");
    return ExitCode.Refused;
}
