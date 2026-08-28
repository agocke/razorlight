namespace RazorLight.Cli;

public static class Program
{
    public static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            ShowHelp();
            return 0;
        }

        var command = args[0].ToLowerInvariant();
        var cmdArgs = args.Skip(1).ToArray();

        return command switch
        {
            "compile" => Commands.Compile(cmdArgs),
            "check" => Commands.Check(cmdArgs),
            "watch" => Commands.Watch(cmdArgs),
            "init" => Commands.Init(cmdArgs),
            "help" or "--help" or "-h" => ShowHelp(),
            "version" or "--version" or "-v" => ShowVersion(),
            _ => UnknownCommand(command)
        };
    }

    private static int ShowHelp()
    {
        Console.WriteLine("""
            RazorLight - Template compiler for C#

            Usage: razorlight <command> [options]

            Commands:
              compile <input>    Compile templates to C# source files
              check <input>      Validate templates without generating code
              watch <input>      Watch for changes and recompile
              init               Create sample template and model

            Options:
              -h, --help         Show this help
              -v, --version      Show version

            Examples:
              razorlight compile Templates/ -o Generated/
              razorlight check Templates/
              razorlight watch Templates/ -o Generated/

            Run 'razorlight <command> --help' for command-specific options.
            """);
        return 0;
    }

    private static int ShowVersion()
    {
        Console.WriteLine("razorlight 0.1.0");
        return 0;
    }

    private static int UnknownCommand(string command)
    {
        Console.Error.WriteLine($"Unknown command: {command}");
        Console.Error.WriteLine("Run 'razorlight --help' for usage.");
        return 3;
    }
}
