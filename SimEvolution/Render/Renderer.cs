using System.Numerics;
using Raylib_cs;
using SimEvolution.World;

namespace SimEvolution.Render;

public sealed class Renderer
{
    public const int HudWidth = 300;

    private static readonly Color FoodColor = new(90, 220, 90, 255);
    private static readonly Color SimpleColor = new(80, 160, 255, 255);
    private static readonly Color ComplexColor = new(255, 120, 40, 255);
    private static readonly Color SignalPositiveColor = new(80, 220, 255, 255);
    private static readonly Color SignalNegativeColor = new(255, 100, 220, 255);

    public void Draw(Simulation sim, bool paused, int speed, int seed, string? notice = null)
    {
        var cfg = sim.Config;
        Raylib.BeginDrawing();
        Raylib.ClearBackground(Color.Black);

        DrawEnvironment(sim);

        foreach (var f in sim.Food)
            Raylib.DrawCircleV(f, cfg.FoodRadius, FoodColor);

        foreach (var o in sim.Organisms)
        {
            float magnitude = (float)Math.Abs(o.Signal);
            if (magnitude > 0.05f)
            {
                var halo = o.Signal > 0 ? SignalPositiveColor : SignalNegativeColor;
                Raylib.DrawCircleLinesV(o.Position, cfg.Radius + 2f + magnitude * 6f, halo);
            }

            // A minimal genome already has ~36 enabled connections, so normalize against a fully connected brain.
            float t = Math.Clamp(o.Genome.Complexity / 72f, 0f, 1f);
            var color = Mix(SimpleColor, ComplexColor, t);
            Raylib.DrawCircleV(o.Position, cfg.Radius, color);
            var dir = new Vector2(MathF.Cos(o.Heading), MathF.Sin(o.Heading));
            Raylib.DrawLineV(o.Position, o.Position + dir * cfg.Radius * 1.8f, Color.White);
        }

        DrawHud(sim, paused, speed, seed);
        DrawNotice(sim, notice);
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
        Raylib.DrawText(FormattableString.Invariant($"Tick: {sim.Tick}"), x, y, 18, Color.White); y += line;
        Raylib.DrawText(FormattableString.Invariant($"Seed: {seed}"), x, y, 18, Color.White); y += line;
        Raylib.DrawText(paused ? "PAUSED" : FormattableString.Invariant($"Speed: x{speed}"), x, y, 18, Color.Yellow); y += line * 2;
        Raylib.DrawText(FormattableString.Invariant($"Population: {stats.Population}"), x, y, 18, Color.White); y += line;
        Raylib.DrawText(FormattableString.Invariant($"Births: {sim.Births}"), x, y, 18, Color.White); y += line;
        Raylib.DrawText(FormattableString.Invariant($"Deaths: {sim.Deaths} (par {sim.ParasitismDeaths})"), x, y, 18, Color.White); y += line * 2;
        Raylib.DrawText(FormattableString.Invariant($"Avg energy: {stats.AvgEnergy:F1}"), x, y, 18, Color.White); y += line;
        Raylib.DrawText(FormattableString.Invariant($"Avg brain size: {stats.AvgComplexity:F1}"), x, y, 18, Color.White); y += line;
        Raylib.DrawText(FormattableString.Invariant($"Hidden/Links: {stats.AvgHiddenNodes:F1}/{stats.AvgConnections:F1}"), x, y, 16, Color.Gray); y += line - 2;
        Raylib.DrawText(FormattableString.Invariant($"Avg age: {stats.AvgAge:F0}"), x, y, 18, Color.White); y += line;
        Raylib.DrawText(FormattableString.Invariant($"Avg gen: {stats.AvgGeneration:F1} (max {stats.MaxGeneration})"), x, y, 16, Color.Gray); y += line - 2;
        Raylib.DrawText(FormattableString.Invariant($"Avg |signal|: {stats.AvgAbsSignal:F2}"), x, y, 18, Color.White); y += line;
        Raylib.DrawText(FormattableString.Invariant($"Signal std: {stats.SignalStdDev:F2}"), x, y, 16, Color.Gray); y += line - 2;
        Raylib.DrawText(FormattableString.Invariant($"Neighbor dist: {stats.AvgNearestDistance:F1}"), x, y, 16, Color.Gray); y += line;
        Raylib.DrawText(FormattableString.Invariant($"Parasitism: {sim.ParasitismAttacks} hits"), x, y, 16, Color.Gray); y += line - 2;
        Raylib.DrawText(FormattableString.Invariant($"Starve deaths: {sim.StarvationDeaths}"), x, y, 16, Color.Gray); y += line * 2;
        Raylib.DrawText("Space: pause  Up/Down: speed", x, y, 14, Color.Gray); y += line - 4;
        Raylib.DrawText("R: new world  S: save  L: load", x, y, 14, Color.Gray);
    }

    private static void DrawNotice(Simulation sim, string? notice)
    {
        if (string.IsNullOrEmpty(notice))
            return;

        const int pad = 8;
        const int fontSize = 18;
        const int lineHeight = 22;
        int maxBoxWidth = Math.Max(120, (int)sim.Config.Width - 20);
        int maxTextWidth = maxBoxWidth - pad * 2;
        var lines = WrapText(notice, fontSize, maxTextWidth);
        int textWidth = lines.Max(l => Raylib.MeasureText(l, fontSize));
        int boxWidth = textWidth + pad * 2;
        int boxHeight = pad * 2 + lines.Count * lineHeight;
        int boxY = Math.Max(10, (int)sim.Config.Height - boxHeight - 10);
        Raylib.DrawRectangle(10, boxY, boxWidth, boxHeight, new Color(20, 20, 25, 255));
        for (int i = 0; i < lines.Count; i++)
            Raylib.DrawText(lines[i], 10 + pad, boxY + pad + i * lineHeight, fontSize, Color.Yellow);
    }

    private static List<string> WrapText(string text, int fontSize, int maxWidth)
    {
        var lines = new List<string>();
        string current = "";
        foreach (string word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            string candidate = current.Length == 0 ? word : current + " " + word;
            if (Raylib.MeasureText(candidate, fontSize) <= maxWidth)
            {
                current = candidate;
                continue;
            }

            if (current.Length > 0)
            {
                lines.Add(current);
                current = "";
            }

            string remaining = word;
            while (Raylib.MeasureText(remaining, fontSize) > maxWidth)
            {
                int cut = remaining.Length;
                while (cut > 1 && Raylib.MeasureText(remaining[..cut], fontSize) > maxWidth)
                    cut--;
                lines.Add(remaining[..cut]);
                remaining = remaining[cut..];
            }
            current = remaining;
        }
        if (current.Length > 0)
            lines.Add(current);
        if (lines.Count == 0)
            lines.Add(text);
        return lines;
    }

    private static Color Mix(Color a, Color b, float t) => new(
        (byte)(a.R + (b.R - a.R) * t),
        (byte)(a.G + (b.G - a.G) * t),
        (byte)(a.B + (b.B - a.B) * t),
        (byte)255);
}
