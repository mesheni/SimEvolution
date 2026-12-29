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
    public void Mutate_WeightReplaceChance_IsAppliedAsConfiguredShare()
    {
        var genome = new Genome();
        for (int i = 0; i < Genome.InputCount; i++)
            genome.Nodes.Add(new NodeGene(i, NodeType.Input));
        for (int o = 0; o < Genome.OutputCount; o++)
            genome.Nodes.Add(new NodeGene(Genome.OutputId(o), NodeType.Output));
        genome.Connections.Add(new ConnectionGene(0, Genome.OutputId(0), 0.7));
        var settings = new MutationSettings
        {
            WeightPerturbChance = 0.8,
            WeightReplaceChance = 0.1,
            AddConnectionChance = 0,
            AddNodeChance = 0,
            ToggleChance = 0,
        };
        // First roll 0.85 lands in the replacement interval [0.8, 0.9); next roll becomes the new weight.
        var rng = new SequenceRandom(0.85, 0.5);

        Mutator.Mutate(genome, rng, settings);

        Assert.Equal(0.0, genome.Connections[0].Weight);
    }

    private sealed class SequenceRandom : Random
    {
        private readonly Queue<double> _values;

        public SequenceRandom(params double[] values) => _values = new Queue<double>(values);

        public override double NextDouble() => _values.Count > 0 ? _values.Dequeue() : 0.0;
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
