namespace SimEvolution.Brain;

public sealed class MutationSettings
{
    public double WeightPerturbChance { get; init; } = 0.8;
    public double WeightReplaceChance { get; init; } = 0.1;
    public double WeightStep { get; init; } = 0.3;
    public double AddConnectionChance { get; init; } = 0.05;
    public double AddNodeChance { get; init; } = 0.03;
    public double ToggleChance { get; init; } = 0.01;
}

public static class Mutator
{
    private const double MaxWeight = 4.0;

    public static void Mutate(Genome genome, Random rng, MutationSettings s)
    {
        double replaceLimit = Math.Min(s.WeightPerturbChance + s.WeightReplaceChance, 1.0);
        foreach (var c in genome.Connections)
        {
            double roll = rng.NextDouble();
            if (roll < s.WeightPerturbChance)
                c.Weight = Math.Clamp(c.Weight + rng.NextGaussian() * s.WeightStep, -MaxWeight, MaxWeight);
            else if (roll < replaceLimit)
                c.Weight = rng.NextDouble() * 2 - 1;
        }

        if (rng.NextDouble() < s.AddConnectionChance)
            TryAddConnection(genome, rng);
        if (rng.NextDouble() < s.AddNodeChance)
            TryAddNode(genome, rng);
        if (rng.NextDouble() < s.ToggleChance && genome.Connections.Count > 0)
            TryToggle(genome, genome.Connections[rng.Next(genome.Connections.Count)]);
    }

    private static void TryAddConnection(Genome genome, Random rng)
    {
        var sources = genome.Nodes.Where(n => n.Type != NodeType.Output).Select(n => n.Id).ToList();
        var targets = genome.Nodes.Where(n => n.Type != NodeType.Input).Select(n => n.Id).ToList();

        for (int attempt = 0; attempt < 20; attempt++)
        {
            int from = sources[rng.Next(sources.Count)];
            int to = targets[rng.Next(targets.Count)];
            if (from == to || genome.HasConnection(from, to) || Reaches(genome, to, from))
                continue;

            genome.Connections.Add(new ConnectionGene(from, to, rng.NextDouble() * 2 - 1));
            return;
        }
    }

    private static void TryAddNode(Genome genome, Random rng)
    {
        var enabled = genome.Connections.Where(c => c.Enabled).ToList();
        if (enabled.Count == 0)
            return;

        var split = enabled[rng.Next(enabled.Count)];
        split.Enabled = false;

        int id = genome.NextHiddenId();
        genome.Nodes.Add(new NodeGene(id, NodeType.Hidden));
        genome.Connections.Add(new ConnectionGene(split.From, id, 1.0));
        genome.Connections.Add(new ConnectionGene(id, split.To, split.Weight));
    }

    private static void TryToggle(Genome genome, ConnectionGene c)
    {
        if (c.Enabled)
        {
            c.Enabled = false;
            return;
        }

        // Re-enabling must not create a cycle, since the network is feed-forward only.
        if (!Reaches(genome, c.To, c.From))
            c.Enabled = true;
    }

    private static bool Reaches(Genome genome, int start, int goal)
    {
        var stack = new Stack<int>();
        var visited = new HashSet<int>();
        stack.Push(start);

        while (stack.Count > 0)
        {
            int node = stack.Pop();
            if (node == goal)
                return true;
            if (!visited.Add(node))
                continue;

            foreach (var c in genome.Connections)
                if (c.Enabled && c.From == node)
                    stack.Push(c.To);
        }
        return false;
    }
}
