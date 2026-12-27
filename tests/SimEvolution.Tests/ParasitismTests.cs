using SimEvolution.Brain;
using SimEvolution.World;
using Xunit;

namespace SimEvolution.Tests;

public class ParasitismTests
{
    [Fact]
    public void Parasite_DrainsHostEnergy()
    {
        var config = new SimConfig
        {
            InitialOrganisms = 0,
            FoodCount = 0,
            SenseRange = 2000f,
            ParasiteRange = 2000f,
            ParasiteDrainPerTick = 5f,
            ParasiteEfficiency = 0.5f,
        };
        var sim = new Simulation(config, 1);
        var parasiteGenome = CleanGenome();
        parasiteGenome.Connections.Add(new ConnectionGene(
            Genome.InputCount - 1, Genome.OutputId(Genome.ParasitizeOutputIndex), 10));
        var hostGenome = CleanGenome();

        Assert.True(sim.TryAddOrganism(parasiteGenome));
        Assert.True(sim.TryAddOrganism(hostGenome));
        var parasite = sim.Organisms[0];
        var host = sim.Organisms[1];
        float hostBefore = host.Energy;
        float parasiteBefore = parasite.Energy;

        sim.Step();

        Assert.Equal(1, sim.ParasitismAttacks);
        Assert.True(sim.ParasitizedEnergy > 4f);
        Assert.True(host.Energy < hostBefore - 4f);
        Assert.True(parasite.Energy > parasiteBefore);
        Assert.Equal(0, sim.ParasitismDeaths);
    }

    [Fact]
    public void ParasitismDisabled_NoDrain()
    {
        var config = new SimConfig
        {
            InitialOrganisms = 0,
            FoodCount = 0,
            ParasitismEnabled = false,
            SenseRange = 2000f,
            ParasiteRange = 2000f,
            ParasiteDrainPerTick = 5f,
        };
        var sim = new Simulation(config, 1);
        var parasiteGenome = CleanGenome();
        parasiteGenome.Connections.Add(new ConnectionGene(
            Genome.InputCount - 1, Genome.OutputId(Genome.ParasitizeOutputIndex), 10));

        Assert.True(sim.TryAddOrganism(parasiteGenome));
        Assert.True(sim.TryAddOrganism(CleanGenome()));

        sim.Step();

        Assert.Equal(0, sim.ParasitismAttacks);
        Assert.Equal(0, sim.ParasitizedEnergy);
    }

    [Fact]
    public void Parasite_KillsWeakHost_CountsParasitismDeath()
    {
        var config = new SimConfig
        {
            InitialOrganisms = 0,
            FoodCount = 0,
            SenseRange = 2000f,
            ParasiteRange = 2000f,
            ParasiteDrainPerTick = 5f,
            ParasiteEfficiency = 0.5f,
        };
        var sim = new Simulation(config, 1);
        var parasiteGenome = CleanGenome();
        parasiteGenome.Connections.Add(new ConnectionGene(
            Genome.InputCount - 1, Genome.OutputId(Genome.ParasitizeOutputIndex), 10));

        Assert.True(sim.TryAddOrganism(parasiteGenome));
        Assert.True(sim.TryAddOrganism(CleanGenome()));
        var host = sim.Organisms[1];
        host.Energy = 0.3f;

        sim.Step();

        Assert.Equal(1, sim.ParasitismDeaths);
        Assert.Equal(0, sim.StarvationDeaths);
        Assert.Equal(1, sim.Deaths);
        Assert.Single(sim.Organisms);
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
