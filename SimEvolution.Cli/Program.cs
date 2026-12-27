using SimEvolution.Cli;

try
{
    var options = CliOptions.Parse(args);
    bool useColor = ResolveColor(options.Color);

    if (options.ShowHelp)
    {
        CliOutput.WriteHelp(Console.Out, new StyledWriter(Console.Out, useColor));
        return 0;
    }

    return HeadlessRunner.Run(options, Console.Out, Console.Error, useColor);
}
catch (ArgumentException ex)
{
    Console.Error.WriteLine($"error: {ex.Message}");
    Console.Error.WriteLine("Run with --help for usage.");
    return 2;
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"error: {ex.Message}");
    return 1;
}

static bool ResolveColor(ColorMode mode)
{
    if (mode == ColorMode.Always)
        return true;
    if (mode == ColorMode.Never)
        return false;

    return !Console.IsOutputRedirected
        && Environment.GetEnvironmentVariable("NO_COLOR") is null
        && !string.Equals(Environment.GetEnvironmentVariable("TERM"), "dumb", StringComparison.OrdinalIgnoreCase);
}
