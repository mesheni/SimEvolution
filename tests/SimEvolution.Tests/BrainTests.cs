using SimEvolution;
using SimEvolution.Brain;
using Xunit;

namespace SimEvolution.Tests;

public class BrainTests
{
    [Fact]
    public void Network_ReturnsOutputCountAndIsDeterministic()
    {
        var genome = Genome.CreateMinimal(new Random(1));
        var inputs = Enumerable.Range(0, Genome.InputCount).Select(i => i * 0.1).ToArray();

        var a = new Network(genome).Activate(inputs);
        var b = new Network(genome).Activate(inputs);

        Assert.Equal(Genome.OutputCount, a.Length);
        Assert.Equal(a, b);
    }

    [Fact]
    public void Mutator_KeepsGenomeAcyclic()
    {
        var rng = new Random(42);
        var genome = Genome.CreateMinimal(rng);
        var settings = new MutationSettings { AddConnectionChance = 1, AddNodeChance = 1, ToggleChance = 1 };

        for (int i = 0; i < 300; i++)
        {
            Mutator.Mutate(genome, rng, settings);
            // Building a Network throws on cycles, so construction doubles as the check.
            _ = new Network(genome);
        }

        Assert.Contains(genome.Nodes, n => n.Type == NodeType.Hidden);
    }

    [Fact]
    public void Clone_IsIndependentOfOriginal()
    {
        var genome = Genome.CreateMinimal(new Random(7));
        var copy = genome.Clone();

        copy.Connections[0].Weight = 999;

        Assert.NotEqual(999, genome.Connections[0].Weight);
    }
}
