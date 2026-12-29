using Raylib_cs;
using SimEvolution.Brain;
using SimEvolution.Render;
using SimEvolution.World;

var config = new SimConfig();
int seed = args.Length > 0 && int.TryParse(args[0], out int parsed) ? parsed : Environment.TickCount;
var sim = new Simulation(config, seed);
var renderer = new Renderer();
const string GenomePath = "saved_genome.json";

Raylib.InitWindow((int)config.Width + Renderer.HudWidth, (int)config.Height, "SimEvolution");
Raylib.SetTargetFPS(60);

bool paused = false;
int speed = 1;
string notice = "";
double noticeUntil = 0;

while (!Raylib.WindowShouldClose())
{
    if (Raylib.IsKeyPressed(KeyboardKey.Space)) paused = !paused;
    if (Raylib.IsKeyPressed(KeyboardKey.Up)) speed = Math.Min(speed * 2, 32);
    if (Raylib.IsKeyPressed(KeyboardKey.Down)) speed = Math.Max(speed / 2, 1);
    if (Raylib.IsKeyPressed(KeyboardKey.R))
    {
        seed++;
        sim = new Simulation(config, seed);
        notice = "";
        noticeUntil = 0;
    }
    if (Raylib.IsKeyPressed(KeyboardKey.S))
    {
        notice = SaveBestGenome(sim, GenomePath);
        noticeUntil = Raylib.GetTime() + 3.0;
    }
    if (Raylib.IsKeyPressed(KeyboardKey.L))
    {
        notice = LoadGenome(sim, GenomePath);
        noticeUntil = Raylib.GetTime() + 3.0;
    }

    if (!paused)
        for (int i = 0; i < speed; i++)
            sim.Step();

    renderer.Draw(sim, paused, speed, seed, Raylib.GetTime() < noticeUntil ? notice : null);
}

Raylib.CloseWindow();

static string SaveBestGenome(Simulation sim, string path)
{
    var best = sim.BestOrganism();
    if (best == null)
        return "Save failed: no organisms";

    try
    {
        GenomeIO.Save(best.Genome, path);
        return $"Saved best genome (gen {best.Generation}) -> {path}";
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
    {
        return $"Save failed: {ex.Message}";
    }
}

static string LoadGenome(Simulation sim, string path)
{
    try
    {
        var genome = GenomeIO.Load(path);
        return sim.TryAddOrganism(genome)
            ? $"Loaded genome -> {path}"
            : "Load skipped: population is full";
    }
    catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException
        or ArgumentException or NotSupportedException)
    {
        return $"Load failed: {ex.Message}";
    }
}
