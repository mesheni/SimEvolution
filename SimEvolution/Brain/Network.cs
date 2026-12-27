namespace SimEvolution.Brain;

// Compiled feed-forward network built from a genome.
public sealed class Network
{
    private readonly int[] _order;
    private readonly NodeType[] _types;
    private readonly int[] _inputSlots;
    private readonly int[] _outputSlots;
    private readonly List<(int Src, double W)>[] _incoming;
    private readonly double[] _values;

    public Network(Genome genome)
    {
        int n = genome.Nodes.Count;
        var slot = new Dictionary<int, int>(n);
        for (int i = 0; i < n; i++)
            slot[genome.Nodes[i].Id] = i;

        _types = genome.Nodes.Select(x => x.Type).ToArray();
        _values = new double[n];
        _incoming = new List<(int Src, double W)>[n];
        for (int i = 0; i < n; i++)
            _incoming[i] = new();

        var indegree = new int[n];
        var outgoing = new List<int>[n];
        for (int i = 0; i < n; i++)
            outgoing[i] = new();

        foreach (var c in genome.Connections)
        {
            if (!c.Enabled)
                continue;
            int from = slot[c.From];
            int to = slot[c.To];
            indegree[to]++;
            outgoing[from].Add(to);
            _incoming[to].Add((from, c.Weight));
        }

        var queue = new Queue<int>();
        for (int i = 0; i < n; i++)
            if (indegree[i] == 0)
                queue.Enqueue(i);

        var order = new List<int>(n);
        while (queue.Count > 0)
        {
            int node = queue.Dequeue();
            order.Add(node);
            foreach (int next in outgoing[node])
                if (--indegree[next] == 0)
                    queue.Enqueue(next);
        }

        if (order.Count != n)
            throw new InvalidOperationException("Genome contains a cycle.");

        _order = order.ToArray();
        _inputSlots = Enumerable.Range(0, Genome.InputCount).Select(id => slot[id]).ToArray();
        _outputSlots = Enumerable.Range(0, Genome.OutputCount).Select(o => slot[Genome.OutputId(o)]).ToArray();
    }

    public double[] Activate(double[] inputs)
    {
        for (int i = 0; i < _inputSlots.Length; i++)
            _values[_inputSlots[i]] = inputs[i];

        foreach (int node in _order)
        {
            if (_types[node] == NodeType.Input)
                continue;

            double sum = 0;
            foreach (var (src, w) in _incoming[node])
                sum += _values[src] * w;
            _values[node] = Math.Tanh(sum);
        }

        var result = new double[_outputSlots.Length];
        for (int i = 0; i < _outputSlots.Length; i++)
            result[i] = _values[_outputSlots[i]];
        return result;
    }
}
