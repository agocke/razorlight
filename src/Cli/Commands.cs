namespace RazorLight.Cli;

public static class Commands
{
    public static int Compile(string[] args)
    {
        var opts = ParseCompileOptions(args);
        if (opts is null) return 3;

        if (opts.ShowHelp)
        {
            ShowCompileHelp();
            return 0;
        }

        if (opts.Input is null)
        {
            Console.Error.WriteLine("Error: No input specified");
            return 3;
        }

        if (!Path.Exists(opts.Input))
        {
            Console.Error.WriteLine($"Error: '{opts.Input}' not found");
            return 2;
        }

        var isDir = Directory.Exists(opts.Input);
        var files = isDir
            ? Directory.GetFiles(opts.Input, "*.rlt", opts.Recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly)
            : new[] { opts.Input };

        if (files.Length == 0)
        {
            Console.Error.WriteLine("No .rlt files found");
            return 2;
        }

        var errors = 0;
        foreach (var file in files)
        {
            var result = CompileFile(file, opts);
            if (!result) errors++;
        }

        if (errors > 0)
        {
            Console.Error.WriteLine($"{errors} file(s) failed to compile");
            return 1;
        }

        if (opts.Verbose)
            Console.WriteLine($"Compiled {files.Length} file(s)");

        return 0;
    }

    public static int Check(string[] args)
    {
        var opts = ParseCheckOptions(args);
        if (opts is null) return 3;

        if (opts.ShowHelp)
        {
            ShowCheckHelp();
            return 0;
        }

        if (opts.Input is null)
        {
            Console.Error.WriteLine("Error: No input specified");
            return 3;
        }

        if (!Path.Exists(opts.Input))
        {
            Console.Error.WriteLine($"Error: '{opts.Input}' not found");
            return 2;
        }

        var isDir = Directory.Exists(opts.Input);
        var files = isDir
            ? Directory.GetFiles(opts.Input, "*.rlt", opts.Recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly)
            : new[] { opts.Input };

        if (files.Length == 0)
        {
            Console.Error.WriteLine("No .rlt files found");
            return 2;
        }

        var errors = 0;
        foreach (var file in files)
        {
            var result = CheckFile(file, opts.Verbose);
            if (!result) errors++;
        }

        if (errors > 0)
        {
            Console.Error.WriteLine($"{errors} file(s) have errors");
            return 1;
        }

        Console.WriteLine($"✓ {files.Length} file(s) OK");
        return 0;
    }

    public static int Watch(string[] args)
    {
        var opts = ParseCompileOptions(args);
        if (opts is null) return 3;

        if (opts.ShowHelp)
        {
            ShowWatchHelp();
            return 0;
        }

        if (opts.Input is null)
        {
            Console.Error.WriteLine("Error: No input directory specified");
            return 3;
        }

        if (!Directory.Exists(opts.Input))
        {
            Console.Error.WriteLine($"Error: Directory '{opts.Input}' not found");
            return 2;
        }

        Console.WriteLine($"Watching {opts.Input} for changes... (Ctrl+C to stop)");

        // Initial compile
        var files = Directory.GetFiles(opts.Input, "*.rlt", SearchOption.AllDirectories);
        foreach (var file in files)
            CompileFile(file, opts);

        using var watcher = new FileSystemWatcher(opts.Input, "*.rlt")
        {
            IncludeSubdirectories = true,
            EnableRaisingEvents = true
        };

        watcher.Changed += (_, e) => OnFileChanged(e.FullPath, opts);
        watcher.Created += (_, e) => OnFileChanged(e.FullPath, opts);

        // Wait forever
        var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
        };

        try
        {
            Task.Delay(Timeout.Infinite, cts.Token).Wait();
        }
        catch (AggregateException)
        {
            // Cancelled
        }

