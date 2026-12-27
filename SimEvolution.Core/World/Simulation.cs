using System.Numerics;
using SimEvolution.Brain;

namespace SimEvolution.World;

public sealed record Stats(
    int Population,
    float AvgComplexity,
    float AvgHiddenNodes,
    float AvgConnections,
    float AvgEnergy,
    float AvgAge,
    float AvgGeneration,
    float AvgAbsSignal,
    float SignalStdDev,
    float AvgNearestDistance,
    int MaxGeneration);

public sealed class Simulation
{
    private const float TwoPi = MathF.PI * 2f;

    private readonly Random _rng;
    private readonly List<Vector2> _hotspots = new();
    private readonly List<Organism> _newborns = new();
    private readonly ToroidalGrid _organismGrid;
    private readonly ToroidalGrid _foodGrid;
    private double _nearestDistanceSum;
    private int _nearestDistanceCount;

    public Simulation(SimConfig config, int seed)
    {
        Config = config;
        _rng = new Random(seed);
        float cellSize = MathF.Max(16f, config.SenseRange * 0.5f);
        _organismGrid = new ToroidalGrid(config.Width, config.Height, cellSize);
        _foodGrid = new ToroidalGrid(config.Width, config.Height, cellSize);

        for (int i = 0; i < config.Hotspots; i++)
            _hotspots.Add(RandomPosition());
        for (int i = 0; i < config.FoodCount; i++)
            Food.Add(SpawnFood());
        for (int i = 0; i < config.InitialOrganisms; i++)
            Organisms.Add(new Organism(Genome.CreateMinimal(_rng), RandomPosition(),
                (float)(_rng.NextDouble() * TwoPi), config.StartEnergy, 0));
    }

    public SimConfig Config { get; }
    public List<Organism> Organisms { get; } = new();
    public List<Vector2> Food { get; } = new();
    public long Tick { get; private set; }
    public int Births { get; private set; }
    public int Deaths { get; private set; }
    public int StarvationDeaths { get; private set; }
    public int ParasitismDeaths { get; private set; }
    public int ParasitismAttacks { get; private set; }
    public long FoodEaten { get; private set; }
    public double ParasitizedEnergy { get; private set; }

    public void Step()
    {
        Tick++;
        RebuildGrids();
        var inputs = new double[Genome.InputCount];
        var attackIntents = new float[Organisms.Count];
        _nearestDistanceSum = 0;
        _nearestDistanceCount = 0;

        for (int i = 0; i < Organisms.Count; i++)
        {
            var o = Organisms[i];
            BuildInputs(o, i, inputs);
            var outputs = o.Network.Activate(inputs);
            Act(o, i, outputs);
            if (Config.ParasitismEnabled && outputs[Genome.ParasitizeOutputIndex] > 0)
                attackIntents[i] = (float)outputs[Genome.ParasitizeOutputIndex] * Config.ParasiteDrainPerTick;
        }

        ResolveParasitism(attackIntents);

        // Signals take effect on the next tick so every organism reacts to the same snapshot.
        foreach (var o in Organisms)
            o.Signal = o.NextSignal;

        Organisms.AddRange(_newborns);
        _newborns.Clear();

        int before = Organisms.Count;
        for (int i = Organisms.Count - 1; i >= 0; i--)
        {
            var o = Organisms[i];
            if (o.Energy > 0f)
                continue;
            if (o.DiedFromParasitism)
                ParasitismDeaths++;
            else
                StarvationDeaths++;
            Organisms.RemoveAt(i);
        }
        Deaths += before - Organisms.Count;
    }

    public float EnvironmentAt(Vector2 p) =>
        0.5f + 0.5f * MathF.Sin(TwoPi * (p.X / Config.Width) + TwoPi * Tick / Config.SeasonLength);

