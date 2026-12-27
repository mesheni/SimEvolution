using System.Numerics;
using Raylib_cs;
using SimEvolution.World;

namespace SimEvolution.Render;

public sealed class Renderer
{
    public const int HudWidth = 260;

    private static readonly Color FoodColor = new(90, 220, 90, 255);
    private static readonly Color SimpleColor = new(80, 160, 255, 255);
    private static readonly Color ComplexColor = new(255, 120, 40, 255);

    public void Draw(Simulation sim, bool paused, int speed, int seed)
    {
        var cfg = sim.Config;
        Raylib.BeginDrawing();
        Raylib.ClearBackground(Color.Black);

        DrawEnvironment(sim);

        foreach (var f in sim.Food)
            Raylib.DrawCircleV(f, cfg.FoodRadius, FoodColor);

        foreach (var o in sim.Organisms)
        {
            float t = Math.Clamp(o.Genome.Complexity / 25f, 0f, 1f);
            var color = Mix(SimpleColor, ComplexColor, t);
            Raylib.DrawCircleV(o.Position, cfg.Radius, color);
            var dir = new Vector2(MathF.Cos(o.Heading), MathF.Sin(o.Heading));
            Raylib.DrawLineV(o.Position, o.Position + dir * cfg.Radius * 1.8f, Color.White);
        }

        DrawHud(sim, paused, speed, seed);
        Raylib.EndDrawing();
    }

    private static void DrawEnvironment(Simulation sim)
    {
        int width = (int)sim.Config.Width;
        int height = (int)sim.Config.Height;
        const int stripe = 8;
        for (int x = 0; x < width; x += stripe)
        {
            float env = sim.EnvironmentAt(new Vector2(x + stripe / 2f, 0));
            var color = Mix(new Color(10, 20, 40, 255), new Color(70, 50, 15, 255), env);
            Raylib.DrawRectangle(x, 0, stripe, height, color);
        }
    }

    private static void DrawHud(Simulation sim, bool paused, int speed, int seed)
    {
        int x = (int)sim.Config.Width + 12;
        var stats = sim.GetStats();
        int y = 12;
        const int line = 22;

        Raylib.DrawRectangle((int)sim.Config.Width, 0, HudWidth, (int)sim.Config.Height, new Color(20, 20, 25, 255));
        Raylib.DrawText($"Tick: {sim.Tick}", x, y, 18, Color.White); y += line;
        Raylib.DrawText($"Seed: {seed}", x, y, 18, Color.White); y += line;
        Raylib.DrawText(paused ? "PAUSED" : $"Speed: x{speed}", x, y, 18, Color.Yellow); y += line * 2;
        Raylib.DrawText($"Population: {stats.Population}", x, y, 18, Color.White); y += line;
        Raylib.DrawText($"Births: {sim.Births}", x, y, 18, Color.White); y += line;
        Raylib.DrawText($"Deaths: {sim.Deaths}", x, y, 18, Color.White); y += line * 2;
        Raylib.DrawText($"Avg energy: {stats.AvgEnergy:F1}", x, y, 18, Color.White); y += line;
        Raylib.DrawText($"Avg brain size: {stats.AvgComplexity:F1}", x, y, 18, Color.White); y += line;
        Raylib.DrawText($"Avg age: {stats.AvgAge:F0}", x, y, 18, Color.White); y += line;
        Raylib.DrawText($"Max generation: {stats.MaxGeneration}", x, y, 18, Color.White); y += line * 2;
        Raylib.DrawText("Space: pause  Up/Down: speed", x, y, 14, Color.Gray); y += line - 4;
        Raylib.DrawText("R: new world", x, y, 14, Color.Gray);
    }

    private static Color Mix(Color a, Color b, float t) => new(
        (byte)(a.R + (b.R - a.R) * t),
        (byte)(a.G + (b.G - a.G) * t),
        (byte)(a.B + (b.B - a.B) * t),
        (byte)255);
}
