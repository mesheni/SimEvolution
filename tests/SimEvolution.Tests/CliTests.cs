using SimEvolution.Brain;
using SimEvolution.Cli;
using Xunit;

namespace SimEvolution.Tests;

public class CliTests
{
    [Fact]
    public void Parse_Defaults()
    {
        var options = CliOptions.Parse(Array.Empty<string>());

        Assert.Equal(CliOptions.DefaultSeed, options.Seed);
        Assert.Equal(CliOptions.DefaultTicks, options.Ticks);
        Assert.Equal(CliOptions.DefaultReportEvery, options.ReportEvery);
        Assert.Equal(ColorMode.Auto, options.Color);
        Assert.False(options.ShowHelp);
        Assert.Null(options.Organisms);
        Assert.True(options.SignalsEnabled);
        Assert.True(options.ParasitismEnabled);
        Assert.Null(options.StartEnergy);
        Assert.Null(options.ParasiteDrain);
        Assert.Null(options.LoadGenomePath);
    }

    [Fact]
    public void Parse_Overrides()
    {
        var options = CliOptions.Parse(new[]
        {
            "--seed", "7",
            "--ticks", "250",
            "--report", "0",
            "--organisms", "12",
            "--max-organisms", "30",
            "--food", "40",
            "--start-energy", "90",
            "--max-energy", "180",
            "--energy-per-food", "50",
            "--reproduce-threshold", "140",
            "--base-cost", "0.06",
            "--move-cost", "0.04",
            "--brain-cost", "0.02",
            "--signal-cost", "0.01",
            "--signals", "off",
            "--parasitism", "off",
            "--parasite-range", "20",
            "--parasite-drain", "0.5",
            "--parasite-efficiency", "0.5",
            "--csv", "out.csv",
            "--save-genome", "best.json",
            "--color", "never",
        });

        Assert.Equal(7, options.Seed);
        Assert.Equal(250, options.Ticks);
        Assert.Equal(0, options.ReportEvery);
        Assert.Equal(12, options.Organisms);
        Assert.Equal(30, options.MaxOrganisms);
        Assert.Equal(40, options.Food);
        Assert.Equal(90f, options.StartEnergy);
        Assert.Equal(180f, options.MaxEnergy);
        Assert.Equal(50f, options.EnergyPerFood);
        Assert.Equal(140f, options.ReproduceThreshold);
        Assert.Equal(0.06f, options.BaseCost);
        Assert.Equal(0.04f, options.MoveCost);
        Assert.Equal(0.02f, options.BrainCost);
        Assert.Equal(0.01f, options.SignalCost);
        Assert.False(options.SignalsEnabled);
        Assert.False(options.ParasitismEnabled);
        Assert.Equal(20f, options.ParasiteRange);
        Assert.Equal(0.5f, options.ParasiteDrain);
        Assert.Equal(0.5f, options.ParasiteEfficiency);
        Assert.Equal("out.csv", options.CsvPath);
        Assert.Equal("best.json", options.SaveGenomePath);
        Assert.Equal(ColorMode.Never, options.Color);
    }

    [Fact]
    public void Parse_Help_SetsFlag()
    {
        Assert.True(CliOptions.Parse(new[] { "--help" }).ShowHelp);
    }

    [Fact]
    public void Parse_UnknownOption_Throws()
    {
        Assert.Throws<ArgumentException>(() => CliOptions.Parse(new[] { "--wat" }));
    }

    [Fact]
    public void Parse_MissingValue_Throws()
    {
        Assert.Throws<ArgumentException>(() => CliOptions.Parse(new[] { "--seed" }));
    }

    [Fact]
    public void Parse_NegativeTicks_Throws()
    {
        Assert.Throws<ArgumentException>(() => CliOptions.Parse(new[] { "--ticks", "-1" }));
    }

