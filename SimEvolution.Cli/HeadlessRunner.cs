using System.Diagnostics;
using System.Globalization;
using SimEvolution.Brain;
using SimEvolution.World;

namespace SimEvolution.Cli;

public sealed record CliReportRow(
    long Tick,
    Stats Stats,
    int Births,
    int Deaths,
    int StarvationDeaths,
    int ParasitismDeaths,
    int ParasitismAttacks,
    long FoodEaten,
    double ParasitizedEnergy);

public static class HeadlessRunner
{
    public static int Run(CliOptions options, TextWriter output, TextWriter error, bool useColor, bool? useErrorColor = null)
    {
        var style = new StyledWriter(output, useColor);
        var errorStyle = new StyledWriter(error, useErrorColor ?? useColor);
        var config = options.ToConfig();
        var sim = new Simulation(config, options.Seed);

        if (options.LoadGenomePath is not null)
        {
            try
            {
                var genome = GenomeIO.Load(options.LoadGenomePath);
                if (!sim.TryAddOrganism(genome))
                {
                    errorStyle.WriteLine(errorStyle.Red(
                        $"error: cannot add genome from '{options.LoadGenomePath}': population is full."));
                    return 1;
                }
            }
            catch (Exception ex) when (IsFileError(ex))
            {
                errorStyle.WriteLine(errorStyle.Red(
                    $"error: cannot load genome from '{options.LoadGenomePath}': {ex.Message}"));
                return 1;
            }
        }

        PrintBanner(output, style, options, config);
        var table = options.ReportEvery > 0 ? new ReportTable(output, style) : null;

        CsvRecorder? csv = null;
        if (options.CsvPath is not null)
        {
            try
            {
                csv = new CsvRecorder(options.CsvPath);
            }
            catch (Exception ex) when (IsFileError(ex))
            {
                errorStyle.WriteLine(errorStyle.Red($"error: cannot open CSV file '{options.CsvPath}': {ex.Message}"));
                return 1;
            }
        }

        int exitCode = 0;
        using (csv)
        {
            long lastEmittedTick = -1;
            void Emit(Stats stats)
            {
                lastEmittedTick = sim.Tick;
                var row = new CliReportRow(
                    sim.Tick, stats, sim.Births, sim.Deaths,
                    sim.StarvationDeaths, sim.ParasitismDeaths, sim.ParasitismAttacks,
                    sim.FoodEaten, sim.ParasitizedEnergy);
                table?.WriteRow(row);
                csv?.WriteRow(row);
            }

            if (table != null || csv != null)
                Emit(sim.GetStats());

            var stopwatch = Stopwatch.StartNew();
            long nextReport = options.ReportEvery > 0 ? options.ReportEvery : long.MaxValue;
            bool extinct = sim.Organisms.Count == 0;

            while (sim.Tick < options.Ticks && !extinct)
            {
                sim.Step();
                if (sim.Organisms.Count == 0)
                    extinct = true;

                if (options.ReportEvery > 0 && (sim.Tick >= nextReport || extinct))
                {
                    Emit(sim.GetStats());
                    nextReport += options.ReportEvery;
                }
            }

            stopwatch.Stop();

            if ((table != null || csv != null) && lastEmittedTick != sim.Tick)
                Emit(sim.GetStats());

            var stats = sim.GetStats();
            string? savedPath = null;
            if (options.SaveGenomePath is not null)
            {
                var best = sim.BestOrganism();
                if (best == null)
                {
                    output.WriteLine();
                    style.WriteLine(style.Yellow("Genome not saved: no living organisms."));
                }
                else
                {
                    try
                    {
                        GenomeIO.Save(best.Genome, options.SaveGenomePath);
                        savedPath = options.SaveGenomePath;
                    }
                    catch (Exception ex) when (IsFileError(ex))
                    {
                        errorStyle.WriteLine(errorStyle.Red($"error: cannot save genome to '{options.SaveGenomePath}': {ex.Message}"));
                        exitCode = 1;
                    }
                }
            }

            if (extinct)
            {
                output.WriteLine();
                style.WriteLine(style.BoldRed($"Extinction: population reached zero at tick {sim.Tick}."));
            }

            output.WriteLine();
            PrintSummary(output, style, sim, stats, stopwatch.Elapsed, options, savedPath);
        }

        return exitCode;
    }

