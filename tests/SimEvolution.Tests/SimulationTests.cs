using System.Numerics;
using SimEvolution.Brain;
using SimEvolution.World;
using Xunit;

namespace SimEvolution.Tests;

public class SimulationTests
{
    [Fact]
    public void Run_SameSeed_ProducesSameState()
    {
        var a = new Simulation(new SimConfig(), 123);
        var b = new Simulation(new SimConfig(), 123);

        for (int i = 0; i < 500; i++)
        {
            a.Step();
            b.Step();
        }

        Assert.Equal(a.Organisms.Count, b.Organisms.Count);
        Assert.Equal(a.Births, b.Births);
        Assert.Equal(a.Deaths, b.Deaths);
        for (int i = 0; i < a.Organisms.Count; i++)
        {
            var x = a.Organisms[i];
            var y = b.Organisms[i];
            Assert.Equal(x.Position, y.Position);
            Assert.Equal(x.Heading, y.Heading);
            Assert.Equal(x.Energy, y.Energy);
            Assert.Equal(x.Generation, y.Generation);
            Assert.Equal(x.Genome.Nodes, y.Genome.Nodes);
            Assert.Equal(x.Genome.Connections.Count, y.Genome.Connections.Count);
            for (int c = 0; c < x.Genome.Connections.Count; c++)
            {
                Assert.Equal(x.Genome.Connections[c].From, y.Genome.Connections[c].From);
                Assert.Equal(x.Genome.Connections[c].To, y.Genome.Connections[c].To);
                Assert.Equal(x.Genome.Connections[c].Weight, y.Genome.Connections[c].Weight);
                Assert.Equal(x.Genome.Connections[c].Enabled, y.Genome.Connections[c].Enabled);
            }
        }
    }

    [Fact]
    public void Run_StaysWithinPopulationLimit()
    {
        var config = new SimConfig();
        var sim = new Simulation(config, 5);

        for (int i = 0; i < 1000; i++)
        {
            sim.Step();
            Assert.True(sim.Organisms.Count <= config.MaxOrganisms);
        }
    }

    [Fact]
    public void GetStats_EmptyWorld_ReturnsZeros()
    {
        var sim = new Simulation(new SimConfig { InitialOrganisms = 0 }, 1);

        var stats = sim.GetStats();

        Assert.Equal(new Stats(0, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0), stats);
    }

    [Fact]
    public void GetStats_ReportsBrainBreakdownFromConstructedPopulation()
    {
        var sim = new Simulation(new SimConfig { InitialOrganisms = 0, FoodCount = 0 }, 3);
        var complex = CleanGenome();
        complex.Nodes.Add(new NodeGene(1000, NodeType.Hidden));
        complex.Connections.Add(new ConnectionGene(0, 1000, 0.5));
        complex.Connections.Add(new ConnectionGene(1000, Genome.OutputId(0), 0.5));
        complex.Connections.Add(new ConnectionGene(1, Genome.OutputId(1), 0.5));
        complex.Connections.Add(new ConnectionGene(2, Genome.OutputId(2), 0.5) { Enabled = false });
        var simple = CleanGenome();
        simple.Connections.Add(new ConnectionGene(0, Genome.OutputId(0), 0.5));
        Assert.True(sim.TryAddOrganism(complex));
        Assert.True(sim.TryAddOrganism(simple));

        var stats = sim.GetStats();

        Assert.Equal(0.5f, stats.AvgHiddenNodes, 3);
        Assert.Equal(2.0f, stats.AvgConnections, 3);
        Assert.Equal(2.5f, stats.AvgComplexity, 3);
    }

    [Fact]
    public void GetStats_ReportsNearestDistanceForAllLivingOrganisms()
    {
        var config = new SimConfig { InitialOrganisms = 0, FoodCount = 0, SenseRange = 10f };
        var sim = new Simulation(config, 1);
        sim.TryAddOrganism(CleanGenome());
        sim.TryAddOrganism(CleanGenome());
        sim.Organisms[0].Position = new Vector2(100, 100);
        sim.Organisms[1].Position = new Vector2(128, 100);

        Assert.Equal(28f, sim.GetStats().AvgNearestDistance, 2);

        sim.Organisms[0].Position = new Vector2(0, 0);
        sim.Organisms[1].Position = new Vector2(500, 300);
        Assert.Equal(583.095f, sim.GetStats().AvgNearestDistance, 1);

        sim.Organisms.RemoveAt(1);
        Assert.Equal(0f, sim.GetStats().AvgNearestDistance);
    }

