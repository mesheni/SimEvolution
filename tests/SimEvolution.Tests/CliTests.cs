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
            "--brain-cost", "0.02",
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
        Assert.Equal(0.02f, options.BrainCost);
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
        Assert.Contains("tick", text);
        Assert.Contains("Final summary", text);
        Assert.Contains("Ticks run: 30", text);
        Assert.DoesNotContain("\u001b[", text);
        Assert.Equal("", error.ToString());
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
}
