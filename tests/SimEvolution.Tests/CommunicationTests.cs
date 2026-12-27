using SimEvolution.Brain;
using SimEvolution.World;
using Xunit;

namespace SimEvolution.Tests;

public class CommunicationTests
{
    [Fact]
    public void NearestOrganisms_EmitAndReceiveSignals()
    {
        var config = new SimConfig { InitialOrganisms = 0, FoodCount = 0, SenseRange = 2000f };
        var sim = new Simulation(config, 1);

        // Emitter drives the signal output from the constant bias input.
        var emitter = CleanGenome();
        emitter.Connections.Add(new ConnectionGene(
            Genome.InputCount - 1, Genome.OutputId(Genome.SignalOutputIndex), 10));
        // Receiver turns according to the signal received from its neighbor.
        var receiver = CleanGenome();
        receiver.Connections.Add(new ConnectionGene(
            Genome.SignalInputIndex, Genome.OutputId(0), 10));

        Assert.True(sim.TryAddOrganism(emitter));
        Assert.True(sim.TryAddOrganism(receiver));
        var e = sim.Organisms[0];
        var r = sim.Organisms[1];

        sim.Step();
        Assert.True(e.Signal > 0.9);
        Assert.Equal(0.0, r.Signal);

        float headingBefore = r.Heading;
        sim.Step();
        float delta = NormalizeAngle(r.Heading - headingBefore);
        Assert.True(MathF.Abs(delta) > 0.05f);
    }

    [Fact]
    public void TryAddOrganism_RespectsPopulationLimit()
    {
        var config = new SimConfig { InitialOrganisms = 0, MaxOrganisms = 1, FoodCount = 0 };
        var sim = new Simulation(config, 1);

        Assert.True(sim.TryAddOrganism(Genome.CreateMinimal(new Random(1))));
        Assert.False(sim.TryAddOrganism(Genome.CreateMinimal(new Random(2))));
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

    private static float NormalizeAngle(float a)
    {
        const float twoPi = MathF.PI * 2f;
        a %= twoPi;
        if (a > MathF.PI) a -= twoPi;
        if (a < -MathF.PI) a += twoPi;
        return a;
    }
}
