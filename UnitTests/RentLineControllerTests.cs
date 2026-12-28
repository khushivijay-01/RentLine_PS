using Microsoft.Data.Sqlite;
using RentLine.Extensions;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Repositories;

namespace UnitTests;

[TestClass]
public sealed class RentLineControllerTests
{
    [TestMethod]
    public void Run_UnknownCommand_PrintsUnknownAndReturnsInvalidInput()
    {
        var directory = Path.Combine(Path.GetTempPath(), "rentline-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var originalOutput = Console.Out;
        using var writer = new StringWriter();
        Console.SetOut(writer);

        try
        {
            var paths = AppPaths.FromDirectory(directory);
            var app = AppServices.Create(paths);
            new DatabaseInitializer(app.Connections).CreateTables();

            var exitCode = app.Controller.Run(["not-a-command"]);

            Assert.AreEqual(ExitCode.InvalidInput, exitCode);
            StringAssert.Contains(writer.ToString(), "Unknown command: not-a-command");
        }
        finally
        {
            Console.SetOut(originalOutput);
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }
}
