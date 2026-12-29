namespace SimEvolution.Cli;

public static class CliOutput
{
    public static void WriteHelp(TextWriter output, StyledWriter style)
    {
        output.WriteLine();
        output.WriteLine(style.BoldCyan("  SimEvolution — headless evolution simulator"));
        output.WriteLine();
        output.WriteLine(style.Bold("  Usage:"));
        output.WriteLine("    sim-evolution-cli [options]");
        output.WriteLine();
        output.WriteLine(style.Bold("  Options:"));

        WriteOption(output, style, "--seed <int>", "RNG seed (default: 42)");
        WriteOption(output, style, "--ticks <int>", "Number of ticks to simulate (default: 5000)");
        WriteOption(output, style, "--report <int>", "Stats interval; 0 = off (default: 100)");
        WriteOption(output, style, "--organisms <int>", "Initial population (default: 80)");
        WriteOption(output, style, "--max-organisms <int>", "Population cap (default: 400)");
        WriteOption(output, style, "--food <int>", "Initial food count (default: 150)");
        WriteOption(output, style, "--start-energy <float>", "Initial organism energy (default: 100)");
        WriteOption(output, style, "--max-energy <float>", "Energy cap per organism (default: 200)");
        WriteOption(output, style, "--energy-per-food <float>", "Energy gained per food (default: 60)");
        WriteOption(output, style, "--reproduce-threshold <float>", "Energy needed to reproduce (default: 150)");
        WriteOption(output, style, "--base-cost <float>", "Base metabolism per tick (default: 0.05)");
        WriteOption(output, style, "--move-cost <float>", "Movement cost per speed unit (default: 0.03)");
        WriteOption(output, style, "--brain-cost <float>", "Brain cost per complexity (default: 0.004)");
        WriteOption(output, style, "--signal-cost <float>", "Cost per |signal| per tick (default: 0)");
        WriteOption(output, style, "--signals <on|off>", "Enable organism signaling (default: on)");
        WriteOption(output, style, "--parasitism <on|off>", "Enable parasitism (default: on)");
        WriteOption(output, style, "--parasite-range <float>", "Contact range for parasitism (default: 16)");
        WriteOption(output, style, "--parasite-drain <float>", "Max energy drained per tick (default: 0.3)");
        WriteOption(output, style, "--parasite-efficiency <float>", "Parasite gain fraction 0..1 (default: 0.75)");
        WriteOption(output, style, "--csv <path>", "Write periodic statistics to a CSV file");
        WriteOption(output, style, "--save-genome <path>", "Save the best organism's genome as JSON");
        WriteOption(output, style, "--load-genome <path>", "Load a genome from JSON and add it at startup");
        WriteOption(output, style, "--color <mode>", "auto, always or never (default: auto)");
        WriteOption(output, style, "-h, --help", "Show this help");

        output.WriteLine();
        output.WriteLine(style.Bold("  Examples:"));
        output.WriteLine(style.Gray("    sim-evolution-cli --seed 7 --ticks 20000 --report 500"));
        output.WriteLine(style.Gray("    sim-evolution-cli --food 40 --max-organisms 1000 --ticks 20000"));
        output.WriteLine(style.Gray("    sim-evolution-cli --signal-cost 0.01 --parasitism off --csv run.csv"));
        output.WriteLine(style.Gray("    sim-evolution-cli --ticks 100000 --report 0 --save-genome best.json"));
        output.WriteLine();
    }

    public static void WriteBox(TextWriter output, StyledWriter style, string title,
        IReadOnlyList<string> lines, int minInnerWidth = 0)
    {
        int contentWidth = lines.Count == 0 ? 0 : lines.Max(l => l.Length);
        int inner = Math.Max(Math.Max(contentWidth, title.Length + 1), minInnerWidth);
        int dashes = inner - title.Length - 1;

        output.WriteLine(style.Gray("╭─ ") + style.BoldCyan(title) + style.Gray(" " + new string('─', dashes) + "╮"));
        foreach (string line in lines)
            output.WriteLine(style.Gray("│ ") + line.PadRight(inner) + style.Gray(" │"));
        output.WriteLine(style.Gray("╰" + new string('─', inner + 2) + "╯"));
    }

    private static void WriteOption(TextWriter output, StyledWriter style, string option, string description)
    {
        output.WriteLine("  " + style.Cyan(option.PadRight(32)) + " " + description);
    }
}