    [Fact]
    public void Parse_InvalidColor_Throws()
    {
        Assert.Throws<ArgumentException>(() => CliOptions.Parse(new[] { "--color", "sometimes" }));
    }

    [Fact]
    public void Parse_InvalidParasiteEfficiency_Throws()
    {
        Assert.Throws<ArgumentException>(() => CliOptions.Parse(new[] { "--parasite-efficiency", "1.5" }));
    }

    [Theory]
    [InlineData("--max-energy", "NaN")]
    [InlineData("--max-energy", "Infinity")]
    [InlineData("--parasite-range", "Infinity")]
    [InlineData("--parasite-range", "NaN")]
    [InlineData("--parasite-efficiency", "NaN")]
    [InlineData("--start-energy", "1e40")]
    [InlineData("--energy-per-food", "-Infinity")]
    public void Parse_NonFiniteFloat_Throws(string option, string value)
    {
        Assert.Throws<ArgumentException>(() => CliOptions.Parse(new[] { option, value }));
    }

    [Theory]
    [InlineData("--organisms", "20", "--max-organisms", "10")]
    [InlineData("--organisms", "500")]
    [InlineData("--max-organisms", "1000001")]
    public void Parse_InvalidPopulationRelationship_Throws(params string[] extra)
    {
        Assert.Throws<ArgumentException>(() => CliOptions.Parse(extra));
    }