    private static bool IsFileError(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or InvalidDataException;

    private static string FormatNumber(float value)
    {
        string text = value.ToString("0.######", CultureInfo.InvariantCulture);
        if (value != 0f && text is "0" or "-0")
            text = value.ToString("G6", CultureInfo.InvariantCulture);
        return text;
    }

    private static void PrintBanner(TextWriter output, StyledWriter style, CliOptions options, SimConfig config)
    {
        string report = options.ReportEvery == 0 ? "off" : $"every {options.ReportEvery}";
        string signalInfo = config.SignalsEnabled
            ? (config.SignalCostPerUnit > 0f
                ? $"on (cost {FormatNumber(config.SignalCostPerUnit)})"
                : "on")
            : "off";
        string parasiteInfo = config.ParasitismEnabled
            ? $"on (drain {FormatNumber(config.ParasiteDrainPerTick)}, range {FormatNumber(config.ParasiteRange)})"
            : "off";
        var lines = new List<string>
        {
            $"seed {options.Seed}  ·  ticks {options.Ticks}  ·  report {report}",
            $"organisms {config.InitialOrganisms}  ·  max pop {config.MaxOrganisms}  ·  food {config.FoodCount}  ·  brain cost {FormatNumber(config.BrainCostPerUnit)}",
            $"signals {signalInfo}  ·  parasitism {parasiteInfo}",
        };

        output.WriteLine();
        CliOutput.WriteBox(output, style, "SimEvolution — headless evolution run", lines);
        output.WriteLine();
    }

    private static void PrintSummary(TextWriter output, StyledWriter style, Simulation sim, Stats stats,
        TimeSpan elapsed, CliOptions options, string? savedGenomePath)
    {
        string seconds = elapsed.TotalSeconds < 1
            ? $"{elapsed.TotalMilliseconds.ToString("F1", CultureInfo.InvariantCulture)} ms"
            : $"{elapsed.TotalSeconds.ToString("F2", CultureInfo.InvariantCulture)} s";
        string throughput = elapsed.TotalSeconds > 0.001
            ? (sim.Tick / elapsed.TotalSeconds).ToString("F0", CultureInfo.InvariantCulture)
            : "n/a";

        var left = new[]
        {
            $"Ticks run: {sim.Tick}",
            $"Births: {sim.Births}",
            $"Elapsed: {seconds}",
            $"Throughput: {throughput} ticks/s",
            $"Avg energy: {stats.AvgEnergy.ToString("F1", CultureInfo.InvariantCulture)}",
            $"Avg age: {stats.AvgAge.ToString("F1", CultureInfo.InvariantCulture)}",
            $"Avg hidden nodes: {stats.AvgHiddenNodes.ToString("F1", CultureInfo.InvariantCulture)}",
            $"Max generation: {stats.MaxGeneration}",
            $"Food eaten: {sim.FoodEaten}",
            $"Parasitism attacks: {sim.ParasitismAttacks}",
            $"Parasitism deaths: {sim.ParasitismDeaths}",
            $"Starvation deaths: {sim.StarvationDeaths}",
        };
        var right = new[]
        {
            $"Population: {stats.Population}",
            $"Deaths: {sim.Deaths}",
            "",
            "",
            $"Avg brain size: {stats.AvgComplexity.ToString("F1", CultureInfo.InvariantCulture)}",
            $"Avg generation: {stats.AvgGeneration.ToString("F1", CultureInfo.InvariantCulture)}",
            $"Avg connections: {stats.AvgConnections.ToString("F1", CultureInfo.InvariantCulture)}",
            $"Signal std dev: {stats.SignalStdDev.ToString("F2", CultureInfo.InvariantCulture)}",
            $"Avg |signal|: {stats.AvgAbsSignal.ToString("F2", CultureInfo.InvariantCulture)}",
            $"Avg nearest dist: {stats.AvgNearestDistance.ToString("F1", CultureInfo.InvariantCulture)}",
            $"Parasitized energy: {sim.ParasitizedEnergy.ToString("F1", CultureInfo.InvariantCulture)}",
            sim.Organisms.Count == 0 ? "Extinct: yes" : "Extinct: no",
        };

        int leftWidth = left.Max(l => l.Length) + 4;
        var lines = new List<string>(left.Length + 2);
        for (int i = 0; i < left.Length; i++)
            lines.Add((left[i].PadRight(leftWidth) + right[i]).TrimEnd());

        if (savedGenomePath != null)
            lines.Add($"Genome saved: {savedGenomePath}");
        if (options.CsvPath != null)
            lines.Add($"CSV written: {options.CsvPath}");

        CliOutput.WriteBox(output, style, "Final summary", lines, minInnerWidth: 64);
    }

    private sealed class ReportTable
    {
        private static readonly (string Title, int Width)[] Columns =
        {
            ("tick", 10),
            ("pop", 10),
            ("births", 10),
            ("deaths", 10),
            ("energy", 12),
            ("brain", 10),
            ("age", 10),
            ("signal", 8),
            ("gen", 10),
        };

        private readonly StyledWriter _style;
        private int? _lastPopulation;

        public ReportTable(TextWriter output, StyledWriter style)
        {
            _style = style;
            string header = string.Join("  ", Columns.Select(c => PadLeft(c.Title, c.Width)));
            output.WriteLine(_style.BoldCyan(header));
            string separator = string.Join("  ", Columns.Select(c => new string('─', c.Width)));
            output.WriteLine(_style.Gray(separator));
        }

        public void WriteRow(CliReportRow row)
        {
            string[] cells =
            {
                row.Tick.ToString(CultureInfo.InvariantCulture),
                row.Stats.Population.ToString(CultureInfo.InvariantCulture),
                row.Births.ToString(CultureInfo.InvariantCulture),
                row.Deaths.ToString(CultureInfo.InvariantCulture),
                row.Stats.AvgEnergy.ToString("F1", CultureInfo.InvariantCulture),
                row.Stats.AvgComplexity.ToString("F1", CultureInfo.InvariantCulture),
                row.Stats.AvgAge.ToString("F0", CultureInfo.InvariantCulture),
                row.Stats.AvgAbsSignal.ToString("F2", CultureInfo.InvariantCulture),
                row.Stats.MaxGeneration.ToString(CultureInfo.InvariantCulture),
            };

            var padded = new string[Columns.Length];
            for (int i = 0; i < Columns.Length; i++)
                padded[i] = PadLeft(cells[i], Columns[i].Width);

            int population = row.Stats.Population;
            if (_lastPopulation is int previous)
            {
                if (population > previous)
                    padded[1] = _style.Green(padded[1]);
                else if (population < previous)
                    padded[1] = _style.Red(padded[1]);
                else
                    padded[1] = _style.Gray(padded[1]);
            }

            padded[2] = _style.Green(padded[2]);
            padded[3] = _style.Red(padded[3]);
            padded[4] = _style.Yellow(padded[4]);
            padded[6] = _style.Cyan(padded[6]);
            padded[7] = _style.Magenta(padded[7]);

            _style.WriteLine(string.Join("  ", padded));
            _lastPopulation = population;
        }

        private static string PadLeft(string text, int width) => text.PadLeft(width);
    }

    private sealed class CsvRecorder : IDisposable
    {
        private readonly StreamWriter _writer;

        public CsvRecorder(string path)
        {
            string? directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            _writer = new StreamWriter(path) { AutoFlush = true };
            _writer.WriteLine("tick,population,births,deaths,starvationDeaths,parasitismDeaths,parasitismAttacks,parasitizedEnergy,foodEaten,avgEnergy,avgComplexity,avgHiddenNodes,avgConnections,avgAge,avgGeneration,maxGeneration,avgAbsSignal,signalStdDev,avgNearestDistance");
        }

        public void WriteRow(CliReportRow row)
        {
            _writer.WriteLine(FormattableString.Invariant(
                $"{row.Tick},{row.Stats.Population},{row.Births},{row.Deaths},{row.StarvationDeaths},{row.ParasitismDeaths},{row.ParasitismAttacks},{row.ParasitizedEnergy:F3},{row.FoodEaten},{row.Stats.AvgEnergy:F3},{row.Stats.AvgComplexity:F3},{row.Stats.AvgHiddenNodes:F3},{row.Stats.AvgConnections:F3},{row.Stats.AvgAge:F2},{row.Stats.AvgGeneration:F2},{row.Stats.MaxGeneration},{row.Stats.AvgAbsSignal:F4},{row.Stats.SignalStdDev:F4},{row.Stats.AvgNearestDistance:F2}"));
        }

        public void Dispose() => _writer.Dispose();
    }
}
