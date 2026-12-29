using System.Numerics;

namespace SimEvolution.World;

// Uniform grid with toroidal wrapping for fast radius queries.
internal sealed class ToroidalGrid
{
    private readonly float _width;
    private readonly float _height;
    private readonly int _cols;
    private readonly int _rows;
    private readonly float _cellWidth;
    private readonly float _cellHeight;
    private readonly List<int>[] _cells;
    private readonly List<Vector2> _positions = new();

    public ToroidalGrid(float width, float height, float cellSize)
    {
        _width = width;
        _height = height;
        _cols = Math.Max(1, (int)MathF.Ceiling(width / cellSize));
        _rows = Math.Max(1, (int)MathF.Ceiling(height / cellSize));
        _cellWidth = width / _cols;
        _cellHeight = height / _rows;
        _cells = new List<int>[_cols * _rows];
        for (int i = 0; i < _cells.Length; i++)
            _cells[i] = new List<int>();
    }

    public int Count => _positions.Count;

    public void Clear()
    {
        foreach (var cell in _cells)
            cell.Clear();
        _positions.Clear();
    }

    public int Add(Vector2 position)
    {
        Vector2 pos = Wrap(position);
        int id = _positions.Count;
        _positions.Add(pos);
        _cells[CellIndex(pos)].Add(id);
        return id;
    }

    public void Update(int id, Vector2 position)
    {
        Vector2 pos = Wrap(position);
        Vector2 old = _positions[id];
        int oldCell = CellIndex(old);
        int newCell = CellIndex(pos);
        if (oldCell != newCell)
        {
            _cells[oldCell].Remove(id);
            _cells[newCell].Add(id);
        }
        _positions[id] = pos;
    }

    public bool FindNearest(Vector2 center, float maxDistance, int excludeId,
        out int foundId, out float distance, out Vector2 delta, Func<int, bool>? accept = null)
    {
        foundId = -1;
        distance = float.MaxValue;
        delta = default;
        if (_positions.Count == 0 || maxDistance < 0f || float.IsNaN(maxDistance))
            return false;

        Vector2 c = Wrap(center);
        float maxDistSq = maxDistance * maxDistance;
        int centerCellX = CellX(c.X);
        int centerCellY = CellY(c.Y);

        // Compute the radius in floating point first: very large or infinite
        // distances must select all cells instead of overflowing an int cast.
        double radiusX = Math.Ceiling((double)maxDistance / _cellWidth);
        double radiusY = Math.Ceiling((double)maxDistance / _cellHeight);
        bool allCols = radiusX * 2 + 1 >= _cols;
        bool allRows = radiusY * 2 + 1 >= _rows;
        int cellRadiusX = allCols ? 0 : (int)radiusX;
        int cellRadiusY = allRows ? 0 : (int)radiusY;
        int colStart = allCols ? 0 : Mod(centerCellX - cellRadiusX, _cols);
        int colCount = allCols ? _cols : cellRadiusX * 2 + 1;
        int rowStart = allRows ? 0 : Mod(centerCellY - cellRadiusY, _rows);
        int rowCount = allRows ? _rows : cellRadiusY * 2 + 1;

        float bestSq = float.MaxValue;
        bool found = false;
        for (int ry = 0; ry < rowCount; ry++)
        {
            int row = Mod(rowStart + ry, _rows);
            int rowOffset = row * _cols;
            for (int rx = 0; rx < colCount; rx++)
            {
                int col = Mod(colStart + rx, _cols);
                var cell = _cells[rowOffset + col];
                for (int k = 0; k < cell.Count; k++)
                {
                    int id = cell[k];
                    if (id == excludeId || (accept != null && !accept(id)))
                        continue;
                    Vector2 d = Delta(c, _positions[id]);
                    float lenSq = d.X * d.X + d.Y * d.Y;
                    if (lenSq <= maxDistSq && (!found || lenSq < bestSq))
                    {
                        found = true;
                        bestSq = lenSq;
                        foundId = id;
                        delta = d;
                    }
                }
            }
        }

        if (!found)
            return false;

        distance = MathF.Sqrt(bestSq);
        return true;
    }

    private int CellIndex(Vector2 pos) => CellY(pos.Y) * _cols + CellX(pos.X);
    private int CellX(float x) => Math.Min(_cols - 1, Math.Max(0, (int)(x / _cellWidth)));
    private int CellY(float y) => Math.Min(_rows - 1, Math.Max(0, (int)(y / _cellHeight)));

    private Vector2 Wrap(Vector2 p) => new(Mod(p.X, _width), Mod(p.Y, _height));

    private static int Mod(int value, int mod) => ((value % mod) + mod) % mod;
    private static float Mod(float value, float mod) => ((value % mod) + mod) % mod;

    private Vector2 Delta(Vector2 from, Vector2 to)
    {
        float dx = to.X - from.X;
        float dy = to.Y - from.Y;
        if (dx > _width / 2) dx -= _width; else if (dx < -_width / 2) dx += _width;
        if (dy > _height / 2) dy -= _height; else if (dy < -_height / 2) dy += _height;
        return new Vector2(dx, dy);
    }
}