    [Fact]
    public void Parse_StartEnergyAboveMaxEnergy_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            CliOptions.Parse(new[] { "--start-energy", "300", "--max-energy", "200" }));
    }

    [Fact]
    public void Parse_ReproduceThresholdAboveMaxEnergy_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            CliOptions.Parse(new[] { "--reproduce-threshold", "300", "--max-energy", "200" }));
    }

    [Fact]
    public void Parse_EffectiveMaxEnergyBelowDefaultStartOrThreshold_Throws()
    {
        Assert.Throws<ArgumentException>(() => CliOptions.Parse(new[] { "--max-energy", "80" }));
        Assert.Throws<ArgumentException>(() => CliOptions.Parse(new[] { "--max-energy", "120" }));
    }

    [Fact]
    public void Parse_FoodAboveLimit_Throws()
    {
        Assert.Throws<ArgumentException>(() => CliOptions.Parse(new[] { "--food", "1000001" }));
    }

    [Fact]
    public void Parse_SupportsEqualsSyntaxAndLoadGenome()
    {
        var options = CliOptions.Parse(new[]
        {
            "--seed=7", "--ticks=25", "--report=0", "--signals=off", "--color=never",
            "--load-genome=genome.json",
        });

        Assert.Equal(7, options.Seed);
        Assert.Equal(25, options.Ticks);
        Assert.Equal(0, options.ReportEvery);
        Assert.False(options.SignalsEnabled);
        Assert.Equal(ColorMode.Never, options.Color);
        Assert.Equal("genome.json", options.LoadGenomePath);
    }

    [Fact]
    public void Parse_DoesNotConsumeNextOptionAsValue()
    {
        var ex = Assert.Throws<ArgumentException>(() => CliOptions.Parse(new[] { "--seed", "--ticks", "10" }));
        Assert.Contains("Missing value for --seed", ex.Message);
    }

    [Fact]
    public void Run_ProducesFormattedTableAndSummary()
    {
        var options = CliOptions.Parse(new[]
        {
            "--seed", "1", "--ticks", "30", "--report", "10",
            "--organisms", "20", "--food", "40", "--color", "never",
        });
        var output = new StringWriter();
        var error = new StringWriter();

        int code = HeadlessRunner.Run(options, output, error, useColor: false);

        Assert.Equal(0, code);
        string text = output.ToString();
        Assert.Contains("SimEvolution", text);
        Assert.Contains("seed 1", text);
        Assert.Contains(text.Split('\n'), l => l.Contains("tick") && l.Contains("pop")
            && l.Contains("births") && l.Contains("deaths"));
        Assert.Contains("Final summary", text);
        Assert.Contains("Ticks run: 30", text);
        Assert.Contains("signals on", text);
        Assert.Contains("Avg hidden nodes:", text);
        Assert.Contains("Parasitism attacks:", text);
        Assert.DoesNotContain("\u001b[", text);
        Assert.Equal("", error.ToString());
    }

    [Fact]
    public void Run_ReflectsDisabledFeaturesInBanner()
    {
        var options = CliOptions.Parse(new[]
        {
            "--seed", "1", "--ticks", "0", "--report", "0",
            "--signals", "off", "--parasitism", "off", "--color", "never",
        });
        var output = new StringWriter();
        var error = new StringWriter();

        int code = HeadlessRunner.Run(options, output, error, useColor: false);

        Assert.Equal(0, code);
        string text = output.ToString();
        Assert.Contains("signals off", text);
        Assert.Contains("parasitism off", text);
    }

    [Fact]
    public void Run_WithColor_EmitsAnsiCodes()
    {
        var options = CliOptions.Parse(new[] { "--seed", "1", "--ticks", "0", "--report", "0" });
        var output = new StringWriter();
        var error = new StringWriter();

        int code = HeadlessRunner.Run(options, output, error, useColor: true);

        Assert.Equal(0, code);
        Assert.Contains("\u001b[", output.ToString());
    }

    [Fact]
    public void Run_StopsEarlyOnExtinction()
    {
        var options = CliOptions.Parse(new[]
        {
            "--seed", "1", "--ticks", "5000", "--report", "1000",
            "--organisms", "1", "--food", "0", "--max-organisms", "10", "--color", "never",
        });
        var output = new StringWriter();
        var error = new StringWriter();

        int code = HeadlessRunner.Run(options, output, error, useColor: false);

        Assert.Equal(0, code);
        string text = output.ToString();
        Assert.Contains("Extinction: population reached zero at tick", text);
        Assert.Contains("Extinct: yes", text);
        Assert.DoesNotContain("Ticks run: 5000", text);
    }

    [Fact]
    public void Run_WritesCsvAndGenome()
    {
        string csvPath = Path.Combine(Path.GetTempPath(), $"sim-evo-{Guid.NewGuid():N}.csv");
        string genomePath = Path.ChangeExtension(csvPath, ".json");
        try
        {
            var options = CliOptions.Parse(new[]
            {
                "--seed", "1", "--ticks", "30", "--report", "10",
                "--organisms", "20", "--food", "40",
                "--csv", csvPath, "--save-genome", genomePath, "--color", "never",
            });
            var output = new StringWriter();
            var error = new StringWriter();

            int code = HeadlessRunner.Run(options, output, error, useColor: false);

            Assert.Equal(0, code);
            Assert.True(File.Exists(csvPath));
            Assert.True(File.Exists(genomePath));
            string[] lines = File.ReadAllLines(csvPath);
            Assert.True(lines.Length >= 4);
            Assert.StartsWith("tick,population,births,deaths,", lines[0]);
            Assert.Contains("parasitismAttacks", lines[0]);
            Assert.Contains("avgHiddenNodes", lines[0]);
            Assert.Contains("avgAbsSignal", lines[0]);
            Assert.DoesNotContain(",avgSignal,", lines[0]);

            var genome = GenomeIO.Load(genomePath);
            Assert.NotEmpty(genome.Nodes);
            Assert.Contains("Genome saved:", output.ToString());
            Assert.Contains("CSV written:", output.ToString());
            Assert.Equal("", error.ToString());
        }
        finally
        {
            if (File.Exists(csvPath)) File.Delete(csvPath);
            if (File.Exists(genomePath)) File.Delete(genomePath);
        }
    }

    [Fact]
    public void Run_SmallNonZeroBannerValuesArePreserved()
    {
        var options = CliOptions.Parse(new[]
        {
            "--seed", "1", "--ticks", "0", "--report", "0", "--brain-cost", "0.00001", "--color", "never",
        });
        var output = new StringWriter();
        var error = new StringWriter();

        int code = HeadlessRunner.Run(options, output, error, useColor: false);

        Assert.Equal(0, code);
        Assert.Contains("brain cost 0.00001", output.ToString());
    }

    [Fact]
    public void Run_ZeroPopulation_IsExtinctAtTickZero()
    {
        var options = CliOptions.Parse(new[]
        {
            "--seed", "1", "--ticks", "10", "--report", "0", "--organisms", "0",
            "--max-organisms", "10", "--food", "0", "--color", "never",
        });
        var output = new StringWriter();
        var error = new StringWriter();

        int code = HeadlessRunner.Run(options, output, error, useColor: false);

        Assert.Equal(0, code);
        string text = output.ToString();
        Assert.Contains("Extinction: population reached zero at tick 0.", text);
        Assert.Contains("Ticks run: 0", text);
    }

    [Fact]
    public void Run_InvalidCsvPath_ReturnsIoErrorInsteadOfThrowing()
    {
        var options = CliOptions.Parse(new[]
        {
            "--seed", "1", "--ticks", "0", "--report", "0", "--csv", "", "--color", "never",
        });
        var output = new StringWriter();
        var error = new StringWriter();

        int code = HeadlessRunner.Run(options, output, error, useColor: false);

        Assert.Equal(1, code);
        Assert.Contains("cannot open CSV file", error.ToString());
    }

    [Fact]
    public void Run_InvalidSaveGenomePath_ReturnsIoErrorAndStillPrintsSummary()
    {
        var options = CliOptions.Parse(new[]
        {
            "--seed", "1", "--ticks", "0", "--report", "0", "--save-genome", "", "--color", "never",
        });
        var output = new StringWriter();
        var error = new StringWriter();

        int code = HeadlessRunner.Run(options, output, error, useColor: false);

        Assert.Equal(1, code);
        Assert.Contains("cannot save genome", error.ToString());
        Assert.Contains("Final summary", output.ToString());
    }

    [Fact]
    public void Run_LoadGenome_AddsOrganism()
    {
        string genomePath = Path.Combine(Path.GetTempPath(), $"sim-evo-{Guid.NewGuid():N}.json");
        try
        {
            GenomeIO.Save(Genome.CreateMinimal(new Random(1)), genomePath);
            var options = CliOptions.Parse(new[]
            {
                "--seed", "1", "--ticks", "0", "--report", "0", "--organisms", "0",
                "--max-organisms", "10", "--food", "0", "--load-genome", genomePath, "--color", "never",
            });
            var output = new StringWriter();
            var error = new StringWriter();

            int code = HeadlessRunner.Run(options, output, error, useColor: false);

            Assert.Equal(0, code);
            Assert.Contains("Population: 1", output.ToString());
            Assert.Equal("", error.ToString());
        }
        finally
        {
            if (File.Exists(genomePath)) File.Delete(genomePath);
        }
    }

    [Fact]
    public void Run_LoadGenomeInvalidJson_ReturnsIoError()
    {
        string genomePath = Path.Combine(Path.GetTempPath(), $"sim-evo-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(genomePath, "{ not json");
            var options = CliOptions.Parse(new[]
            {
                "--seed", "1", "--ticks", "0", "--report", "0", "--organisms", "0",
                "--max-organisms", "10", "--food", "0", "--load-genome", genomePath, "--color", "never",
            });
            var output = new StringWriter();
            var error = new StringWriter();

            int code = HeadlessRunner.Run(options, output, error, useColor: false);

            Assert.Equal(1, code);
            Assert.Contains("cannot load genome", error.ToString());
        }
        finally
        {
            if (File.Exists(genomePath)) File.Delete(genomePath);
        }
    }
}
