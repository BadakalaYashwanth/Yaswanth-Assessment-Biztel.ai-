using CommandLine;

namespace OrderProcessor.Generator;

public class Options
{
    [Option('o', "output", Required = false, HelpText = "Output directory for generated files.", Default = "./IncomingOrders")]
    public string OutputDirectory { get; set; } = "./IncomingOrders";

    [Option('c', "count", Required = false, HelpText = "Number of files to generate.", Default = 10)]
    public int Count { get; set; }

    [Option('d', "delay", Required = false, HelpText = "Delay between file generation in milliseconds.", Default = 500)]
    public int DelayMs { get; set; }

    [Option("invalid", Required = false, HelpText = "Generate invalid orders (missing name, negative amount).", Default = false)]
    public bool GenerateInvalid { get; set; }

    [Option("corrupt", Required = false, HelpText = "Generate corrupted JSON files.", Default = false)]
    public bool GenerateCorrupt { get; set; }
    
    [Option("lock", Required = false, HelpText = "Simulate file locking for N milliseconds after creation.", Default = 0)]
    public int LockDurationMs { get; set; }
}
