// Трубы у батарей (26.12.2026, замечание автора № 10): стояк, две подводки «уткой», тройники,
// сгоны, кран на верхней подводке и гильзы у пола и потолка. Где стояк — `Дом.Экран/Стояк.cs`.
// Одно окно — одна сетка: труба по ломаной со скруглёнными углами; краска — та же, что на батарее.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    private StandardMaterial3D? _краска_батареи;
    private (float lx, float z)? _печь_гнездо;               // где стоит или встанет печь

    /// <summary>Краска с самой батареи — трубы красили той же кистью.</summary>
    private StandardMaterial3D Краска_батареи()
        => _краска_батареи ??= GD.Load<PackedScene>(МЕБЕЛЬ + "radiator.glb")?.Instantiate() is Node3D сцена && Взять(сцена) is { } м
            ? м : Материал(new Color("#d8d2bf"), 0.6f);

    private static StandardMaterial3D? Взять(Node3D сцена)
    {
        var м = сцена.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()
                     .Select(н => н.Mesh?.SurfaceGetMaterial(0)).OfType<StandardMaterial3D>().FirstOrDefault();
        сцена.Free();
        return м;
    }

    /// <summary>
    /// Трубы к батарее. <paramref name="оси"/> — середина батареи у лица стены на полу: X — вдоль
    /// стены, Z — в комнату. <paramref name="вбок"/> — стояк вдоль стены; <paramref name="низ"/> —
    /// низ батареи от пола, <paramref name="глубина"/> — её ось от стены, <paramref name="потолок"/> — от пола.
    /// </summary>
    private void Трубы_батареи(Transform3D оси, float вбок, float низ, float глубина, float потолок)
    {
        var с = new Трубы3D();
        int знак = вбок < 0 ? -1 : 1;
        const float R = Стояк.СТОЯК, r = Стояк.ПОДВОДКА, Z0 = Стояк.ОТ_СТЕНЫ;
        float верх_y = низ + Стояк.ВЫВОД_ВЕРХ, низ_y = низ + Стояк.ВЫВОД_НИЗ, конец = знак * (Стояк.ПОЛБАТАРЕИ - 0.004f);
        с.Труба(new[] { new Vector3(вбок, -0.01f, Z0), new Vector3(вбок, потолок + 0.01f, Z0) }, R);
        foreach (float y in new[] { 0f, потолок })                 // гильзы: труба проходит плиту в обрезке пошире
            с.Муфта(new Vector3(вбок, y, Z0), Vector3.Up, R + 0.007f, 0.05f);
        // «утка»: у батареи подводка отходит от стены к её оси. Тесно — отвод круче
        float ход = Mathf.Abs(вбок - конец), прямой = Mathf.Min(0.12f, ход * 0.3f), косой = Mathf.Min(глубина - Z0, ход * 0.45f);
        foreach (float y in new[] { верх_y, низ_y })
        {
            с.Труба(new[]
            {
                new Vector3(конец, y, глубина), new Vector3(конец + знак * прямой, y, глубина),
                new Vector3(конец + знак * (прямой + косой), y, Z0), new Vector3(вбок, y, Z0),
            }, r, сгиб: 0.045f);
            с.Муфта(new Vector3(вбок, y, Z0), Vector3.Up, R + 0.006f, 0.07f);                           // тройник на стояке
            с.Муфта(new Vector3(конец + знак * 0.012f, y, глубина), Vector3.Right, r + 0.011f, 0.024f, граней: 6);   // контргайка
        }
        // кран на верхней подводке: корпус, шток вверх и «барашек»
        float кран = конец + знак * Mathf.Min(0.062f, прямой * 0.62f);
        с.Муфта(new Vector3(кран, верх_y, глубина), Vector3.Right, r + 0.008f, 0.046f, граней: 8);
        с.Муфта(new Vector3(кран, верх_y + 0.030f, глубина), Vector3.Up, 0.0085f, 0.032f, граней: 8);
        с.Муфта(new Vector3(кран, верх_y + 0.050f, глубина), Vector3.Right, 0.0065f, 0.056f, граней: 6);
        AddChild(new MeshInstance3D { Name = "трубы_батареи", Mesh = с.Сетка(Краска_батареи()), Transform = оси });
    }

    /// <summary>Трубы под окном своей квартиры: стояк — в простенке, с той стороны, где
    /// у стены ничего не стоит.</summary>
    private void Трубы_под_окном(Заготовка з, У_окна стена, float y, float ширина)
    {
        if (Стояк.Где(ширина, Простенки(з, стена).от, Простенки(з, стена).до, У_стены(з, стена)) is not float вбок)
            return;
        var ноль = стена.Точка(ПОЛСТЕНЫ, y, 0);
        var вдоль = (стена.Точка(ПОЛСТЕНЫ, y, 1) - ноль).Normalized();
        var внутрь = (стена.Точка(ПОЛСТЕНЫ + 1, y, 0) - ноль).Normalized();
        // правая тройка: у зеркальной стороны дома «вдоль» смотрит в другую сторону
        float знак = вдоль.Cross(Vector3.Up).Dot(внутрь) > 0 ? 1 : -1;
        Трубы_батареи(new Transform3D(new Basis(вдоль * знак, Vector3.Up, внутрь), ноль), вбок * знак, БАТАРЕЯ_НИЗ, БАТАРЕЯ_ОТ_СТЕНЫ, ПОТОЛОК);
    }

    /// <summary>Что стоит вплотную к стене окна — вдоль неё от середины проёма: печь с кирпичом
    /// и кухня.</summary>
    private List<(float от, float до)> У_стены(Заготовка з, У_окна о)
    {
        var @out = new List<(float, float)>();
        void Вещь(float lx, float z, float полширины)
        {
            float вбок = о.вдоль_z ? z - о.z : lx - о.lx, по = о.вдоль_z ? о.lx - lx : (о.z - z) * Mathf.Sign(о.z);
            if (по is > -0.1f and < 0.6f)
                @out.Add((вбок - полширины, вбок + полширины));
        }
        if (_печь_гнездо is { } п)
            Вещь(п.lx, п.z, ТрубаПечи.КИРПИЧ_ПОЛОВИНА);
        var (хx, хz) = По_автору("холодильник", ХОЛОДИЛЬНИК_LX, ХОЛОДИЛЬНИК_Z);
        Вещь(хx, хz, 0.32f);
        // балконная дверь: стояк перед ней не открыть (F2 31.12, № 4)
        foreach (var (имя, где) in з.гнёзда)
            if (имя.StartsWith("балкон", StringComparison.Ordinal))
                Вещь(где.Origin.X, где.Origin.Z, где.Basis.Scale.X / 2);
        return @out;
    }
}

