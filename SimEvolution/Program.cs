using Raylib_cs;
using SimEvolution.Render;
using SimEvolution.World;

var config = new SimConfig();
int seed = args.Length > 0 && int.TryParse(args[0], out int parsed) ? parsed : Environment.TickCount;
var sim = new Simulation(config, seed);
var renderer = new Renderer();

Raylib.InitWindow((int)config.Width + Renderer.HudWidth, (int)config.Height, "SimEvolution");
Raylib.SetTargetFPS(60);

bool paused = false;
int speed = 1;

while (!Raylib.WindowShouldClose())
{
    if (Raylib.IsKeyPressed(KeyboardKey.Space)) paused = !paused;
    if (Raylib.IsKeyPressed(KeyboardKey.Up)) speed = Math.Min(speed * 2, 32);
    if (Raylib.IsKeyPressed(KeyboardKey.Down)) speed = Math.Max(speed / 2, 1);
    if (Raylib.IsKeyPressed(KeyboardKey.R))
    {
        seed++;
        sim = new Simulation(config, seed);
    }

    if (!paused)
        for (int i = 0; i < speed; i++)
            sim.Step();

    renderer.Draw(sim, paused, speed, seed);
}

Raylib.CloseWindow();