    [Fact]
    public void Constructor_InitialPopulationAboveMax_Throws()
    {
        var config = new SimConfig { InitialOrganisms = 50, MaxOrganisms = 10, FoodCount = 0 };

        Assert.Throws<ArgumentException>(() => new Simulation(config, 1));
    }

    [Fact]
    public void Constructor_ClampsInitialEnergyToMax()
    {
        var config = new SimConfig
        {
            InitialOrganisms = 3, MaxOrganisms = 10, FoodCount = 0,
            StartEnergy = 500f, MaxEnergy = 100f,
        };
        var sim = new Simulation(config, 1);

        Assert.All(sim.Organisms, o => Assert.Equal(100f, o.Energy));
    }

    [Fact]
    public void TryAddOrganism_ClampsEnergyToMax()
    {
        var config = new SimConfig { InitialOrganisms = 0, MaxOrganisms = 10, FoodCount = 0, StartEnergy = 500f, MaxEnergy = 100f };
        var sim = new Simulation(config, 1);

        Assert.True(sim.TryAddOrganism(CleanGenome()));

        Assert.Equal(100f, sim.Organisms[0].Energy);
    }

    [Fact]
    public void Reproduce_ClampsEnergyBeforeSplitting()
    {
        var config = new SimConfig
        {
            InitialOrganisms = 0, MaxOrganisms = 100, FoodCount = 1,
            StartEnergy = 100f, MaxEnergy = 100f, ReproduceThreshold = 100f,
            EnergyPerFood = 600f, SenseRange = 20f, ParasitismEnabled = false,
        };
        var sim = new Simulation(config, 1);
        var genome = CleanGenome();
        genome.Connections.Add(new ConnectionGene(11, Genome.OutputId(2), 10));
        genome.Connections.Add(new ConnectionGene(11, Genome.OutputId(3), 10));
        Assert.True(sim.TryAddOrganism(genome));
        sim.Food[0] = sim.Organisms[0].Position;

        sim.Step();

        Assert.Equal(1, sim.Births);
        Assert.Equal(2, sim.Organisms.Count);
        Assert.All(sim.Organisms, o => Assert.True(o.Energy <= config.MaxEnergy, $"energy={o.Energy}"));
        Assert.All(sim.Organisms, o => Assert.Equal(50f, o.Energy, 1));
    }

    [Fact]
    public void Constructor_AllowsZeroHotspotsAndSpawnsFoodRandomly()
    {
        var config = new SimConfig { InitialOrganisms = 0, FoodCount = 100, Hotspots = 0 };
        var sim = new Simulation(config, 1);

        sim.Step();

        Assert.Equal(100, sim.Food.Count);
    }

    [Fact]
    public void MaxGeneration_KeepsPeakAfterHighestLineageDies()
    {
        var config = new SimConfig { InitialOrganisms = 0, FoodCount = 0, ParasitismEnabled = false, BaseCost = 0f };
        var sim = new Simulation(config, 1);
        var low = new Organism(CleanGenome(), new Vector2(100, 100), 0f, 100f, 0);
        var old = new Organism(CleanGenome(), new Vector2(500, 300), 0f, 0.01f, 7);
        sim.Organisms.Add(low);
        sim.Organisms.Add(old);

        sim.Step();

        Assert.DoesNotContain(sim.Organisms, o => o.Generation == 7);
        Assert.Equal(7, sim.GetStats().MaxGeneration);

        sim.Organisms.Clear();
        Assert.Equal(7, sim.GetStats().MaxGeneration);
    }

    private static Genome CleanGenome()
    {
        var genome = new Genome();
        for (int i = 0; i < Genome.InputCount; i++)
            genome.Nodes.Add(new NodeGene(i, NodeType.Input));
        for (int o = 0; o < Genome.OutputCount; o++)
            genome.Nodes.Add(new NodeGene(Genome.OutputId(o), NodeType.Output));
        return genome;
    }
}