/// <summary>Трубы одной сеткой: по ломаной со скруглёнными углами и короткие муфты поверх.</summary>
internal sealed class Трубы3D
{
    private const float ЛИСТ = 0.35f;                        // метров краски на картинку
    private readonly SurfaceTool _с = new();
    private int _точек;

    public Трубы3D() => _с.Begin(Mesh.PrimitiveType.Triangles);

    public void Труба(IReadOnlyList<Vector3> путь, float r, float сгиб = 0f, int граней = 10)
        => Обвести(Скруглить(путь, сгиб), r, граней, гладко: true, торцы: false);

    /// <summary>Муфта, гайка, гильза: короткий цилиндр с торцами вокруг точки.</summary>
    public void Муфта(Vector3 где, Vector3 ось, float r, float длина, int граней = 10)
        => Обвести(new[] { где - ось * длина / 2, где + ось * длина / 2 }, r, граней, гладко: граней > 8, торцы: true);

    public ArrayMesh Сетка(Material м)
    {
        _с.SetMaterial(м);
        return _с.Commit();
    }

    /// <summary>Углы ломаной — дугой: по пять точек на сгиб.</summary>
    private static List<Vector3> Скруглить(IReadOnlyList<Vector3> п, float сгиб)
    {
        var @out = new List<Vector3> { п[0] };
        for (int i = 1; i + 1 < п.Count; i++)
        {
            Vector3 к = п[i - 1] - п[i], от = п[i + 1] - п[i];
            float д = Mathf.Min(сгиб, Mathf.Min(к.Length(), от.Length()) * 0.48f);
            if (д < 0.002f || к.Normalized().Dot(от.Normalized()) < -0.999f)
            {
                @out.Add(п[i]);
                continue;
            }
            Vector3 а = п[i] + к.Normalized() * д, б = п[i] + от.Normalized() * д;
            for (int k = 0; k <= 4; k++)
            {
                float t = k / 4f;
                @out.Add(а.Lerp(п[i], t).Lerp(п[i].Lerp(б, t), t));
            }
        }
        @out.Add(п[^1]);
        return @out;
    }

