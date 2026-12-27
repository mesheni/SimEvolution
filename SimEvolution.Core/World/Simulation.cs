using System.Numerics;
using SimEvolution.Brain;

namespace SimEvolution.World;

public sealed record Stats(
    int Population,
    float AvgComplexity,
    float AvgEnergy,
    float AvgAge,
    float AvgAbsSignal,
    int MaxGeneration);

public sealed class Simulation
{
    private const float TwoPi = MathF.PI * 2f;

    private readonly Random _rng;
    private readonly List<Vector2> _hotspots = new();
    private readonly List<Organism> _newborns = new();

    public Simulation(SimConfig config, int seed)
    {
        Config = config;
        _rng = new Random(seed);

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

    public void Step()
    {
        Tick++;
        var inputs = new double[Genome.InputCount];
        foreach (var o in Organisms)
        {
            BuildInputs(o, inputs);
            var outputs = o.Network.Activate(inputs);
            o.NextSignal = outputs[Genome.SignalOutputIndex];
            Act(o, outputs);
        }

        // Signals take effect on the next tick so every organism reacts to the same snapshot.
        foreach (var o in Organisms)
            o.Signal = o.NextSignal;

        Organisms.AddRange(_newborns);
        _newborns.Clear();

        int before = Organisms.Count;
        Organisms.RemoveAll(o => o.Energy <= 0);
        Deaths += before - Organisms.Count;
    }

    public float EnvironmentAt(Vector2 p) =>
        0.5f + 0.5f * MathF.Sin(TwoPi * (p.X / Config.Width) + TwoPi * Tick / Config.SeasonLength);

    public Stats GetStats()
    {
        if (Organisms.Count == 0)
            return new Stats(0, 0f, 0f, 0f, 0f, 0);

        return new Stats(
            Organisms.Count,
            (float)Organisms.Average(o => o.Genome.Complexity),
            (float)Organisms.Average(o => o.Energy),
            (float)Organisms.Average(o => o.Age),
            (float)Organisms.Average(o => Math.Abs(o.Signal)),
            Organisms.Max(o => o.Generation));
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
    private void BuildInputs(Organism o, double[] x)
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

        var nearest = NearestOrganism(o, out float od, out Vector2 odelta);
        if (nearest != null)
        {
            x[3] = 1 - Math.Min(od, cfg.SenseRange) / cfg.SenseRange;
            float rel = MathF.Atan2(odelta.Y, odelta.X) - o.Heading;
            x[4] = MathF.Sin(rel);
            x[5] = MathF.Cos(rel);
            x[Genome.SignalInputIndex] = nearest.Signal;
        }

        x[7] = o.Energy / cfg.MaxEnergy;
        x[8] = MathF.Sin(o.Heading);
        x[9] = MathF.Cos(o.Heading);
        x[10] = EnvironmentAt(o.Position) * 2 - 1;
        x[11] = 1;
    }

    // Outputs: turn, speed, eat intent, reproduce intent; signal output is read in Step.
    private void Act(Organism o, double[] outputs)
    {
        var cfg = Config;
        o.Heading = WrapAngle(o.Heading + (float)outputs[0] * cfg.TurnRate);
        float speed = (float)(outputs[1] + 1.0) * 0.5f * cfg.MaxSpeed;
        o.Position = Wrap(o.Position + Direction(o.Heading) * speed);
        o.Energy -= cfg.BaseCost + cfg.BrainCostPerUnit * o.Genome.Complexity + cfg.MoveCostPerUnit * speed;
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
        for (int i = 0; i < Food.Count; i++)
        {
            if (Delta(o.Position, Food[i]).Length() <= reach)
            {
                o.Energy += Config.EnergyPerFood;
                Food[i] = SpawnFood();
                return;
            }
        }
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
        dist = float.MaxValue;
        delta = default;
        bool found = false;
        foreach (var f in Food)
        {
            var d = Delta(p, f);
            float len = d.Length();
            if (len <= Config.SenseRange && len < dist)
            {
                dist = len;
                delta = d;
                found = true;
            }
        }
        return found;
    }

    private Organism? NearestOrganism(Organism self, out float dist, out Vector2 delta)
    {
        dist = float.MaxValue;
        delta = default;
        Organism? nearest = null;
        foreach (var other in Organisms)
        {
            if (ReferenceEquals(other, self))
                continue;
            var d = Delta(self.Position, other.Position);
            float len = d.Length();
            if (len <= Config.SenseRange && len < dist)
            {
                dist = len;
                delta = d;
                nearest = other;
            }
        }
        return nearest;
    }

    // Shortest vector from one point to another on the torus-shaped world.
    private Vector2 Delta(Vector2 from, Vector2 to)
    {
        float dx = to.X - from.X;
        float dy = to.Y - from.Y;
        float w = Config.Width;
        float h = Config.Height;
        if (dx > w / 2) dx -= w; else if (dx < -w / 2) dx += w;
        if (dy > h / 2) dy -= h; else if (dy < -h / 2) dy += h;
        return new Vector2(dx, dy);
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