    public Stats GetStats()
    {
        int n = Organisms.Count;
        if (n == 0)
            return new Stats(0, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0);

        double sumComplexity = 0, sumHidden = 0, sumConnections = 0;
        double sumEnergy = 0, sumAge = 0, sumGeneration = 0;
        double sumAbsSignal = 0, sumSignal = 0, sumSignalSq = 0;
        int maxGeneration = 0;

        foreach (var o in Organisms)
        {
            sumComplexity += o.Genome.Complexity;
            sumHidden += o.Genome.HiddenNodeCount;
            sumConnections += o.Genome.EnabledConnectionCount;
            sumEnergy += o.Energy;
            sumAge += o.Age;
            sumGeneration += o.Generation;
            if (o.Generation > maxGeneration)
                maxGeneration = o.Generation;
            double signal = o.Signal;
            sumSignal += signal;
            sumAbsSignal += Math.Abs(signal);
            sumSignalSq += signal * signal;
        }

        double inv = 1.0 / n;
        double meanSignal = sumSignal * inv;
        double variance = sumSignalSq * inv - meanSignal * meanSignal;
        if (variance < 0)
            variance = 0;
        float avgNearest = _nearestDistanceCount > 0
            ? (float)(_nearestDistanceSum / _nearestDistanceCount)
            : 0f;

        return new Stats(
            n,
            (float)(sumComplexity * inv),
            (float)(sumHidden * inv),
            (float)(sumConnections * inv),
            (float)(sumEnergy * inv),
            (float)(sumAge * inv),
            (float)(sumGeneration * inv),
            (float)(sumAbsSignal * inv),
            (float)Math.Sqrt(variance),
            avgNearest,
            maxGeneration);
    }

    public Organism? BestOrganism()
    {
        Organism? best = null;
        foreach (var o in Organisms)
            if (best == null || o.Energy > best.Energy
                || (o.Energy == best.Energy && o.Genome.Complexity > best.Genome.Complexity))
                best = o;
        return best;
    }

    public bool TryAddOrganism(Genome genome)
    {
        if (Organisms.Count >= Config.MaxOrganisms)
            return false;

        Organisms.Add(new Organism(genome, RandomPosition(),
            (float)(_rng.NextDouble() * TwoPi), Config.StartEnergy, 0));
        return true;
    }

    // Inputs: food (proximity, sin, cos), organism (proximity, sin, cos), received signal,
    // energy, heading (sin, cos), environment, bias.
    private void BuildInputs(Organism o, int index, double[] x)
    {
        var cfg = Config;
        Array.Clear(x, 0, x.Length);

        if (NearestFood(o.Position, out float fd, out Vector2 fdelta))
        {
            x[0] = 1 - Math.Min(fd, cfg.SenseRange) / cfg.SenseRange;
            float rel = MathF.Atan2(fdelta.Y, fdelta.X) - o.Heading;
            x[1] = MathF.Sin(rel);
            x[2] = MathF.Cos(rel);
        }

        var nearest = NearestOrganism(o, index, out float od, out Vector2 odelta);
        if (nearest != null)
        {
            x[3] = 1 - Math.Min(od, cfg.SenseRange) / cfg.SenseRange;
            float rel = MathF.Atan2(odelta.Y, odelta.X) - o.Heading;
            x[4] = MathF.Sin(rel);
            x[5] = MathF.Cos(rel);
            if (cfg.SignalsEnabled)
                x[Genome.SignalInputIndex] = nearest.Signal;
            _nearestDistanceSum += od;
            _nearestDistanceCount++;
        }

        x[7] = o.Energy / cfg.MaxEnergy;
        x[8] = MathF.Sin(o.Heading);
        x[9] = MathF.Cos(o.Heading);
        x[10] = EnvironmentAt(o.Position) * 2 - 1;
        x[11] = 1;
    }

    // Outputs: turn, speed, eat intent, reproduce intent, signal, parasitize intent.
    private void Act(Organism o, int index, double[] outputs)
    {
        var cfg = Config;
        o.Heading = WrapAngle(o.Heading + (float)outputs[0] * cfg.TurnRate);
        float speed = (float)(outputs[1] + 1.0) * 0.5f * cfg.MaxSpeed;
        o.Position = Wrap(o.Position + Direction(o.Heading) * speed);
        _organismGrid.Update(index, o.Position);

        double emittedSignal = cfg.SignalsEnabled ? outputs[Genome.SignalOutputIndex] : 0.0;
        o.NextSignal = emittedSignal;
        o.Energy -= cfg.BaseCost + cfg.BrainCostPerUnit * o.Genome.Complexity + cfg.MoveCostPerUnit * speed
            + cfg.SignalCostPerUnit * (float)Math.Abs(emittedSignal);
        o.Age++;

        if (outputs[2] > 0)
            TryEat(o);
        if (outputs[3] > 0 && o.Energy >= cfg.ReproduceThreshold
            && Organisms.Count + _newborns.Count < cfg.MaxOrganisms)
            Reproduce(o);

        o.Energy = Math.Min(o.Energy, cfg.MaxEnergy);
    }

