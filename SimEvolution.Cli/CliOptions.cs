using System.Globalization;
using SimEvolution.World;

namespace SimEvolution.Cli;

public enum ColorMode { Auto, Always, Never }

public sealed class CliOptions
{
    public const int DefaultSeed = 42;
    public const int DefaultTicks = 5000;
    public const int DefaultReportEvery = 100;
    public const int MaxPopulationLimit = 1_000_000;
    public const int MaxFoodLimit = 1_000_000;

    public int Seed { get; init; } = DefaultSeed;
    public int Ticks { get; init; } = DefaultTicks;
    public int ReportEvery { get; init; } = DefaultReportEvery;
    public int? Organisms { get; init; }
    public int? MaxOrganisms { get; init; }
    public int? Food { get; init; }
    public float? StartEnergy { get; init; }
    public float? MaxEnergy { get; init; }
    public float? EnergyPerFood { get; init; }
    public float? ReproduceThreshold { get; init; }
    public float? BaseCost { get; init; }
    public float? MoveCost { get; init; }
    public float? BrainCost { get; init; }
    public float? SignalCost { get; init; }
    public bool SignalsEnabled { get; init; } = true;
    public bool ParasitismEnabled { get; init; } = true;
    public float? ParasiteRange { get; init; }
    public float? ParasiteDrain { get; init; }
    public float? ParasiteEfficiency { get; init; }
    public string? CsvPath { get; init; }
    public string? SaveGenomePath { get; init; }
    public string? LoadGenomePath { get; init; }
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
        float? startEnergy = null;
        float? maxEnergy = null;
        float? energyPerFood = null;
        float? reproduceThreshold = null;
        float? baseCost = null;
        float? moveCost = null;
        float? brainCost = null;
        float? signalCost = null;
        bool signalsEnabled = true;
        bool parasitismEnabled = true;
        float? parasiteRange = null;
        float? parasiteDrain = null;
        float? parasiteEfficiency = null;
        string? csvPath = null;
        string? saveGenomePath = null;
        string? loadGenomePath = null;
        var color = ColorMode.Auto;
        bool showHelp = false;