        Console.WriteLine("\nStopped watching");
        return 0;
    }

    public static int Init(string[] args)
    {
        var output = ".";
        var showHelp = false;

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "-o" or "--output":
                    if (i + 1 < args.Length) output = args[++i];
                    break;
                case "-h" or "--help":
                    showHelp = true;
                    break;
            }
        }

        if (showHelp)
        {
            Console.WriteLine("""
                Usage: razorlight init [options]

                Create sample template and model files.

                Options:
                  -o, --output <path>    Output directory (default: current)
                  -h, --help             Show this help
                """);
            return 0;
        }

        var templatesDir = Path.Combine(output, "Templates");
        var modelsDir = Path.Combine(output, "Models");

        Directory.CreateDirectory(templatesDir);
        Directory.CreateDirectory(modelsDir);

        var templatePath = Path.Combine(templatesDir, "Sample.rlt");
        var modelPath = Path.Combine(modelsDir, "SampleModel.cs");

        File.WriteAllText(templatePath, """
            @model SampleModel

            <h1>Hello @Name!</h1>

            @(if ShowDetails)
              <p>Welcome to RazorLight templates.</p>
              
              @(if Items.Count > 0)
                <ul>
                @(foreach item in Items)
                  <li>@item</li>
                @(end)
                </ul>
              @(end)
            @(end)
            """);

        File.WriteAllText(modelPath, """
            namespace Models;

            public record SampleModel(
                string Name,
                bool ShowDetails,
                List<string> Items
            );
            """);

        Console.WriteLine($"Created {templatePath}");
        Console.WriteLine($"Created {modelPath}");
        return 0;
    }

    private static bool CompileFile(string file, CompileOptions opts)
    {
        try
        {
            var source = File.ReadAllText(file);
            var template = Parser.Parse(source);

            var className = Path.GetFileNameWithoutExtension(file);
            var code = Emitter.Emit(template, className, opts.Namespace);

            var outputPath = GetOutputPath(file, opts);
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
            File.WriteAllText(outputPath, code);

            if (opts.Verbose)
                Console.WriteLine($"  {file} -> {outputPath}");

            return true;
        }
        catch (ParseException ex)
        {
            Console.Error.WriteLine($"{file}:{ex.Line}:{ex.Column}: {ex.Message}");
            return false;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"{file}: {ex.Message}");
            return false;
        }
    }

    private static bool CheckFile(string file, bool verbose)
    {
        try
        {
            var source = File.ReadAllText(file);
            var template = Parser.Parse(source);

            if (verbose)
            {
                Console.WriteLine($"{file}:");
                Console.WriteLine($"  Model: {template.ModelType ?? "(none)"}");
                Console.WriteLine($"  Nodes: {template.Body.Count}");
            }

            return true;
        }
        catch (ParseException ex)
        {
            Console.Error.WriteLine($"{file}:{ex.Line}:{ex.Column}: {ex.Message}");
            return false;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"{file}: {ex.Message}");
            return false;
        }
    }

    private static void OnFileChanged(string file, CompileOptions opts)
    {
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {Path.GetFileName(file)} changed");
        CompileFile(file, opts);
    }

    private static string GetOutputPath(string inputFile, CompileOptions opts)
    {
        var baseName = Path.GetFileNameWithoutExtension(inputFile) + ".g.cs";

        if (opts.Output is null)
            return Path.Combine(Path.GetDirectoryName(inputFile)!, baseName);

        if (Directory.Exists(opts.Output) || opts.Output.EndsWith('/') || opts.Output.EndsWith('\\'))
            return Path.Combine(opts.Output, baseName);

        return opts.Output;
    }

    private static CompileOptions? ParseCompileOptions(string[] args)
    {
        var opts = new CompileOptions();

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "-o" or "--output":
                    if (i + 1 < args.Length) opts.Output = args[++i];
                    break;
                case "-n" or "--namespace":
                    if (i + 1 < args.Length) opts.Namespace = args[++i];
                    break;
                case "-r" or "--recursive":
                    opts.Recursive = true;
                    break;
                case "--no-recursive":
                    opts.Recursive = false;
                    break;
                case "-v" or "--verbose":
                    opts.Verbose = true;
                    break;
                case "-h" or "--help":
                    opts.ShowHelp = true;
                    break;
                default:
                    if (args[i].StartsWith('-'))
                    {
                        Console.Error.WriteLine($"Unknown option: {args[i]}");
                        return null;
                    }
                    opts.Input = args[i];
                    break;
            }
        }

        return opts;
    }

    private static CheckOptions? ParseCheckOptions(string[] args)
    {
        var opts = new CheckOptions();

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "-r" or "--recursive":
                    opts.Recursive = true;
                    break;
                case "--no-recursive":
                    opts.Recursive = false;
                    break;
                case "-v" or "--verbose":
                    opts.Verbose = true;
                    break;
                case "-h" or "--help":
                    opts.ShowHelp = true;
                    break;
                default:
                    if (args[i].StartsWith('-'))
                    {
                        Console.Error.WriteLine($"Unknown option: {args[i]}");
                        return null;
                    }
                    opts.Input = args[i];
                    break;
            }
        }

        return opts;
    }

    private static void ShowCompileHelp()
    {
        Console.WriteLine("""
            Usage: razorlight compile <input> [options]

            Compile templates to C# source files.

            Arguments:
              <input>    Template file or directory

            Options:
              -o, --output <path>       Output file or directory
              -n, --namespace <name>    Namespace (default: Templates)
              -r, --recursive           Process subdirectories (default)
              --no-recursive            Don't process subdirectories
              -v, --verbose             Verbose output
              -h, --help                Show this help

            Examples:
              razorlight compile Page.rlt -o Page.cs
              razorlight compile Templates/ -o Generated/ -n MyApp.Views
            """);
    }

    private static void ShowCheckHelp()
    {
        Console.WriteLine("""
            Usage: razorlight check <input> [options]

            Validate templates without generating code.

            Arguments:
              <input>    Template file or directory

            Options:
              -r, --recursive    Process subdirectories (default)
              --no-recursive     Don't process subdirectories
              -v, --verbose      Show parsed structure
              -h, --help         Show this help

            Examples:
              razorlight check Templates/
              razorlight check Templates/Welcome.rlt -v
            """);
    }

    private static void ShowWatchHelp()
    {
        Console.WriteLine("""
            Usage: razorlight watch <input> [options]

            Watch for changes and recompile automatically.

            Arguments:
              <input>    Template directory

            Options:
              -o, --output <path>       Output directory
              -n, --namespace <name>    Namespace (default: Templates)
              -h, --help                Show this help

            Example:
              razorlight watch Templates/ -o Generated/
            """);
    }

    private record CompileOptions
    {
        public string? Input { get; set; }
        public string? Output { get; set; }
        public string Namespace { get; set; } = "Templates";
        public bool Recursive { get; set; } = true;
        public bool Verbose { get; set; }
        public bool ShowHelp { get; set; }
    }

    private record CheckOptions
    {
        public string? Input { get; set; }
        public bool Recursive { get; set; } = true;
        public bool Verbose { get; set; }
        public bool ShowHelp { get; set; }
    }
}
