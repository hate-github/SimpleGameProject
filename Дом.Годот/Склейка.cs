// Много коробок — одной сеткой (27.12.2026). Прежде каждую коробку заводили
// `BoxMesh`, и `SurfaceTool.AppendFrom` брал её вершины у видеокарты обратно: четверть
// миллисекунды на коробку, а их на фасады, завод, склад и погреба две тысячи — полсекунды
// чёрного экрана в начале каждой жизни. Единичная коробка читается один раз, дальше — счёт.

using Godot;

namespace Дом.Годот;

public sealed class Склейка
{
    private static Vector3[]? _точки, _нормали;
    private static float[] _касательные = System.Array.Empty<float>();
    private static Vector2[] _развёртка = System.Array.Empty<Vector2>();
    private static int[] _номера = System.Array.Empty<int>();

    private static readonly Dictionary<Vector3, BoxMesh> _общие = new();

    /// <summary>Коробка такого размера — одна сетка на всех, кто её просит: окон, плит и ступеней
    /// в мире сотни, а размеров десятки. На месте её не менять — сменится у всех.</summary>
    public static BoxMesh Общая(Vector3 размер)
        => _общие.TryGetValue(размер, out var есть) ? есть : _общие[размер] = new BoxMesh { Size = размер };

    private readonly List<Vector3> _т = new(), _н = new();
    private readonly List<float> _к = new();
    private readonly List<Vector2> _р = new();
    private readonly List<int> _и = new();
    private readonly List<Color> _ц = new();

    private static void Прочитать()
    {
        var м = new BoxMesh { Size = Vector3.One }.GetMeshArrays();
        _нормали = м[(int)Mesh.ArrayType.Normal].AsVector3Array();
        _касательные = м[(int)Mesh.ArrayType.Tangent].AsFloat32Array();
        _развёртка = м[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        _номера = м[(int)Mesh.ArrayType.Index].AsInt32Array();
        _точки = м[(int)Mesh.ArrayType.Vertex].AsVector3Array();
    }

    public void Коробка(Vector3 размер, Vector3 где, Color? цвет = null)
        => Коробка(размер, new Transform3D(Basis.Identity, где), цвет);

    public void Коробка(Vector3 размер, Transform3D где, Color? цвет = null)
    {
        if (_точки is null)
            Прочитать();
        int от = _т.Count;
        for (int i = 0; i < _точки!.Length; i++)
        {
            _т.Add(где * (_точки[i] * размер));
            _н.Add((где.Basis * _нормали![i]).Normalized());
            var к = (где.Basis * new Vector3(_касательные[i * 4], _касательные[i * 4 + 1], _касательные[i * 4 + 2])).Normalized();
            _к.Add(к.X);
            _к.Add(к.Y);
            _к.Add(к.Z);
            _к.Add(_касательные[i * 4 + 3]);
            _р.Add(_развёртка[i]);
            if (цвет is { } ц)
                _ц.Add(ц);
        }
        foreach (int н in _номера)
            _и.Add(от + н);
    }

    /// <summary>Прочая простая форма (бочка, банка): её вершины берут у неё самой.</summary>
    public void Форма(PrimitiveMesh форма, Vector3 где, Color цвет)
    {
        var м = форма.GetMeshArrays();
        var точки = м[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        int от = _т.Count;
        foreach (var т in точки)
        {
            _т.Add(т + где);
            _ц.Add(цвет);
        }
        _н.AddRange(м[(int)Mesh.ArrayType.Normal].AsVector3Array());
        _к.AddRange(м[(int)Mesh.ArrayType.Tangent].AsFloat32Array());
        _р.AddRange(м[(int)Mesh.ArrayType.TexUV].AsVector2Array());
        foreach (int н in м[(int)Mesh.ArrayType.Index].AsInt32Array())
            _и.Add(от + н);
    }

    /// <summary>Готовая сетка; коробок не было — пустая, без поверхностей.</summary>
    public ArrayMesh Готово()
    {
        var сетка = new ArrayMesh();
        if (_т.Count == 0)
            return сетка;
        var м = new Godot.Collections.Array();
        м.Resize((int)Mesh.ArrayType.Max);
        м[(int)Mesh.ArrayType.Vertex] = _т.ToArray();
        м[(int)Mesh.ArrayType.Normal] = _н.ToArray();
        м[(int)Mesh.ArrayType.Tangent] = _к.ToArray();
        м[(int)Mesh.ArrayType.TexUV] = _р.ToArray();
        м[(int)Mesh.ArrayType.Index] = _и.ToArray();
        if (_ц.Count == _т.Count)
            м[(int)Mesh.ArrayType.Color] = _ц.ToArray();
        сетка.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, м);
        return сетка;
    }
}
