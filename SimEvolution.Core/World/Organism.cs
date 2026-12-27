using System.Numerics;
using SimEvolution.Brain;

namespace SimEvolution.World;

public sealed class Organism
{
    public Organism(Genome genome, Vector2 position, float heading, float energy, int generation)
    {
        Genome = genome;
        Network = new Network(genome);
        Position = position;
        Heading = heading;
        Energy = energy;
        Generation = generation;
    }

    public Genome Genome { get; }
    public Network Network { get; }
    public Vector2 Position { get; set; }
    public float Heading { get; set; }
    public float Energy { get; set; }
    public int Generation { get; }
    public int Age { get; set; }
    public double Signal { get; set; }
    public double NextSignal { get; set; }
    public bool DiedFromParasitism { get; set; }
}