        for (int i = 0; i < args.Length; i++)
        {
            string arg = args[i];
            string? inlineValue = null;
            int equals = arg.IndexOf('=');
            if (arg.StartsWith("--", StringComparison.Ordinal) && equals > 2)
            {
                inlineValue = arg[(equals + 1)..];
                arg = arg[..equals];
            }

            string Value() => inlineValue ?? NextValue(args, ref i);
            switch (arg)
            {
                case "-h":
                case "--help":
                    showHelp = true;
                    break;
                case "--seed":
                    seed = ParseInt(arg, Value());
                    break;
                case "--ticks":
                    ticks = ParseInt(arg, Value());
                    break;
                case "--report":
                    report = ParseInt(arg, Value());
                    break;
                case "--organisms":
                    organisms = ParseInt(arg, Value());
                    break;
                case "--max-organisms":
                    maxOrganisms = ParseInt(arg, Value());
                    break;
                case "--food":
                    food = ParseInt(arg, Value());
                    break;
                case "--start-energy":
                    startEnergy = ParseFloat(arg, Value());
                    break;
                case "--max-energy":
                    maxEnergy = ParseFloat(arg, Value());
                    break;
                case "--energy-per-food":
                    energyPerFood = ParseFloat(arg, Value());
                    break;
                case "--reproduce-threshold":
                    reproduceThreshold = ParseFloat(arg, Value());
                    break;
                case "--base-cost":
                    baseCost = ParseFloat(arg, Value());
                    break;
                case "--move-cost":
                    moveCost = ParseFloat(arg, Value());
                    break;
                case "--brain-cost":
                    brainCost = ParseFloat(arg, Value());
                    break;
                case "--signal-cost":
                    signalCost = ParseFloat(arg, Value());
                    break;
                case "--signals":
                    signalsEnabled = ParseOnOff(arg, Value());
                    break;
                case "--parasitism":
                    parasitismEnabled = ParseOnOff(arg, Value());
                    break;
                case "--parasite-range":
                    parasiteRange = ParseFloat(arg, Value());
                    break;
                case "--parasite-drain":
                    parasiteDrain = ParseFloat(arg, Value());
                    break;
                case "--parasite-efficiency":
                    parasiteEfficiency = ParseFloat(arg, Value());
                    break;
                case "--csv":
                    csvPath = Value();
                    break;
                case "--save-genome":
                    saveGenomePath = Value();
                    break;
                case "--load-genome":
                    loadGenomePath = Value();
                    break;
                case "--color":
                    color = ParseColor(Value());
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
        if (startEnergy is < 0)
            throw new ArgumentException("--start-energy must be zero or greater.");
        if (maxEnergy is <= 0)
            throw new ArgumentException("--max-energy must be greater than zero.");
        if (energyPerFood is < 0)
            throw new ArgumentException("--energy-per-food must be zero or greater.");
        if (reproduceThreshold is < 0)
            throw new ArgumentException("--reproduce-threshold must be zero or greater.");
        if (baseCost is < 0)
            throw new ArgumentException("--base-cost must be zero or greater.");
        if (moveCost is < 0)
            throw new ArgumentException("--move-cost must be zero or greater.");
        if (brainCost is < 0)
            throw new ArgumentException("--brain-cost must be zero or greater.");
        if (signalCost is < 0)
            throw new ArgumentException("--signal-cost must be zero or greater.");
        if (parasiteRange is <= 0)
            throw new ArgumentException("--parasite-range must be greater than zero.");
        if (parasiteDrain is < 0)
            throw new ArgumentException("--parasite-drain must be zero or greater.");
        if (parasiteEfficiency is < 0 or > 1)
            throw new ArgumentException("--parasite-efficiency must be between 0 and 1.");

        var defaults = new SimConfig();
        int effectiveMaxOrganisms = maxOrganisms ?? defaults.MaxOrganisms;
        int effectiveOrganisms = organisms ?? defaults.InitialOrganisms;
        int effectiveFood = food ?? defaults.FoodCount;
        float effectiveMaxEnergy = maxEnergy ?? defaults.MaxEnergy;
        float effectiveStartEnergy = startEnergy ?? defaults.StartEnergy;
        float effectiveThreshold = reproduceThreshold ?? defaults.ReproduceThreshold;

        if (effectiveMaxOrganisms > MaxPopulationLimit)
            throw new ArgumentException($"--max-organisms must be at most {MaxPopulationLimit}.");
        if (effectiveOrganisms > effectiveMaxOrganisms)
            throw new ArgumentException("--organisms must not exceed --max-organisms.");
        if (effectiveFood > MaxFoodLimit)
            throw new ArgumentException($"--food must be at most {MaxFoodLimit}.");
        if (effectiveStartEnergy > effectiveMaxEnergy)
            throw new ArgumentException("--start-energy must not exceed --max-energy.");
        if (effectiveThreshold > effectiveMaxEnergy)
            throw new ArgumentException("--reproduce-threshold must not exceed --max-energy.");

        return new CliOptions
        {
            Seed = seed,
            Ticks = ticks,
            ReportEvery = report,
            Organisms = organisms,
            MaxOrganisms = maxOrganisms,
            Food = food,
            StartEnergy = startEnergy,
            MaxEnergy = maxEnergy,
            EnergyPerFood = energyPerFood,
            ReproduceThreshold = reproduceThreshold,
            BaseCost = baseCost,
            MoveCost = moveCost,
            BrainCost = brainCost,
            SignalCost = signalCost,
            SignalsEnabled = signalsEnabled,
            ParasitismEnabled = parasitismEnabled,
            ParasiteRange = parasiteRange,
            ParasiteDrain = parasiteDrain,
            ParasiteEfficiency = parasiteEfficiency,
            CsvPath = csvPath,
            SaveGenomePath = saveGenomePath,
            LoadGenomePath = loadGenomePath,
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
            StartEnergy = StartEnergy ?? defaults.StartEnergy,
            MaxEnergy = MaxEnergy ?? defaults.MaxEnergy,
            EnergyPerFood = EnergyPerFood ?? defaults.EnergyPerFood,
            ReproduceThreshold = ReproduceThreshold ?? defaults.ReproduceThreshold,
            BaseCost = BaseCost ?? defaults.BaseCost,
            MoveCostPerUnit = MoveCost ?? defaults.MoveCostPerUnit,
            BrainCostPerUnit = BrainCost ?? defaults.BrainCostPerUnit,
            SignalCostPerUnit = SignalCost ?? defaults.SignalCostPerUnit,
            SignalsEnabled = SignalsEnabled,
            ParasitismEnabled = ParasitismEnabled,
            ParasiteRange = ParasiteRange ?? defaults.ParasiteRange,
            ParasiteDrainPerTick = ParasiteDrain ?? defaults.ParasiteDrainPerTick,
            ParasiteEfficiency = ParasiteEfficiency ?? defaults.ParasiteEfficiency,
        };
    }

    private static string NextValue(string[] args, ref int index)
    {
        if (index + 1 >= args.Length)
            throw new ArgumentException($"Missing value for {args[index]}.");
        string next = args[index + 1];
        if (next.StartsWith("--", StringComparison.Ordinal) || next == "-h")
            throw new ArgumentException($"Missing value for {args[index]}.");
        index++;
        return next;
    }

    private static int ParseInt(string name, string value)
    {
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result))
            throw new ArgumentException($"Invalid integer for {name}: '{value}'.");
        return result;
    }

    private static float ParseFloat(string name, string value)
    {
        if (!float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float result)
            || !float.IsFinite(result))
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

    private static bool ParseOnOff(string name, string value) => value.ToLowerInvariant() switch
    {
        "on" or "true" or "1" => true,
        "off" or "false" or "0" => false,
        _ => throw new ArgumentException($"Invalid value for {name}: '{value}'. Use on or off."),
    };
}
