using System.Text.Json;
using System.Text.Json.Serialization;

namespace SimEvolution.Brain;

public static class GenomeIO
{
    public const int FormatVersion = 2;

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
            Nodes = genome.Nodes.Select(n => (NodeGeneDto?)new NodeGeneDto { Id = n.Id, Type = n.Type }).ToList(),
            Connections = genome.Connections.Select(c => (ConnectionGeneDto?)new ConnectionGeneDto
            {
                From = c.From,
                To = c.To,
                Weight = c.Weight,
                Enabled = c.Enabled,
            }).ToList(),
        };

        string json = JsonSerializer.Serialize(dto, Options);
        string? dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        // Write to a temporary file first so a failure cannot destroy the previous genome.
        string tempPath = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, path, overwrite: true);
        }
        finally
        {
            try { File.Delete(tempPath); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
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
            throw new InvalidDataException($"Genome file is not valid JSON: {ex.Message}", ex);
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
            if (node == null)
                throw new InvalidDataException("Genome contains a null node entry.");
            if (node.Id is not int nodeId || node.Type is not NodeType nodeType)
                throw new InvalidDataException("Genome node is missing required fields: id and type.");
            if (nodeId < 0 || nodeId == int.MaxValue || !Enum.IsDefined(nodeType))
                throw new InvalidDataException($"Invalid genome node: id={nodeId}, type={nodeType}.");
            if (!types.TryAdd(nodeId, nodeType))
                throw new InvalidDataException($"Duplicate node id: {nodeId}.");
            genome.Nodes.Add(new NodeGene(nodeId, nodeType));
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
        foreach (var node in genome.Nodes)
        {
            bool isInputId = node.Id < Genome.InputCount;
            bool isOutputId = node.Id >= Genome.InputCount && node.Id < Genome.InputCount + Genome.OutputCount;
            if (!isInputId && !isOutputId && node.Type != NodeType.Hidden)
                throw new InvalidDataException($"Unexpected {node.Type} node with id {node.Id}.");
        }

        var pairs = new HashSet<(int, int)>();
        foreach (var conn in dto.Connections)
        {
            if (conn == null)
                throw new InvalidDataException("Genome contains a null connection entry.");
            if (conn.From is not int from || conn.To is not int to || conn.Weight is not double weight)
                throw new InvalidDataException("Genome connection is missing required fields: from, to and weight.");
            if (!types.TryGetValue(from, out var fromType) || !types.TryGetValue(to, out var toType))
                throw new InvalidDataException($"Connection references a missing node: {from} -> {to}.");
            if (fromType == NodeType.Output)
                throw new InvalidDataException($"Connection starts at an output node: {from} -> {to}.");
            if (toType == NodeType.Input)
                throw new InvalidDataException($"Connection targets an input node: {from} -> {to}.");
            if (from == to)
                throw new InvalidDataException($"Self-loop on node {from}.");
            if (!double.IsFinite(weight))
                throw new InvalidDataException($"Non-finite weight on connection {from} -> {to}.");
            if (!pairs.Add((from, to)))
                throw new InvalidDataException($"Duplicate connection: {from} -> {to}.");
            genome.Connections.Add(new ConnectionGene(from, to, weight) { Enabled = conn.Enabled ?? true });
        }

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
        public List<NodeGeneDto?>? Nodes { get; set; }
        public List<ConnectionGeneDto?>? Connections { get; set; }
    }

    private sealed class NodeGeneDto
    {
        public int? Id { get; set; }
        public NodeType? Type { get; set; }
    }

    private sealed class ConnectionGeneDto
    {
        public int? From { get; set; }
        public int? To { get; set; }
        public double? Weight { get; set; }
        public bool? Enabled { get; set; } = true;
    }
}
