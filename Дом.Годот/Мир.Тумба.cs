// Тумба с книгами (26.12.2026, F2 № 12). Дверцы модели автора — свои сетки без петель: петли
// ставит мир, у наружных краёв. За дверцами — стопки книг (`Дом.Экран.КнигиВТумбе`), каждая одной
// сеткой; сожжённой стопки нет. Тумбу разобрали на дрова — книги остаются на полу, где стояли.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    private readonly List<(Node3D петля, float знак)> _дверцы_тумбы = new();
    private readonly List<MeshInstance3D> _стопки = new();
    private Node3D? _книги;
    private Tween? _ход_тумбы;
    private int _книг_взято;
    private bool _тумбы_нет;

    /// <summary>Книги на полу — под прицелом, когда тумбу разобрали; колесо ставит узел.</summary>
    public Предмет? Книги_на_полу { get; private set; }

    /// <summary>Распахнута ли тумба.</summary>
    public bool Тумба_открыта { get; private set; }

    private void Тумба_поставить(Vector3 где, float угол)
    {
        _дверцы_тумбы.Clear();
        _стопки.Clear();
        _книги = null;
        Книги_на_полу = null;
        Тумба_открыта = _тумбы_нет = false;
        _книг_взято = 0;
        if (Мебель_в_мир("nightstand", null, где, угол) is not { } рамка)
            return;
        var опора = _последняя_мебель!;
        На_дрова("тумба", опора, рамка);
        foreach (var (имя, знак) in new[] { ("left door", 1f), ("right door", -1f) })
            if (опора.FindChild(имя, true, false) is MeshInstance3D дверца)
            {
                // петля — по наружному краю дверцы, у самой стенки
                var д = дверца.GetAabb();
                var петля = new Node3D { Name = "петля_тумбы", Position = new Vector3(д.Position.X, 0, знак > 0 ? д.Position.Z : д.End.Z) };
                var родитель = дверца.GetParent();
                родитель.AddChild(петля);
                родитель.RemoveChild(дверца);
                дверца.Position = -петля.Position;
                петля.AddChild(дверца);
                _дверцы_тумбы.Add((петля, знак));
            }
        AddChild(_книги = new Node3D { Name = "книги", Position = где, RotationDegrees = new Vector3(0, угол, 0) });
        foreach (var стопка in КнигиВТумбе.Разложить().GroupBy(к => к.стопка).OrderBy(г => г.Key))
        {
            var сетка = new MeshInstance3D { Name = $"стопка_{стопка.Key}", Mesh = Книги_сеткой(стопка) };
            _книги.AddChild(сетка);
            _стопки.Add(сетка);
        }
        Книги_на_полу = Предмет.Вокруг(_книги, new Aabb(new Vector3(-0.1f, 0, -КнигиВТумбе.ВДОЛЬ), new Vector3(0.36f, 0.45f, 2 * КнигиВТумбе.ВДОЛЬ)), 0.05f, "книги_на_полу");
        Книги_вид();
    }

    /// <summary>Сколько стопок сожжено — столько и пропало, с ближней к проходу.</summary>
    public int Книг_взято
    {
        get => _книг_взято;
        set
        {
            _книг_взято = value;
            Книги_вид();
        }
    }

    private void Тумба_разобрана(bool нет)
    {
        _тумбы_нет = нет;
        Книги_вид();
    }

    /// <summary>Книги видно в открытой тумбе и на полу; за закрытыми дверцами их не рисуют.</summary>
    private void Книги_вид()
    {
        if (_книги is null || !IsInstanceValid(_книги))
            return;
        bool на_ходу = _ход_тумбы?.IsRunning() == true;
        _книги.Visible = _тумбы_нет || Тумба_открыта || на_ходу;
        _книги.Position = _книги.Position with { Y = (_на_дрова.TryGetValue("тумба", out var т) ? т.опора.Position.Y : _книги.Position.Y) - (_тумбы_нет ? КнигиВТумбе.ДНО : 0f) };
        for (int i = 0; i < _стопки.Count; i++)
            _стопки[i].Visible = i < _стопки.Count - _книг_взято;
        if (Книги_на_полу is { } п)
            п.Активен = _тумбы_нет && _книг_взято < _стопки.Count;
    }

    /// <summary>Распахнуть или закрыть дверцы тумбы.</summary>
    public void Тумба_дверцы(bool открыть)
    {
        if (Тумба_открыта == открыть || _дверцы_тумбы.Count == 0 || _тумбы_нет)
            return;
        Тумба_открыта = открыть;
        _ход_тумбы?.Kill();
        _ход_тумбы = CreateTween().SetParallel();
        foreach (var (петля, знак) in _дверцы_тумбы)
            _ход_тумбы.TweenProperty(петля, "rotation_degrees:y", открыть ? знак * 104f : 0f, открыть ? 0.5f : 0.4f)
                      .SetTrans(Tween.TransitionType.Sine).SetEase(открыть ? Tween.EaseType.Out : Tween.EaseType.In);
        _ход_тумбы.Chain().TweenCallback(Callable.From(() =>
        {
            _ход_тумбы = null;
            Книги_вид();
        }));
        Звуки.Сыграть(this, открыть ? "дверь_открыть" : "дверь_закрыть", -23f, 2f, 0.06f);
        Книги_вид();
    }

    private static StandardMaterial3D? _книжный;

    /// <summary>Книги стопки одной сеткой: коленкор обложек и корешка, бумага с трёх сторон, полоска.</summary>
    private static ArrayMesh Книги_сеткой(IEnumerable<КнигиВТумбе.Книга> книги)
    {
        var с = new SurfaceTool();
        с.Begin(Mesh.PrimitiveType.Triangles);
        с.SetMaterial(_книжный ??= new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 0.9f });
        int точек = 0;
        void Грань(Transform3D т, Vector3 а, Vector3 б, Vector3 в, Vector3 г, Color цвет)
        {
            var н = т.Basis * (в - а).Cross(б - а).Normalized();         // обход по часовой снаружи
            foreach (var п in new[] { а, б, в, г })
            {
                с.SetNormal(н);
                с.SetColor(цвет);
                с.AddVertex(т * п);
            }
            foreach (int i in new[] { 0, 1, 2, 0, 2, 3 })
                с.AddIndex(точек + i);
            точек += 4;
        }
        void Короб(Transform3D т, Vector3 р, Color обложка, Color бумага, bool лежит)
        {
            Vector3 V(float x, float y, float z) => new(x * р.X / 2, y * р.Y / 2, z * р.Z / 2);
            // корешок — к дверцам (+X); обложки — по толщине
            Color поY = лежит ? обложка : бумага, поZ = лежит ? бумага : обложка;
            Грань(т, V(1, 1, 1), V(1, 1, -1), V(1, -1, -1), V(1, -1, 1), обложка);
            Грань(т, V(-1, 1, -1), V(-1, 1, 1), V(-1, -1, 1), V(-1, -1, -1), бумага);
            Грань(т, V(-1, 1, -1), V(1, 1, -1), V(1, 1, 1), V(-1, 1, 1), поY);
            Грань(т, V(-1, -1, 1), V(1, -1, 1), V(1, -1, -1), V(-1, -1, -1), поY);
            Грань(т, V(-1, 1, 1), V(1, 1, 1), V(1, -1, 1), V(-1, -1, 1), поZ);
            Грань(т, V(1, 1, -1), V(-1, 1, -1), V(-1, -1, -1), V(1, -1, -1), поZ);
        }
        var бумага = new Color("#cdbf9c");
        var тиснение = new Color("#c9a860");
        foreach (var к in книги)
        {
            var т = new Transform3D(Basis.FromEuler(new Vector3(0, Mathf.DegToRad(к.рыск), 0)), new Vector3(к.x, к.y, к.z));
            var обложка = new Color(КнигиВТумбе.ОБЛОЖКИ[к.цвет]);
            var р = к.лежит ? new Vector3(к.глубина, к.толщина, к.высота) : new Vector3(к.глубина, к.высота, к.толщина);
            Короб(т, р - new Vector3(0, к.лежит ? 0.0012f : 0, к.лежит ? 0 : 0.0012f), обложка, бумага, к.лежит);
            if (!к.полоска)
                continue;
            // две полоски тиснения поперёк корешка, в миллиметре от него
            foreach (float где in new[] { 0.30f, 0.38f })
            {
                float x = р.X / 2 + 0.001f, д = к.высота * где, ш = к.толщина * 0.40f, п = 0.004f;
                if (к.лежит)
                    Грань(т, new(x, ш, д + п), new(x, ш, д - п), new(x, -ш, д - п), new(x, -ш, д + п), тиснение);
                else
                    Грань(т, new(x, д + п, ш), new(x, д + п, -ш), new(x, д - п, -ш), new(x, д - п, ш), тиснение);
            }
        }
        return с.Commit();
    }
}
