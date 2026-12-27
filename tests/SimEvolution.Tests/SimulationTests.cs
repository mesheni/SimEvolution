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

        Assert.Equal(0, stats.Population);
    }
}
