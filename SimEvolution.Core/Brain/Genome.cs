namespace SimEvolution.Brain;

public enum NodeType { Input, Hidden, Output }

public sealed record NodeGene(int Id, NodeType Type);

public sealed class ConnectionGene
{
    public ConnectionGene(int from, int to, double weight)
    {
        From = from;
        To = to;
        Weight = weight;
    }

    public int From { get; }
    public int To { get; }
    public double Weight { get; set; }
    public bool Enabled { get; set; } = true;

    public ConnectionGene Clone() => new(From, To, Weight) { Enabled = Enabled };
}

public sealed class Genome
{
    public const int InputCount = 12;
    public const int OutputCount = 6;
    public const int SignalInputIndex = 6;
    public const int SignalOutputIndex = 4;
    public const int ParasitizeOutputIndex = 5;
    private const int FirstHiddenId = 1000;

    public List<NodeGene> Nodes { get; } = new();
    public List<ConnectionGene> Connections { get; } = new();

    // Input ids are 0..InputCount-1, output ids follow them; hidden ids come from a counter.
    public static int OutputId(int index) => InputCount + index;

    // Allocate hidden node ids per genome so evolution with the same seed is reproducible
    // and loading one genome cannot affect unrelated simulations.
    public int NextHiddenId()
    {
        int maxId = FirstHiddenId - 1;
        foreach (var node in Nodes)
            if (node.Id > maxId)
                maxId = node.Id;
        if (maxId == int.MaxValue)
            throw new InvalidOperationException("No hidden node ids are available.");
        return maxId + 1;
    }

    public static Genome CreateMinimal(Random rng)
    {
        var genome = new Genome();
        for (int i = 0; i < InputCount; i++)
            genome.Nodes.Add(new NodeGene(i, NodeType.Input));
        for (int o = 0; o < OutputCount; o++)
            genome.Nodes.Add(new NodeGene(OutputId(o), NodeType.Output));

        for (int i = 0; i < InputCount; i++)
            for (int o = 0; o < OutputCount; o++)
                if (rng.NextDouble() < 0.5)
                    genome.Connections.Add(new ConnectionGene(i, OutputId(o), rng.NextDouble() * 2 - 1));

        return genome;
    }

    public Genome Clone()
    {
        var copy = new Genome();
        copy.Nodes.AddRange(Nodes);
        foreach (var c in Connections)
            copy.Connections.Add(c.Clone());
        return copy;
    }

    public bool HasConnection(int from, int to) =>
        Connections.Any(c => c.From == from && c.To == to);

    public int HiddenNodeCount => Nodes.Count(n => n.Type == NodeType.Hidden);
    public int EnabledConnectionCount => Connections.Count(c => c.Enabled);

    // Brain cost driver: hidden nodes plus active connections.
    public int Complexity => HiddenNodeCount + EnabledConnectionCount;
}