    private void Обвести(IReadOnlyList<Vector3> п, float r, int граней, bool гладко, bool торцы)
    {
        var вбок = Vector3.Zero;
        var кольца = new List<(Vector3 где, Vector3 а, Vector3 б, float длина)>();
        float путь = 0;
        for (int i = 0; i < п.Count; i++)
        {
            var ось = (п[Mathf.Min(i + 1, п.Count - 1)] - п[Mathf.Max(i - 1, 0)]).Normalized();
            if (i == 0)
                вбок = Mathf.Abs(ось.Y) > 0.9f ? Vector3.Right : Vector3.Up;
            вбок = (вбок - ось * вбок.Dot(ось)).Normalized();        // без закрутки: прежняя сторона, снятая с новой оси
            путь += i == 0 ? 0 : п[i].DistanceTo(п[i - 1]);
            кольца.Add((п[i], вбок, ось.Cross(вбок), путь));
        }
        Vector3 Луч(int i, float у) => кольца[i].а * Mathf.Cos(у) + кольца[i].б * Mathf.Sin(у);
        float Угол(float г) => г / граней * Mathf.Tau;
        for (int i = 0; i + 1 < кольца.Count; i++)
            for (int г = 0; г < граней; г++)
            {
                float у0 = Угол(г), у1 = Угол(г + 1), ум = Угол(г + 0.5f);
                void Т(int к, float у) => Точка(кольца[к].где + Луч(к, у) * r, Луч(к, гладко ? у : ум), new Vector2(у * r / ЛИСТ, кольца[к].длина / ЛИСТ));
                Т(i, у0); Т(i, у1); Т(i + 1, у1); Т(i + 1, у0);
                Четыре();
            }
        if (!торцы)
            return;
        foreach (int к in new[] { 0, кольца.Count - 1 })
        {
            var наружу = (п[к] - п[к == 0 ? 1 : к - 1]).Normalized();
            for (int г = 0; г < граней; г++)
            {
                float у0 = Угол(г), у1 = Угол(г + 1);
                Точка(п[к], наружу, new Vector2(0.5f, 0.5f));
                Точка(п[к] + Луч(к, к == 0 ? у1 : у0) * r, наружу, new Vector2(0.5f + Mathf.Cos(у0) * r / ЛИСТ, 0.5f));
                Точка(п[к] + Луч(к, к == 0 ? у0 : у1) * r, наружу, new Vector2(0.5f, 0.5f + Mathf.Sin(у1) * r / ЛИСТ));
                Точка(п[к], наружу, new Vector2(0.5f, 0.5f));
                Четыре();
            }
        }
    }

    private void Точка(Vector3 где, Vector3 нормаль, Vector2 uv)
    {
        _с.SetNormal(нормаль);
        _с.SetUV(uv);
        _с.AddVertex(где);
        _точек++;
    }

    /// <summary>Последние четыре точки — грань; снаружи обход по часовой, как у движка.</summary>
    private void Четыре()
    {
        int н = _точек - 4;
        foreach (int i in new[] { 0, 2, 1, 0, 3, 2 })
            _с.AddIndex(н + i);
    }
}
