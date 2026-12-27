using System.Globalization;
using SimEvolution.World;

namespace SimEvolution.Cli;

public enum ColorMode { Auto, Always, Never }

public sealed class CliOptions
{
    public const int DefaultSeed = 42;
    public const int DefaultTicks = 5000;
    public const int DefaultReportEvery = 100;

    public int Seed { get; init; } = DefaultSeed;
    public int Ticks { get; init; } = DefaultTicks;
    public int ReportEvery { get; init; } = DefaultReportEvery;
    public int? Organisms { get; init; }
    public int? MaxOrganisms { get; init; }
    public int? Food { get; init; }
    public float? BrainCost { get; init; }
    public string? CsvPath { get; init; }
    public string? SaveGenomePath { get; init; }
    public ColorMode Color { get; init; } = ColorMode.Auto;
    public bool ShowHelp { get; init; }

    public static CliOptions Parse(string[] args)
    {
        int seed = DefaultSeed;
        int ticks = DefaultTicks;
        int report = DefaultReportEvery;
        int? organisms = null;
        int? maxOrganisms = null;
        int? food = null;
        float? brainCost = null;
        string? csvPath = null;
        string? saveGenomePath = null;
        var color = ColorMode.Auto;
        bool showHelp = false;

        for (int i = 0; i < args.Length; i++)
        {
            string arg = args[i];
            switch (arg)
            {
                case "-h":
                case "--help":
                    showHelp = true;
                    break;
                case "--seed":
                    seed = ParseInt(arg, NextValue(args, ref i));
                    break;
                case "--ticks":
                    ticks = ParseInt(arg, NextValue(args, ref i));
                    break;
                case "--report":
                    report = ParseInt(arg, NextValue(args, ref i));
                    break;
                case "--organisms":
                    organisms = ParseInt(arg, NextValue(args, ref i));
                    break;
                case "--max-organisms":
                    maxOrganisms = ParseInt(arg, NextValue(args, ref i));
                    break;
                case "--food":
                    food = ParseInt(arg, NextValue(args, ref i));
                    break;
                case "--brain-cost":
                    brainCost = ParseFloat(arg, NextValue(args, ref i));
                    break;
                case "--csv":
                    csvPath = NextValue(args, ref i);
                    break;
                case "--save-genome":
                    saveGenomePath = NextValue(args, ref i);
                    break;
                case "--color":
                    color = ParseColor(NextValue(args, ref i));
                    break;
                default:
                    throw new ArgumentException($"Unknown option: {arg}");
            }
        }

        if (ticks < 0)
            throw new ArgumentException("--ticks must be zero or greater.");
        if (report < 0)
            throw new ArgumentException("--report must be zero or greater.");
        if (organisms is < 0)
            throw new ArgumentException("--organisms must be zero or greater.");
        if (maxOrganisms is <= 0)
            throw new ArgumentException("--max-organisms must be greater than zero.");
        if (food is < 0)
            throw new ArgumentException("--food must be zero or greater.");
        if (brainCost is < 0)
            throw new ArgumentException("--brain-cost must be zero or greater.");

        return new CliOptions
        {
            Seed = seed,
            Ticks = ticks,
            ReportEvery = report,
            Organisms = organisms,
            MaxOrganisms = maxOrganisms,
            Food = food,
            BrainCost = brainCost,
            CsvPath = csvPath,
            SaveGenomePath = saveGenomePath,
            Color = color,
            ShowHelp = showHelp,
        };
    }

    public SimConfig ToConfig()
    {
        var defaults = new SimConfig();
        return new SimConfig
        {
            InitialOrganisms = Organisms ?? defaults.InitialOrganisms,
            MaxOrganisms = MaxOrganisms ?? defaults.MaxOrganisms,
            FoodCount = Food ?? defaults.FoodCount,
            BrainCostPerUnit = BrainCost ?? defaults.BrainCostPerUnit,
        };
    }

    private static string NextValue(string[] args, ref int index)
    {
        if (index + 1 >= args.Length)
            throw new ArgumentException($"Missing value for {args[index]}.");
        return args[++index];
    }

    private static int ParseInt(string name, string value)
    {
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result))
            throw new ArgumentException($"Invalid integer for {name}: '{value}'.");
        return result;
    }

    private static float ParseFloat(string name, string value)
    {
        if (!float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float result))
            throw new ArgumentException($"Invalid number for {name}: '{value}'.");
        return result;
    }

    private static ColorMode ParseColor(string value) => value.ToLowerInvariant() switch
    {
        "auto" => ColorMode.Auto,
        "always" => ColorMode.Always,
        "never" => ColorMode.Never,
        _ => throw new ArgumentException($"Invalid --color value: '{value}'. Use auto, always or never."),
    };
}
