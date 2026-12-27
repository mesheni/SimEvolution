using System.Text.Json;
using System.Text.Json.Serialization;

namespace SimEvolution.Brain;

public static class GenomeIO
{
    public const int FormatVersion = 1;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static void Save(Genome genome, string path)
    {
        var dto = new GenomeDto
        {
            Version = FormatVersion,
            Nodes = genome.Nodes.Select(n => new NodeGeneDto { Id = n.Id, Type = n.Type }).ToList(),
            Connections = genome.Connections.Select(c => new ConnectionGeneDto
            {
                From = c.From,
                To = c.To,
                Weight = c.Weight,
                Enabled = c.Enabled,
            }).ToList(),
        };

        string? dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        File.WriteAllText(path, JsonSerializer.Serialize(dto, Options));
    }

    public static Genome Load(string path)
    {
        string json = File.ReadAllText(path);
        GenomeDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<GenomeDto>(json, Options);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("Genome file is not valid JSON.", ex);
        }

        return FromDto(dto);
    }

    private static Genome FromDto(GenomeDto? dto)
    {
        if (dto == null)
            throw new InvalidDataException("Genome file is empty.");
        if (dto.Version != FormatVersion)
            throw new InvalidDataException($"Unsupported genome format version: {dto.Version}.");
        if (dto.Nodes == null || dto.Connections == null)
            throw new InvalidDataException("Genome file is missing nodes or connections.");

        var genome = new Genome();
        var types = new Dictionary<int, NodeType>();

        foreach (var node in dto.Nodes)
        {
            if (node.Id < 0 || !Enum.IsDefined(node.Type))
                throw new InvalidDataException($"Invalid genome node: id={node.Id}, type={node.Type}.");
            if (!types.TryAdd(node.Id, node.Type))
                throw new InvalidDataException($"Duplicate node id: {node.Id}.");
            genome.Nodes.Add(new NodeGene(node.Id, node.Type));
        }

        for (int i = 0; i < Genome.InputCount; i++)
        {
            if (!types.TryGetValue(i, out var t) || t != NodeType.Input)
                throw new InvalidDataException($"Genome is missing input node {i}.");
        }
        for (int o = 0; o < Genome.OutputCount; o++)
        {
            int id = Genome.OutputId(o);
            if (!types.TryGetValue(id, out var t) || t != NodeType.Output)
                throw new InvalidDataException($"Genome is missing output node {id}.");
        }

        var pairs = new HashSet<(int, int)>();
        foreach (var conn in dto.Connections)
        {
            if (!types.ContainsKey(conn.From) || !types.ContainsKey(conn.To))
                throw new InvalidDataException($"Connection references a missing node: {conn.From} -> {conn.To}.");
            if (conn.From == conn.To)
                throw new InvalidDataException($"Self-loop on node {conn.From}.");
            if (!double.IsFinite(conn.Weight))
                throw new InvalidDataException($"Non-finite weight on connection {conn.From} -> {conn.To}.");
            if (!pairs.Add((conn.From, conn.To)))
                throw new InvalidDataException($"Duplicate connection: {conn.From} -> {conn.To}.");
            genome.Connections.Add(new ConnectionGene(conn.From, conn.To, conn.Weight) { Enabled = conn.Enabled });
        }

        Genome.ReserveHiddenIdsAbove(types.Keys.Max());

        try
        {
            _ = new Network(genome);
        }
        catch (InvalidOperationException ex)
        {
            throw new InvalidDataException("Genome contains a cycle.", ex);
        }

        return genome;
    }

    private sealed class GenomeDto
    {
        public int Version { get; set; }
        public List<NodeGeneDto>? Nodes { get; set; }
        public List<ConnectionGeneDto>? Connections { get; set; }
    }

    private sealed class NodeGeneDto
    {
        public int Id { get; set; }
        public NodeType Type { get; set; }
    }

    private sealed class ConnectionGeneDto
    {
        public int From { get; set; }
        public int To { get; set; }
        public double Weight { get; set; }
        public bool Enabled { get; set; } = true;
    }
}
