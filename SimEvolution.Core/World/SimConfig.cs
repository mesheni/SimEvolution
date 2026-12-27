using SimEvolution.Brain;

namespace SimEvolution.World;

public sealed class SimConfig
{
    public float Width { get; init; } = 1000f;
    public float Height { get; init; } = 720f;

    public int InitialOrganisms { get; init; } = 80;
    public int MaxOrganisms { get; init; } = 400;
    public int FoodCount { get; init; } = 150;
    public int Hotspots { get; init; } = 5;
    public float HotspotSpread { get; init; } = 60f;

    public float StartEnergy { get; init; } = 100f;
    public float MaxEnergy { get; init; } = 200f;
    public float EnergyPerFood { get; init; } = 60f;
    public float ReproduceThreshold { get; init; } = 150f;

    // Per-tick costs: base metabolism, brain size, movement, and signaling.
    public float BaseCost { get; init; } = 0.05f;
    public float BrainCostPerUnit { get; init; } = 0.004f;
    public float MoveCostPerUnit { get; init; } = 0.03f;
    public float SignalCostPerUnit { get; init; } = 0f;

    public bool SignalsEnabled { get; init; } = true;

    public bool ParasitismEnabled { get; init; } = true;
    public float ParasiteRange { get; init; } = 16f;
    public float ParasiteDrainPerTick { get; init; } = 0.3f;
    public float ParasiteEfficiency { get; init; } = 0.75f;

    public float Radius { get; init; } = 6f;
    public float FoodRadius { get; init; } = 4f;
    public float SenseRange { get; init; } = 200f;
    public float MaxSpeed { get; init; } = 2.5f;
    public float TurnRate { get; init; } = 0.15f;

    // Ticks per full environment cycle.
    public float SeasonLength { get; init; } = 2000f;

    public MutationSettings Mutation { get; init; } = new();
}
