using RentLine.Helpers;

namespace RentLine.Controllers;

public static class RentLineController
{
    public static int Run(string[] args)
    {
        if (args.Length == 0)
        {
            PrintUsage();
            return ExitCode.InvalidInput;
        }

        Console.WriteLine($"Unknown command: {args[0]}");
        return ExitCode.InvalidInput;
    }

    private static void PrintUsage()
    {
        Console.WriteLine("Usage: rentline <command>");
        Console.WriteLine("Example: rentline login --email asha@example.com");
    }
}
