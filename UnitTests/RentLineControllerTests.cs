using RentLine.Controllers;
using RentLine.Helpers;

namespace UnitTests;

[TestClass]
public sealed class RentLineControllerTests
{
    [TestMethod]
    public void Run_NoCommand_PrintsUsageAndReturnsInvalidInput()
    {
        var originalOutput = Console.Out;
        using var writer = new StringWriter();
        Console.SetOut(writer);

        try
        {
            var exitCode = RentLineController.Run([]);

            Assert.AreEqual(ExitCode.InvalidInput, exitCode);
            StringAssert.Contains(writer.ToString(), "Usage: rentline <command>");
        }
        finally
        {
            Console.SetOut(originalOutput);
        }
    }
}
