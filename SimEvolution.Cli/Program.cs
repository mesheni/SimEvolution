using System.Text;
using SimEvolution.Cli;

try
{
    Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
}
catch (Exception ex) when (ex is IOException or System.Security.SecurityException or PlatformNotSupportedException)
{
}

CliOptions options;
try
{
    options = CliOptions.Parse(args);
}
catch (ArgumentException ex)
{
    Console.Error.WriteLine($"error: {ex.Message}");
    Console.Error.WriteLine("Run with --help for usage.");
    return 2;
}

bool useColor = ResolveColor(options.Color, Console.IsOutputRedirected);
bool useErrorColor = ResolveColor(options.Color, Console.IsErrorRedirected);

if (options.ShowHelp)
{
    CliOutput.WriteHelp(Console.Out, new StyledWriter(Console.Out, useColor));
    return 0;
}

try
{
    return HeadlessRunner.Run(options, Console.Out, Console.Error, useColor, useErrorColor);
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
{
    Console.Error.WriteLine($"error: {ex.Message}");
    return 1;
}

static bool ResolveColor(ColorMode mode, bool isRedirected)
{
    if (mode == ColorMode.Always)
        return true;
    if (mode == ColorMode.Never)
        return false;

    return !isRedirected
        && Environment.GetEnvironmentVariable("NO_COLOR") is null
        && !string.Equals(Environment.GetEnvironmentVariable("TERM"), "dumb", StringComparison.OrdinalIgnoreCase);
}