    private void TryEat(Organism o)
    {
        float reach = Config.Radius + Config.FoodRadius;
        if (!_foodGrid.FindNearest(o.Position, reach, -1, out int foodId, out _, out _))
            return;

        o.Energy += Config.EnergyPerFood;
        Food[foodId] = SpawnFood();
        _foodGrid.Update(foodId, Food[foodId]);
        FoodEaten++;
    }

    private void Reproduce(Organism parent)
    {
        float childEnergy = parent.Energy * 0.5f;
        parent.Energy -= childEnergy;

        var genome = parent.Genome.Clone();
        Mutator.Mutate(genome, _rng, Config.Mutation);

        var child = new Organism(genome, Wrap(parent.Position + RandomOffset(4f)),
            (float)(_rng.NextDouble() * TwoPi), childEnergy, parent.Generation + 1);
        _newborns.Add(child);
        Births++;
    }

    private bool NearestFood(Vector2 p, out float dist, out Vector2 delta)
    {
        return _foodGrid.FindNearest(p, Config.SenseRange, -1, out _, out dist, out delta);
    }

    private Organism? NearestOrganism(Organism self, int selfIndex, out float dist, out Vector2 delta)
    {
        if (_organismGrid.FindNearest(self.Position, Config.SenseRange, selfIndex, out int id, out dist, out delta))
            return Organisms[id];
        return null;
    }

    private void RebuildGrids()
    {
        _organismGrid.Clear();
        for (int i = 0; i < Organisms.Count; i++)
            _organismGrid.Add(Organisms[i].Position);
        _foodGrid.Clear();
        foreach (var food in Food)
            _foodGrid.Add(food);
    }

    private void ResolveParasitism(float[] attackIntents)
    {
        if (!Config.ParasitismEnabled)
            return;

        for (int i = 0; i < attackIntents.Length; i++)
        {
            float requested = attackIntents[i];
            if (requested <= 0f)
                continue;

            var parasite = Organisms[i];
            if (parasite.Energy <= 0f)
                continue;
            if (!_organismGrid.FindNearest(parasite.Position, Config.ParasiteRange, i, out int hostId, out _, out _))
                continue;

            var host = Organisms[hostId];
            if (host.Energy <= 0f)
                continue;

            float drained = MathF.Min(requested, host.Energy);
            if (drained <= 0f)
                continue;

            host.Energy -= drained;
            parasite.Energy = MathF.Min(
                parasite.Energy + drained * Config.ParasiteEfficiency,
                Config.MaxEnergy);
            ParasitizedEnergy += drained;
            ParasitismAttacks++;
            if (host.Energy <= 0f)
                host.DiedFromParasitism = true;
        }
    }

    private Vector2 Wrap(Vector2 p) =>
        new(((p.X % Config.Width) + Config.Width) % Config.Width,
            ((p.Y % Config.Height) + Config.Height) % Config.Height);

    private static float WrapAngle(float a)
    {
        a %= TwoPi;
        return a < 0 ? a + TwoPi : a;
    }

    private static Vector2 Direction(float heading) => new(MathF.Cos(heading), MathF.Sin(heading));

    private Vector2 RandomPosition() =>
        new((float)(_rng.NextDouble() * Config.Width), (float)(_rng.NextDouble() * Config.Height));

    private Vector2 RandomOffset(float radius) =>
        Vector2.Multiply(new Vector2((float)_rng.NextGaussian(), (float)_rng.NextGaussian()), radius);

    // Food regrows near hotspots, with a small share spawned anywhere.
    private Vector2 SpawnFood() =>
        _rng.NextDouble() < 0.2
            ? RandomPosition()
            : Wrap(_hotspots[_rng.Next(_hotspots.Count)] + RandomOffset(Config.HotspotSpread));
}
