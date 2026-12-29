using System.Text.Json;
using SimEvolution.Brain;
using Xunit;

namespace SimEvolution.Tests;

public class GenomeIOTests
{
    [Fact]
    public void SaveAndLoad_RoundTripsGenome()
    {
        var rng = new Random(3);
        var genome = Genome.CreateMinimal(rng);
        var settings = new MutationSettings { AddConnectionChance = 1, AddNodeChance = 1, ToggleChance = 0.5 };
        for (int i = 0; i < 15; i++)
            Mutator.Mutate(genome, rng, settings);
        genome.Connections[0].Enabled = false;

        string path = TempPath();
        try
        {
            GenomeIO.Save(genome, path);
            var loaded = GenomeIO.Load(path);

            Assert.Equal(genome.Nodes, loaded.Nodes);
            Assert.Equal(genome.Connections.Count, loaded.Connections.Count);
            for (int i = 0; i < genome.Connections.Count; i++)
            {
                Assert.Equal(genome.Connections[i].From, loaded.Connections[i].From);
                Assert.Equal(genome.Connections[i].To, loaded.Connections[i].To);
                Assert.Equal(genome.Connections[i].Weight, loaded.Connections[i].Weight);
                Assert.Equal(genome.Connections[i].Enabled, loaded.Connections[i].Enabled);
            }

            var inputs = Enumerable.Range(0, Genome.InputCount).Select(i => i / 10.0).ToArray();
            Assert.Equal(new Network(genome).Activate(inputs), new Network(loaded).Activate(inputs));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Load_ReservesHiddenIdsForNewMutations()
    {
        const int highId = 500_000;
        var genome = CleanGenome();
        genome.Nodes.Add(new NodeGene(highId, NodeType.Hidden));
        genome.Connections.Add(new ConnectionGene(0, highId, 0.5));
        genome.Connections.Add(new ConnectionGene(highId, Genome.OutputId(0), 0.5));

        string path = TempPath();
        try
        {
            GenomeIO.Save(genome, path);
            var loaded = GenomeIO.Load(path);
            var settings = new MutationSettings
            {
                WeightPerturbChance = 0,
                AddConnectionChance = 0,
                AddNodeChance = 1,
                ToggleChance = 0,
            };

            Mutator.Mutate(loaded, new Random(1), settings);

            Assert.Contains(loaded.Nodes, n => n.Id > highId);
            Assert.Equal(loaded.Nodes.Count, loaded.Nodes.Select(n => n.Id).Distinct().Count());
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Load_MissingNodes_ThrowsInvalidData()
    {
        string path = TempPath();
        try
        {
            File.WriteAllText(path, "{\"version\":2,\"nodes\":[],\"connections\":[]}");
            Assert.Throws<InvalidDataException>(() => GenomeIO.Load(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Load_WrongVersion_ThrowsInvalidData()
    {
        string path = TempPath();
        try
        {
            File.WriteAllText(path, "{\"version\":1,\"nodes\":[],\"connections\":[]}");
            var ex = Assert.Throws<InvalidDataException>(() => GenomeIO.Load(path));
            Assert.Contains("version", ex.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Load_NullNodeEntry_ThrowsInvalidData()
    {
        string path = TempPath();
        try
        {
            File.WriteAllText(path, "{\"version\":2,\"nodes\":[null],\"connections\":[]}");
            Assert.Throws<InvalidDataException>(() => GenomeIO.Load(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Load_NullConnectionEntry_ThrowsInvalidData()
    {
        string path = TempPath();
        try
        {
            File.WriteAllText(path, JsonWithConnections(new object?[] { null }));
            Assert.Throws<InvalidDataException>(() => GenomeIO.Load(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Load_ConnectionMissingWeight_ThrowsInvalidData()
    {
        string path = TempPath();
        try
        {
            File.WriteAllText(path, JsonWithConnections(new object?[] { new { from = 0, to = 12 } }));
            Assert.Throws<InvalidDataException>(() => GenomeIO.Load(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Load_NodeMissingType_ThrowsInvalidData()
    {
        var nodes = new List<object>(CleanGenome().Nodes.Select(n => new { id = n.Id, type = n.Type.ToString() }));
        nodes.Add(new { id = 1000 });
        string json = JsonSerializer.Serialize(new
        {
            version = 2,
            nodes,
            connections = new[]
            {
                new { from = 0, to = 1000, weight = 0.5 },
                new { from = 1000, to = Genome.OutputId(0), weight = 0.5 },
            },
        });
        string path = TempPath();
        try
        {
            File.WriteAllText(path, json);
            Assert.Throws<InvalidDataException>(() => GenomeIO.Load(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Load_ConnectionIntoInput_ThrowsInvalidData()
    {
        string path = TempPath();
        try
        {
            File.WriteAllText(path, JsonWithConnections(new object?[]
            {
                new { from = Genome.OutputId(0), to = 0, weight = 0.5 },
            }));
            Assert.Throws<InvalidDataException>(() => GenomeIO.Load(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Load_ConnectionFromOutput_ThrowsInvalidData()
    {
        string path = TempPath();
        try
        {
            File.WriteAllText(path, JsonWithConnections(new object?[]
            {
                new { from = Genome.OutputId(0), to = Genome.OutputId(1), weight = 0.5 },
            }));
            Assert.Throws<InvalidDataException>(() => GenomeIO.Load(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Load_ExtraInputNode_ThrowsInvalidData()
    {
        var nodes = CleanGenome().Nodes.Select(n => new { id = n.Id, type = n.Type.ToString() }).ToList();
        nodes.Add(new { id = 50, type = NodeType.Input.ToString() });
        string json = JsonSerializer.Serialize(new { version = 2, nodes, connections = Array.Empty<object>() });
        string path = TempPath();
        try
        {
            File.WriteAllText(path, json);
            Assert.Throws<InvalidDataException>(() => GenomeIO.Load(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Load_MaxIntNodeId_ThrowsInvalidData()
    {
        var nodes = CleanGenome().Nodes.Select(n => new { id = n.Id, type = n.Type.ToString() }).ToList();
        nodes.Add(new { id = int.MaxValue, type = NodeType.Hidden.ToString() });
        string json = JsonSerializer.Serialize(new
        {
            version = 2,
            nodes,
            connections = new[]
            {
                new { from = 0, to = int.MaxValue, weight = 0.5 },
                new { from = int.MaxValue, to = Genome.OutputId(0), weight = 0.5 },
            },
        });
        string path = TempPath();
        try
        {
            File.WriteAllText(path, json);
            Assert.Throws<InvalidDataException>(() => GenomeIO.Load(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Load_CyclicGenome_ThrowsInvalidData()
    {
        var genome = CleanGenome();
        genome.Connections.Add(new ConnectionGene(0, Genome.OutputId(0), 0.5));
        genome.Connections.Add(new ConnectionGene(Genome.OutputId(0), 0, 0.5));

        string path = TempPath();
        try
        {
            GenomeIO.Save(genome, path);
            Assert.Throws<InvalidDataException>(() => GenomeIO.Load(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static string TempPath() =>
        Path.Combine(Path.GetTempPath(), $"sim-evo-{Guid.NewGuid():N}.json");

    private static string JsonWithConnections(object?[] connections)
    {
        var nodes = CleanGenome().Nodes.Select(n => new { id = n.Id, type = n.Type.ToString() }).ToArray();
        return JsonSerializer.Serialize(new { version = 2, nodes, connections });
    }

    private static Genome CleanGenome()
    {
        var genome = new Genome();
        for (int i = 0; i < Genome.InputCount; i++)
            genome.Nodes.Add(new NodeGene(i, NodeType.Input));
        for (int o = 0; o < Genome.OutputCount; o++)
            genome.Nodes.Add(new NodeGene(Genome.OutputId(o), NodeType.Output));
        return genome;
    }
}
