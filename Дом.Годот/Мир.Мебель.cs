// Мебель автора в своей квартире (просьба автора 30.11.2026: «расставь новые
// модели»). Модели — `модели/мебель/*.glb` (текстуры и размер в метрах —
// `конвейер/мебель_текстуры.py`); где что стоит, говорят гнёзда заготовки
// квартиры: `стол`, `шкаф`, `тумба`, `генератор` — место и поворот; пишет их
// `конвейер/дом_в_игру.py` в `квартира_двушка.tscn`. Кровать встаёт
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
                               Vector3? вписать = null, bool твёрдо = true, string? папка = null)
    {
        string путь = (папка ?? МЕБЕЛЬ) + файл + ".glb";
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
        return (Точка(с, lx, Пол(Этаж(_своя)) + ly, z), с);
    }

    /// <summary>Рамка видимых сеток сцены в её собственных осях.</summary>
    internal static Aabb Рамка_сцены(Node3D сцена)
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

    /// <summary>Мебель по гнезду заготовки: стол с посудой, стул, табурет, шкаф,
    /// тумба, генератор. true — гнездо мебельное и обработано. Бочки в квартире
    /// больше нет (автор 09.12.2026: «зачем в помещении бочка?»).</summary>
    private bool Мебель_по_гнезду(string имя, float с, float lx, float z, float y, float поворот)
    {
        var где = Точка(с, lx, y, z);
        float угол = с * поворот;
        switch (имя)
        {
            case "стол":
                if (Мебель_в_мир("table", null, где, угол) is { } стол)
                {
                    var опора_стола = _последняя_мебель!;
                    // посуда на столешнице: доска, тарелка, кружка — в осях стола
                    var база = Basis.FromEuler(new Vector3(0, Mathf.DegToRad(угол), 0));
                    float верх = y + стол.Size.Y;
                    var посуда = new List<Node3D>();
                    foreach (var (файл, dx, dz, свой) in new (string, float, float, float)[]
                             { ("cutting_board", 0.0f, -0.35f, 80), ("plate", 0.1f, 0.15f, 0), ("cup", -0.2f, 0.45f, 30) })
                        if (Мебель_в_мир(файл, null, где with { Y = верх } + база * new Vector3(dx, 0, dz),
                                         угол + свой, твёрдо: false) is not null)
                            посуда.Add(_последняя_мебель!);
                    // мебель своей квартиры — на дрова (`Мир.Дрова.cs`)
                    На_дрова("стол", опора_стола, стол, посуда);
                }
                return true;
            // стул и табурет автора (30.11) — у стола; лицом к столу
            case "стул":
                if (Мебель_в_мир("chair", null, где, угол) is { } стул)
                    На_дрова("стул", _последняя_мебель!, стул);
                return true;
            case "табурет":
                if (Мебель_в_мир("stool", null, где, угол + 12) is { } табурет)
                    На_дрова("табурет", _последняя_мебель!, табурет);
                return true;
            case "шкаф":
                Шкаф_поставить(где, угол);          // с одеждой (`Мир.Шкаф.cs`)
                return true;
            case "тумба":
                Тумба_поставить(где, угол);         // с книгами (`Мир.Тумба.cs`)
                return true;
            case "генератор":
                if (Мебель_в_мир("generator", null, где, угол) is { } генератор)
                {
                    _построено.Add((_последняя_мебель!, к => к.генератор));
                    Короб_генератора(где, угол, генератор);
                }
                return true;
        }
        return false;
    }

    // Что в квартире видно, только когда построено (план ночи 30.11, блок 6):
    // буржуйка, плитка на её месте, пока её нет, генератор, плёнка и одеяло
    // на окнах по слоям утепления. Каждое — со своим условием по комнате.
    private readonly List<(Node3D что, System.Func<Дом.Экран.Комната, bool> видно)> _построено = new();

    /// <summary>Показать построенное по комнате; твёрдость — только у видимого.</summary>
    private void Построенное(Дом.Экран.Комната к)
    {
        Вода_в_ведре(к);
        if (_печь is not null)
        {
            _печь.Visible = к.печь;
            _печь.CollisionLayer = к.печь ? 1u : 0u;
        }
        Укрепления_мест(к);
        foreach (var (что, видно) in _построено)
        {
            if (!GodotObject.IsInstanceValid(что))
                continue;
            bool да = видно(к);
            что.Visible = да;
            foreach (var н in что.FindChildren("*", "StaticBody3D", true, false))
                ((StaticBody3D)н).CollisionLayer = да ? Хранилище.СЛОЙ_МЕБЕЛИ : 0u;
        }
    }

    /// <summary>У печи: плитка на табурете (пока буржуйки нет) и сковорода —
    /// на буржуйке или на плитке, смотря что стоит.</summary>
    private void Плитка_и_сковорода(float с, float lx, float z, float y, bool газом = false, float печь_рыск = 0f)
    {
        // газовая плита на кухне — плитки на табурете нет; сковорода на конфорке
        // ставится после плиты (`Сковорода_на_плиту`)
        if (!газом && Мебель_в_мир("hotplate", null, Точка(с, lx, y, z), с * 90) is { } плитка)
        {
            _построено.Add((_последняя_мебель!, к => !к.печь));
            if (Мебель_в_мир("pan", null, Точка(с, lx, y + плитка.Size.Y, z), с * 30, твёрдо: false) is not null)
                _построено.Add((_последняя_мебель!, к => !к.печь));
        }
        // на буржуйке — на конфорке крышки (`печь_кодом.py`), ручкой назад-влево: сзади справа труба;
        // по повороту самой печи — она не зеркалится
        var вперёд = new Basis(Vector3.Up, Mathf.DegToRad(печь_рыск)) * new Vector3(-0.03f, 0, 0.065f);
        if (Мебель_в_мир("pan", null, Точка(с, lx, y + ВЕРХ_ПЕЧИ, z) + вперёд, 120 + печь_рыск, твёрдо: false) is not null)
            _построено.Add((_последняя_мебель!, к => к.печь));
    }

    // Дверь квартиры автора (`Door.fbx` → `door_apartment.glb`, план ночи 30.11,
    // блок 7): плита с дерматином на гвоздиках. Цвет состояния двери (копоть,
    // голые доски, пусто) ложится на текстуру оттенком, а не заливкой.
    private Mesh? _дверь_меш;
    private Aabb _дверь_рамка;
    private Texture2D? _дерматин;
    private bool _дверь_грузили;

    /// <summary>Оттенок двери: с текстурой — множитель к дерматину (живут —
    /// как есть, пусто — пыльно, копоть — черно, разобрана — до дерева);
    /// без неё — прежняя заливка.</summary>
    private Color Тон_двери(Color заливка)
    {
        Дверь_загрузить();
        if (_дерматин is null)
            return заливка;
        return заливка == КОПОТЬ ? new Color(0.28f, 0.25f, 0.22f)
             : заливка == ГОЛО ? new Color(1.25f, 1.05f, 0.85f)
             : заливка == ПУСТО ? new Color(0.72f, 0.72f, 0.75f)
             : Colors.White;
    }

    private void Дверь_загрузить()
    {
        if (_дверь_грузили)
            return;
        _дверь_грузили = true;
        string путь = МЕБЕЛЬ + "door_apartment.glb";
        if (ResourceLoader.Exists(путь) && GD.Load<PackedScene>(путь)?.Instantiate() is Node3D сцена)
        {
            if (сцена.FindChildren("*", "MeshInstance3D", true, false).FirstOrDefault() is MeshInstance3D mi && mi.Mesh is { } м)
            {
                _дверь_меш = м;
                _дверь_рамка = м.GetAabb();
            }
            сцена.Free();
        }
        if (ResourceLoader.Exists(МЕБЕЛЬ + "door_leather.jpg"))
            _дерматин = GD.Load<Texture2D>(МЕБЕЛЬ + "door_leather.jpg");
        if (_дверь_меш is null)
            _дерматин = null;
    }

    /// <summary>Створка двери квартиры — сеткой автора в размер коробки.</summary>
    private void Створка_дверью(MeshInstance3D? створка, Vector3 размер, StandardMaterial3D краска)
    {
        Дверь_загрузить();
        if (створка is null || _дверь_меш is null || _дерматин is null)
            return;
        var р = _дверь_рамка.Size;
        var масштаб = new Vector3(размер.X / р.X, размер.Y / р.Y, размер.Z / р.Z);
        створка.Mesh = _дверь_меш;
        створка.Scale = масштаб;
        створка.Position += -_дверь_рамка.GetCenter() * масштаб;
        краска.AlbedoTexture = _дерматин;
    }

    /// <summary>Середина проёма — посреди стены; ось батареи — от лица стены, низ — от пола, м.</summary>
    private const float ПОЛСТЕНЫ = 0.11f, БАТАРЕЯ_ОТ_СТЕНЫ = 0.20f, БАТАРЕЯ_НИЗ = 0.12f;

    /// <summary>Где батарея своей комнаты — для звука (`ДомУзел.Фон.cs`).</summary>
    public Vector3? Батарея_где => _батарея_где;
    private Vector3? _батарея_где;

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
        {
            Заиндеветь((MeshInstance3D)н);
            _стёкла_окна.Add((MeshInstance3D)н);
            _стёкла_своих.Add((MeshInstance3D)н);      // лбом к стеклу — чище (`Мир.ДымВдали.cs`)
        }
        // батарея — у стены изнутри: торцевая стена — в конце квартиры по X,
        // фасадная — по Z, внутрь к середине дома
        var где = new У_окна(с, lx, z, вдоль_z).Точка(ПОЛСТЕНЫ + БАТАРЕЯ_ОТ_СТЕНЫ, y + БАТАРЕЯ_НИЗ, 0);
        Мебель_в_мир("radiator", "5 section", где, вдоль_z ? с * 90 : 0);
        _батарея_где = где;                     // журчит и трещит отсюда (блок 51)
        Подоконник_доской(new У_окна(с, lx, z, вдоль_z), ширина, y);
        Утепление_окна(с, z, lx, ширина, y, вдоль_z);
        return true;
    }

    /// <summary>Подоконник: доска в краске рамы от рамы до кромки над батареей (F2 01.01.2027: «вместо подоконника — текстура
    /// пола»). Твёрдой не бывает: у окна стоят вплотную и лезут через него.</summary>
    private void Подоконник_доской(У_окна стена, float ширина, float y)
    {
        const float ОТ = Дом.Экран.Отделка.ПОДОКОННИК_ОТ, ДО = Дом.Экран.Отделка.ПОДОКОННИК_ДО, Т = Дом.Экран.Отделка.ПОДОКОННИК_ТОЛЩИНА;
        // верх — на волос выше кладки, чтобы не рябило
        Меш(Краска_подоконника(), стена.Размер(ДО - ОТ, Т, ширина + Дом.Экран.Отделка.ПОДОКОННИК_УШИ * 2),
            стена.Точка((ОТ + ДО) / 2, y + ПОДОКОННИК + 0.003f - Т / 2, 0)).Name = "подоконник";
    }

    private StandardMaterial3D? _краска_подоконника;

    /// <summary>Та же краска, что на раме; кладётся по миру — у коробки своей развёртки под неё нет.</summary>
    private StandardMaterial3D Краска_подоконника()
    {
        if (_краска_подоконника is not null)
            return _краска_подоконника;
        if (GD.Load<PackedScene>(МЕБЕЛЬ + "window.glb")?.Instantiate() is Node3D сцена && Взять(сцена)?.Duplicate() is StandardMaterial3D м)
        {
            (м.Uv1Triplanar, м.Uv1WorldTriplanar, м.Uv1Scale) = (true, true, Vector3.One);
            return _краска_подоконника = м;
        }
        return _краска_подоконника = Материал(new Color("#d9d4c6"), 0.5f);
    }

    /// <summary>Утепление окна: с первого слоя — плёнка изнутри, с третьего —
    /// старое одеяло, прибитое поверх верхней половины.</summary>
    private void Утепление_окна(float с, float z, float lx, float ширина, float y, bool вдоль_z)
    {
        float высота = ПЕРЕМЫЧКА - ПОДОКОННИК;
        Vector3 внутрь = вдоль_z ? new Vector3(-с, 0, 0) : new Vector3(0, 0, z < 0 ? 1 : -1);
        var середина = Точка(с, lx, y + ПОДОКОННИК + высота / 2, z);
        Vector3 Размер(float ш, float в, float т) => вдоль_z ? new Vector3(т, в, ш) : new Vector3(ш, в, т);
        var плёнка = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = Размер(ширина + 0.1f, высота + 0.1f, 0.004f) },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color(0.92f, 0.94f, 0.95f, 0.38f),
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                Roughness = 0.3f,
            },
            Position = середина + внутрь * 0.15f,
        };
        AddChild(плёнка);
        int окно = _окно_номер;                 // каждое окно — само по себе (№ 34 27.12)
        _построено.Add((плёнка, к => к.Слоёв(окно) >= 1));
        var одеяло = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = Размер(ширина + 0.24f, высота * 0.62f, 0.03f) },
            MaterialOverride = Триплан("res://модели/мебель/bed_blanket_wool.jpg", 0.7f, 1.0f),
            Position = середина + внутрь * 0.18f + new Vector3(0, высота * 0.19f + 0.06f, 0),
        };
        AddChild(одеяло);
        _построено.Add((одеяло, к => к.Слоёв(окно) >= 3));

        // свои укрепления у окна (`Мир.Укрепления.cs`): доски, решётка, листы, настил, стойки
        Укрепления_окна(середина, внутрь, ширина, высота, вдоль_z, окно);

        // стены укреплены арматурой (ГДД 15, уровень 4): прутья по стене
        // вокруг окна — по два с боков в рост, два поперёк над и под ним
        var арматура = new Node3D { Name = "арматура" };
        _арматура_мат ??= new StandardMaterial3D { AlbedoColor = new Color("#3b3330"), Roughness = 0.6f, Metallic = 0.7f };
        var у_стены = Точка(с, lx, y, z) + внутрь * 0.13f;
        Vector3 Вдоль(float d) => вдоль_z ? new Vector3(0, 0, d) : new Vector3(d, 0, 0);
        foreach (float d in new[] { -ширина / 2 - 0.55f, -ширина / 2 - 0.25f, ширина / 2 + 0.25f, ширина / 2 + 0.55f })
            арматура.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.018f, ПОТОЛОК - 0.05f, 0.018f) },
                MaterialOverride = _арматура_мат,
                Position = у_стены + Вдоль(d) + new Vector3(0, (ПОТОЛОК - 0.05f) / 2, 0),
            });
        foreach (float в in new[] { ПОДОКОННИК - 0.25f, ПЕРЕМЫЧКА + 0.18f })
            арматура.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = Размер(ширина + 1.2f, 0.018f, 0.018f) },
                MaterialOverride = _арматура_мат,
                Position = у_стены + new Vector3(0, в, 0) + внутрь * 0.02f,
            });
        AddChild(арматура);
        _построено.Add((арматура, к => к.стены));
    }

    private StandardMaterial3D? _арматура_мат;

    // Инструменты, что лежат дома (ночь 30.11, блок 31): были только словами
    // у полки. Лежат на полу под полкой, вдоль неё, — моделями, как в руке.
    private Vector3? _под_полкой;
    private readonly List<Node3D> _инструменты_дома = new();
    private string _инструменты_дома_ключ = "";

    /// <summary>Положить под полку то, что лежит дома (ассеты по порядку).</summary>
    public void Инструменты_дома(IReadOnlyList<string> ассеты)
    {
        string ключ = string.Join("|", ассеты);
        if (ключ == _инструменты_дома_ключ && _инструменты_дома.All(GodotObject.IsInstanceValid))
            return;
        _инструменты_дома_ключ = ключ;
        foreach (var н in _инструменты_дома)
            if (GodotObject.IsInstanceValid(н))
                н.QueueFree();
        _инструменты_дома.Clear();
        if (_под_полкой is not { } низ)
            return;
        for (int i = 0; i < ассеты.Count; i++)
        {
            var вещь = Руки3D.Модель(ассеты[i]) ?? Руки3D.Заглушка(ассеты[i]);
            var опора = new Node3D
            {
                Name = "дома_" + ассеты[i],
                // вдоль полки (по Z), рядком поперёк неё
                Position = низ + new Vector3(-0.12f + 0.12f * (i % 3), 0, 0.1f * (i / 3)),
                RotationDegrees = new Vector3(90, 0, 0),
            };
            опора.AddChild(вещь);
            вещь.Position = new Vector3(0, -0.3f, 0);
            AddChild(опора);
            _инструменты_дома.Add(опора);
        }
    }

    /// <summary>Звукоизоляция генератора (ГДД 15, уровень 4): короб из фанеры
    /// вокруг него, без крышки — видно, что внутри гудит.</summary>
    private void Короб_генератора(Vector3 где, float угол, Aabb рамка)
    {
        var короб = new Node3D { Name = "короб_генератора", Position = где, RotationDegrees = new Vector3(0, угол, 0) };
        var фанера = Триплан("res://модели/мебель/table_veneer.jpg", 0.6f);
        float ш = рамка.Size.X + 0.12f, г = рамка.Size.Z + 0.12f, в = рамка.Size.Y + 0.08f;
        foreach (var (размер, место) in new (Vector3, Vector3)[]
                 {
                     (new Vector3(ш, в, 0.02f), new Vector3(0, в / 2, -г / 2)),
                     (new Vector3(ш, в, 0.02f), new Vector3(0, в / 2, г / 2)),
                     (new Vector3(0.02f, в, г), new Vector3(-ш / 2, в / 2, 0)),
                     (new Vector3(0.02f, в, г), new Vector3(ш / 2, в / 2, 0)),
                 })
            короб.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = размер }, MaterialOverride = фанера, Position = место });
        AddChild(короб);
        _построено.Add((короб, к => к.генератор && к.звукоизоляция));
    }

    // Буржуйка моделью (план ночи 30.11, блок 12; с 25.12 — две, `Мир.БуржуйкаДома.cs`):
    // твёрдость — прежняя коробка 0.55 × 0.75 × 0.45, модель кладётся в неё, а коробка
    // прячет свой меш. Поворот — по гнезду `печь`, дверцей в +Z. `Fire` — полоски
    // за щелями дверцы, светятся, пока топится.

    /// <summary>Огонь за щелями дверцы: топится — светится, нет — тёмен.</summary>
    private void Огонь_в_щелях(bool топится)
    {
        if (_огонь_в_щелях is null)
            return;
        _огонь_в_щелях.EmissionEnergyMultiplier = топится ? 2.8f : 0f;
        _огонь_в_щелях.AlbedoColor = топится ? new Color("#ff9a40") : new Color("#140c08");
    }

    // Ведро (план ночи 30.11, блок 14): вода в шкафу была только числом. Стоит под раковиной,
    // за дверцами (26.12, F2 № 11; прежде — у печи, перед батареей): прицел — `Мир.Кухня.cs`.
    // С 03.12 ведро — модель автора (`bucket.glb`, `конвейер/мебель_текстуры.py`):
    // оцинкованное, и в файле пять вёдер в одной точке — `bucket_0` пустое,
    // `bucket_1` … `bucket_4` от четверти до полного; вода у автора своя,
    // с текстурой (материал `water`). Видно одно — по запасу воды, тем же
    // правилом, что ведро словами (`Дом.Экран.Фон.Ведро_уровень`); в мороз ниже
    // нуля в комнате вода — лёд: тот же материал без ряби, светлый и матовый.
    private static readonly Color ЛЁД = new("#b8c8d0");
    private readonly List<MeshInstance3D> _вёдра = new();
    private StandardMaterial3D? _вода_мат;
    private Texture2D? _вода_рябь;
    private Color _вода_цвет = Colors.White;
    private float _вода_шерох = 0.1f;

    /// <summary>Ведро с водой — под раковиной.</summary>
    private void Ведро(Vector3 где)
    {
        _вёдра.Clear();
        _вода_мат = null;
        if (Мебель_в_мир("bucket", null, где, 15, твёрдо: false) is null)
            return;
        var опора = _последняя_мебель!;
        _вёдра.AddRange(опора.FindChildren("bucket_*", "MeshInstance3D", true, false).Cast<MeshInstance3D>()
                             .OrderBy(в => в.Name.ToString(), StringComparer.Ordinal));
        foreach (var в in _вёдра)
        {
            в.Visible = в == _вёдра[0];
            for (int i = 0; i < в.Mesh.GetSurfaceCount(); i++)
                if (в.Mesh.SurfaceGetMaterial(i) is StandardMaterial3D м && м.ResourceName == "water")
                {
                    // одна вода на все пять вёдер: лёд красится в одном месте
                    if (_вода_мат is null)
                    {
                        _вода_мат = (StandardMaterial3D)м.Duplicate();
                        _вода_рябь = м.AlbedoTexture;
                        _вода_цвет = м.AlbedoColor;
                        _вода_шерох = м.Roughness;
                    }
                    в.SetSurfaceOverrideMaterial(i, _вода_мат);
                }
        }
        if (_вёдра.Count == 0)
            GD.PrintErr("ведро: в bucket.glb нет вёдер bucket_0…bucket_4");
    }

    /// <summary>Ведро по запасу воды; в мороз — лёд.</summary>
    private void Вода_в_ведре(Дом.Экран.Комната к)
    {
        if (_вёдра.Count == 0)
            return;
        double воды = к.шкаф.FirstOrDefault(з => з.ресурс == "вода")?.сколько ?? 0;
        int какое = Math.Min(Дом.Экран.Фон.Ведро_уровень(воды), _вёдра.Count - 1);
        for (int i = 0; i < _вёдра.Count; i++)
            if (GodotObject.IsInstanceValid(_вёдра[i]))
                _вёдра[i].Visible = i == какое;
        if (_вода_мат is null)
            return;
        bool лёд = к.градусов < 0;
        _вода_мат.AlbedoTexture = лёд ? null : _вода_рябь;
        _вода_мат.AlbedoColor = лёд ? ЛЁД : _вода_цвет;
        _вода_мат.Roughness = лёд ? 0.6f : _вода_шерох;
    }
}
