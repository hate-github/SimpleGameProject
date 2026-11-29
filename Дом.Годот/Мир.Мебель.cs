// Мебель автора в своей квартире (просьба автора 30.11.2026: «расставь новые
// модели»). Модели — `модели/мебель/*.glb` (текстуры и размер в метрах —
// `конвейер/мебель_текстуры.py`); где что стоит, говорят гнёзда заготовки
// квартиры: `стол`, `шкаф`, `тумба`, `бочка` — место и поворот, двигаются
// мышью в `квартира_ближняя.tscn` / `квартира_дальняя.tscn`. Кровать встаёт
// на место матраса, сковорода — на печь, посуда — на стол, рама с батареей —
// в каждое окно; их гнёзда уже были.
//
// Модель ставится низом и серединой рамки на гнездо, повёрнутая по гнезду
// (у правой стороны дома — зеркально). Твёрдость — коробкой по рамке на слое
// мебели: в неё упираются, а луч прицела сквозь неё видит, — иначе шкаф
// заслонял бы мысли печи и полки. Нет файла — ничего, и строка в журнал.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private const string МЕБЕЛЬ = "res://модели/мебель/";
    private Node3D? _последняя_мебель;      // что поставил последний вызов `Мебель_в_мир`

    /// <summary>
    /// Поставить модель мебели (или одну её часть по имени) низом на точку
    /// <paramref name="где"/>, повернув на <paramref name="поворот"/> градусов.
    /// <paramref name="вписать"/> — растянуть рамку модели ровно в этот размер
    /// (рама окна в проём). Возвращает рамку модели в её осях — или null.
    /// </summary>
    private Aabb? Мебель_в_мир(string файл, string? часть, Vector3 где, float поворот,
                               Vector3? вписать = null, bool твёрдо = true)
    {
        string путь = МЕБЕЛЬ + файл + ".glb";
        if (!ResourceLoader.Exists(путь) || GD.Load<PackedScene>(путь)?.Instantiate() is not Node3D сцена)
        {
            GD.PrintErr($"нет мебели {путь}");
            return null;
        }
        if (часть is not null)
            foreach (var н in сцена.FindChildren("*", "MeshInstance3D", true, false))
                ((Node3D)н).Visible = н.Name.ToString().Contains(часть, StringComparison.OrdinalIgnoreCase);
        var р = Рамка_сцены(сцена);
        var опора = new Node3D { Name = "мебель_" + файл, Position = где, RotationDegrees = new Vector3(0, поворот, 0) };
        AddChild(опора);
        _последняя_мебель = опора;
        var масштаб = Vector3.One;
        if (вписать is Vector3 в)
            масштаб = new Vector3(в.X / Mathf.Max(р.Size.X, 0.01f), в.Y / Mathf.Max(р.Size.Y, 0.01f),
                                  в.Z / Mathf.Max(р.Size.Z, 0.01f));
        var держатель = new Node3D { Scale = масштаб };
        опора.AddChild(держатель);
        держатель.AddChild(сцена);
        сцена.Position = new Vector3(-(р.Position.X + р.Size.X / 2), -р.Position.Y, -(р.Position.Z + р.Size.Z / 2));
        if (твёрдо)
        {
            var размер = р.Size * масштаб;
            var тело = new StaticBody3D
            {
                CollisionLayer = Хранилище.СЛОЙ_МЕБЕЛИ,
                Position = new Vector3(0, размер.Y / 2, 0),
            };
            тело.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = размер } });
            Поверхность.Пометить(тело, Поверхность.ДЕРЕВО);
            опора.AddChild(тело);
        }
        return new Aabb(р.Position * масштаб, р.Size * масштаб);
    }

    /// <summary>Точка в своей квартире по осям заготовки (проба): X вглубь
    /// от шахты, Y от пола этажа; и сторона дома (+1 / −1).</summary>
    public (Vector3 где, float сторона) В_своей_квартире(float lx, float ly, float z)
    {
        float с = Сторона(_своя);
        return (Точка(с, lx, ЭТАЖ * (Этаж(_своя) - 1) + ly, z), с);
    }

    /// <summary>Рамка видимых сеток сцены в её собственных осях.</summary>
    private static Aabb Рамка_сцены(Node3D сцена)
    {
        Aabb? р = null;
        foreach (var н in сцена.FindChildren("*", "MeshInstance3D", true, false))
        {
            var mi = (MeshInstance3D)н;
            if (!mi.Visible)
                continue;
            var т = Transform3D.Identity;
            for (Node? у = mi; у is not null && у != сцена; у = у.GetParent())
                if (у is Node3D у3)
                    т = у3.Transform * т;
            var а = т * mi.GetAabb();
            р = р is { } r ? r.Merge(а) : а;
        }
        return р ?? new Aabb(Vector3.Zero, Vector3.One * 0.1f);
    }

    /// <summary>Мебель по гнезду заготовки: стол с посудой, шкаф, тумба, бочка.
    /// true — гнездо мебельное и обработано.</summary>
    private bool Мебель_по_гнезду(string имя, float с, float lx, float z, float y, float поворот)
    {
        var где = Точка(с, lx, y, z);
        float угол = с * поворот;
        switch (имя)
        {
            case "стол":
                if (Мебель_в_мир("table", null, где, угол) is { } стол)
                {
                    // посуда на столешнице: доска, тарелка, кружка — в осях стола
                    var база = Basis.FromEuler(new Vector3(0, Mathf.DegToRad(угол), 0));
                    float верх = y + стол.Size.Y;
                    foreach (var (файл, dx, dz, свой) in new (string, float, float, float)[]
                             { ("cutting_board", 0.0f, -0.35f, 80), ("plate", 0.1f, 0.15f, 0), ("cup", -0.2f, 0.45f, 30) })
                        Мебель_в_мир(файл, null, где with { Y = верх } + база * new Vector3(dx, 0, dz),
                                     угол + свой, твёрдо: false);
                }
                return true;
            case "шкаф":
                Мебель_в_мир("closet", null, где, угол);
                return true;
            case "тумба":
                Мебель_в_мир("nightstand", null, где, угол);
                return true;
            case "бочка":
                Мебель_в_мир("barrel", null, где, угол + 20);
                return true;
        }
        return false;
    }

    /// <summary>
    /// Межкомнатные двери автора (план ночи 30.11, блок 3) — в каждый проём
    /// своей квартиры. Проёмы не прописаны: их находит сама заготовка — это
    /// перемычки, коробки обоев от двух метров до потолка; ширина проёма —
    /// длинная сторона перемычки. Модель — в рост проёма (пропорции свои,
    /// наличник шире проёма — так и бывает); створка открыта к стене на 90°,
    /// чтобы не мешала ходить, и твёрдости у двери нет.
    /// </summary>
    private void Двери_интерьера(Заготовка з, float с, float y)
    {
        int n = 0;
        foreach (var (имя, _, размер, где) in з.коробки)
        {
            float низ = где.Origin.Y - размер.Y / 2, верх = где.Origin.Y + размер.Y / 2;
            if (!имя.StartsWith("обои", StringComparison.Ordinal) || низ < 1.85f || верх > 2.7f)
                continue;
            bool вдоль_x = размер.X > размер.Z;
            float ширина = вдоль_x ? размер.X : размер.Z;
            if (ширина < 0.6f || ширина > 1.2f)
                continue;
            if (Дверь_в_проём(Точка(с, где.Origin.X, y, где.Origin.Z), низ, вдоль_x, n++ % 2 == 0))
                continue;
            return;                          // нет модели — и дальше не будет
        }
    }

    private bool Дверь_в_проём(Vector3 где, float высота, bool вдоль_x, bool налево)
    {
        string путь = МЕБЕЛЬ + "door.glb";
        if (!ResourceLoader.Exists(путь) || GD.Load<PackedScene>(путь)?.Instantiate() is not Node3D сцена)
            return false;
        var р = Рамка_сцены(сцена);
        float к = высота / Mathf.Max(р.Size.Y, 0.01f);
        // у модели проём идёт вдоль Z, створка тонкая по X; в стене вдоль X — повернуть
        var опора = new Node3D { Name = "дверь_комнаты", Position = где, RotationDegrees = new Vector3(0, вдоль_x ? 90 : 0, 0),
                                 Scale = Vector3.One * к };
        AddChild(опора);
        опора.AddChild(сцена);
        сцена.Position = new Vector3(-(р.Position.X + р.Size.X / 2), -р.Position.Y, -(р.Position.Z + р.Size.Z / 2));
        // створка и стекло — на петлю у края проёма, и открыть
        var створка = сцена.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>()
                           .Where(м => !м.Name.ToString().Contains("frame", StringComparison.OrdinalIgnoreCase)).ToList();
        if (створка.Count == 0)
            return true;
        Aabb? лист = null;
        foreach (var м in створка)
        {
            var а = м.Transform * м.GetAabb();
            лист = лист is { } л ? л.Merge(а) : а;
        }
        var л0 = лист!.Value;
        var петля = new Node3D
        {
            Position = new Vector3(л0.Position.X + л0.Size.X / 2, 0, налево ? л0.Position.Z : л0.End.Z),
            RotationDegrees = new Vector3(0, налево ? 90 : -90, 0),
        };
        сцена.AddChild(петля);
        foreach (var м in створка)
        {
            var т = м.Transform;
            сцена.RemoveChild(м);
            петля.AddChild(м);
            м.Transform = new Transform3D(т.Basis, т.Origin - петля.Position);
        }
        return true;
    }

    /// <summary>Рама окна в проём и батарея под ним, к стене изнутри.</summary>
    private bool Окно_мебелью(float с, float z, float lx, float ширина, float y, bool вдоль_z)
    {
        float высота = ПЕРЕМЫЧКА - ПОДОКОННИК;
        float угол = вдоль_z ? 90 : 0;
        if (Мебель_в_мир("window", null, Точка(с, lx, y + ПОДОКОННИК, z), угол,
                         вписать: new Vector3(ширина, высота, 0.09f), твёрдо: false) is null)
            return false;
        // стёкла рамы — под иней (`Мир.Иней.cs`)
        foreach (var н in _последняя_мебель!.FindChildren("*glass*", "MeshInstance3D", true, false))
            Заиндеветь((MeshInstance3D)н);
        // батарея — у стены изнутри: торцевая стена — в конце квартиры по X,
        // фасадная — по Z, внутрь к середине дома
        const float ПОЛСТЕНЫ = 0.11f, ГЛУБИНА = 0.16f;
        var где = вдоль_z
            ? Точка(с, lx - ПОЛСТЕНЫ - ГЛУБИНА - 0.04f, y + 0.12f, z)
            : Точка(с, lx, y + 0.12f, z + (z < 0 ? 1 : -1) * (ПОЛСТЕНЫ + ГЛУБИНА + 0.04f));
        Мебель_в_мир("radiator", "5 section", где, вдоль_z ? с * 90 : 0);
        return true;
    }
}
