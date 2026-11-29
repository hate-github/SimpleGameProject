// Комната мебели — стенд, а не игра: посмотреть мебель автора с текстурами
// там, где она будет стоять, — в комнате панельного дома, в настоящих
// размерах, при ровном свете и при игровом.
//
// Модели — `модели/мебель/*.glb`: их собрал Blender из FBX автора
// (`референсы/модели/с текстурами/`) — размер в метрах, развёртка заново,
// текстуры процедурные (`референсы/текстуры/процедурные/`). Каждую комната
// ставит по низу и середине её рамки, поэтому шкала файла неважна.
// Нет файла — на его месте ничего, и строка в журнал.
//
// Управление: щелчок — взять мышь (Esc — отпустить), мышь — смотреть,
// WASD — идти, Shift — быстрее, Q/E — ниже/выше; T — свет ровный или как
// в игре (лампочка под потолком); P — пиксели, как в игре; H — подписи;
// R — крутить мебель на месте. Открыть: сцена `мебель.tscn`, в редакторе — F6.

using Godot;

namespace Дом.Годот;

public partial class Мебель : Node3D
{
    private const string ПАПКА = "res://модели/мебель/";

    // комната: от стены до стены по X и Z, высота — как в панельке
    private const float Ш = 5.0f, Г = 4.4f, В = 2.6f;
    private const float ПОДОКОННИК = 0.85f;
    private const float ДВЕРЬ_X = 1.3f;           // где дверь в передней стене

    private Camera3D _глаза = null!;
    private float _рыск, _тангаж;
    private Godot.Environment _среда = null!;
    private DirectionalLight3D _солнце = null!;
    private OmniLight3D _лампочка = null!;
    private ПиксельUI _пиксели = null!;
    private Label _подсказка = null!;
    private bool _игровой, _крутить;
    private readonly List<Node3D> _опоры = new();
    private readonly List<Label3D> _подписи = new();

    public override void _Ready()
    {
        Свет();
        Комната();

        float л = -Ш / 2, п = Ш / 2, зад = -Г / 2, перёд = Г / 2;
        // окно в задней стене, под ним батарея на семь секций
        Поставить("window", null, new Vector3(0, ПОДОКОННИК, зад + 0.05f), 0, "окно");
        Поставить("radiator", "7 section", new Vector3(0, 0.12f, зад + 0.2f), 0, "батарея, 7 секций");
        // кровать вдоль левой стены, у изголовья — тумба
        Поставить("bed", null, new Vector3(л + 0.45f, 0, 0.45f), 0, "кровать");
        Поставить("nightstand", null, new Vector3(л + 0.33f, 0, зад + 0.65f), 0, "тумба");
        // шкаф у правой стены, дверцами в комнату
        Поставить("closet", null, new Vector3(п - 0.27f, 0, -0.9f), 180, "шкаф");
        // вторая батарея — на правой стене у двери
        Поставить("radiator", "5 section", new Vector3(п - 0.2f, 0.12f, 1.2f), 90, "батарея, 5 секций");
        var стол = Поставить("table", null, new Vector3(0.5f, 0, 0.6f), 90, "стол");
        Поставить("barrel", null, new Vector3(-0.9f, 0, перёд - 0.5f), 20, "бочка");
        // дверь — в передней стене, справа; посуда — на столе
        Поставить("door", null, new Vector3(ДВЕРЬ_X, 0, перёд - 0.05f), 90, "дверь");
        float верх = стол?.Size.Y ?? 0.75f;
        Поставить("cutting_board", null, new Vector3(0.0f, верх, 0.55f), 80, "доска");
        Поставить("plate", null, new Vector3(0.45f, верх, 0.35f), 0, "тарелка");
        Поставить("cup", null, new Vector3(0.5f, верх, 0.85f), 30, "кружка");
        Поставить("pan", null, new Vector3(0.95f, верх, 0.7f), -60, "сковорода");
        // стул и табурет (30.11) — у стола
        Поставить("chair", null, new Vector3(-0.15f, 0, 0.6f), 90, "стул");
        Поставить("stool", null, new Vector3(0.5f, 0, 1.25f), 170, "табурет");

        _глаза = new Camera3D { Position = new Vector3(0.3f, 1.6f, перёд - 0.4f), Fov = 75 };
        AddChild(_глаза);
        _рыск = 0;
        _тангаж = -0.15f;

        var слой = new CanvasLayer();
        AddChild(слой);
        _пиксели = new ПиксельUI { Visible = false };
        _пиксели.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        слой.AddChild(_пиксели);
        _подсказка = new Label { Position = new Vector2(12, 8) };
        _подсказка.AddThemeColorOverride("font_color", new Color("#e8e2d0"));
        _подсказка.AddThemeColorOverride("font_shadow_color", Colors.Black);
        слой.AddChild(_подсказка);
        Подсказка();
    }

    // ------------------------------------------------------------ комната

    private void Комната()
    {
        var пол = Краска("#5a4632", 0.85f);
        var стена = Краска("#8e9a8a", 0.95f);        // казённая зелёная краска
        var потолок = Краска("#c9c6bc", 0.95f);
        float л = -Ш / 2, зад = -Г / 2;
        Плита(пол, new Vector3(Ш, 0.1f, Г), new Vector3(0, -0.05f, 0));
        Плита(потолок, new Vector3(Ш, 0.1f, Г), new Vector3(0, В + 0.05f, 0));
        Плита(стена, new Vector3(0.1f, В, Г), new Vector3(л - 0.05f, В / 2, 0));
        Плита(стена, new Vector3(0.1f, В, Г), new Vector3(-л + 0.05f, В / 2, 0));
        // передняя стена — с проёмом под дверь (её рамка — у модели, она повёрнута)
        var дверь = Рамка_файла("door");
        float дш = дверь?.Size.Z ?? 1.05f, дв = дверь?.Size.Y ?? 2.05f;
        float лево = ДВЕРЬ_X - дш / 2 - л, право = -л - (ДВЕРЬ_X + дш / 2);
        Плита(стена, new Vector3(лево, В, 0.1f), new Vector3(л + лево / 2, В / 2, -зад + 0.05f));
        Плита(стена, new Vector3(право, В, 0.1f), new Vector3(-л - право / 2, В / 2, -зад + 0.05f));
        Плита(стена, new Vector3(дш, В - дв, 0.1f), new Vector3(ДВЕРЬ_X, дв + (В - дв) / 2, -зад + 0.05f));
        // задняя стена — с проёмом под окно: рамка окна меряется у модели
        var окно = Рамка_файла("window");
        float ош = окно?.Size.X ?? 0.92f, ов = окно?.Size.Y ?? 1.5f;
        float бок = (Ш - ош) / 2;
        Плита(стена, new Vector3(бок, В, 0.1f), new Vector3(л + бок / 2, В / 2, зад - 0.05f));
        Плита(стена, new Vector3(бок, В, 0.1f), new Vector3(-л - бок / 2, В / 2, зад - 0.05f));
        Плита(стена, new Vector3(ош, ПОДОКОННИК, 0.1f), new Vector3(0, ПОДОКОННИК / 2, зад - 0.05f));
        float верх = ПОДОКОННИК + ов;
        Плита(стена, new Vector3(ош, В - верх, 0.1f), new Vector3(0, верх + (В - верх) / 2, зад - 0.05f));
    }

    private void Плита(StandardMaterial3D м, Vector3 размер, Vector3 где)
        => AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = размер }, MaterialOverride = м, Position = где });

    private static StandardMaterial3D Краска(string цвет, float шерох)
        => new() { AlbedoColor = new Color(цвет), Roughness = шерох };

    // ------------------------------------------------------------ свет

    private void Свет()
    {
        _среда = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color("#b9c3cc"),          // пасмурное небо за окном
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
        };
        AddChild(new WorldEnvironment { Environment = _среда });
        _солнце = new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-35, 20, 0),
            ShadowEnabled = true,
            LightColor = new Color("#fff4e6"),
        };
        AddChild(_солнце);
        _лампочка = new OmniLight3D
        {
            Position = new Vector3(0, В - 0.3f, 0),
            LightColor = new Color("#ffe0b0"),
            OmniRange = 7f,
            ShadowEnabled = true,
        };
        AddChild(_лампочка);
        Освещение();
    }

    /// <summary>Ровный свет — рассмотреть текстуру; игровой — как в квартире
    /// героя: тусклый рассеянный и лампочка под потолком (числа — из
    /// `Обстановка3D` и `Мир`, при доме под током).</summary>
    private void Освещение()
    {
        _среда.AmbientLightColor = _игровой ? new Color("#5a6068") : new Color("#d8d8d8");
        _среда.AmbientLightEnergy = _игровой ? 0.39f : 0.55f;
        _среда.FogEnabled = _игровой;
        _среда.FogDensity = 0.016f;
        _среда.FogLightColor = new Color("#6a7078");
        _солнце.LightEnergy = _игровой ? 0.2f : 1.0f;
        _лампочка.LightEnergy = _игровой ? 1.25f : 0.4f;
    }

    // ------------------------------------------------------------ мебель

    /// <summary>
    /// Поставить модель (или одну её часть по имени — в файле батарей их две)
    /// низом на точку <paramref name="где"/>, серединой рамки на неё же,
    /// повернув на <paramref name="поворот"/> градусов; над ней — подпись
    /// с размером в метрах.
    /// </summary>
    private Aabb? Поставить(string файл, string? часть, Vector3 где, float поворот, string подпись)
    {
        var сцена = Загрузить(файл);
        if (сцена is null)
            return null;
        var опора = new Node3D { Name = подпись, Position = где, RotationDegrees = new Vector3(0, поворот, 0) };
        AddChild(опора);
        опора.AddChild(сцена);
        if (часть is not null)
            foreach (var н in сцена.FindChildren("*", "MeshInstance3D", true, false))
                ((Node3D)н).Visible = н.Name.ToString().Contains(часть, StringComparison.OrdinalIgnoreCase);
        var р = Рамка(сцена);
        сцена.Position = new Vector3(-(р.Position.X + р.Size.X / 2), -р.Position.Y, -(р.Position.Z + р.Size.Z / 2));
        var метка = new Label3D
        {
            Text = $"{подпись}\n{р.Size.X:0.00} × {р.Size.Z:0.00} × {р.Size.Y:0.00} м",
            Position = new Vector3(0, р.Size.Y + (р.Size.Y < 0.3f ? 0.08f : 0.25f), 0),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            // посуда мелкая и стоит тесно — подписи у неё мельче, иначе налезают
            PixelSize = р.Size.Y < 0.3f ? 0.0012f : 0.0025f,
            FontSize = 28,
            OutlineSize = 6,
            NoDepthTest = true,
        };
        опора.AddChild(метка);
        _опоры.Add(опора);
        _подписи.Add(метка);
        return р;
    }

    private static Node3D? Загрузить(string файл)
    {
        string путь = ПАПКА + файл + ".glb";
        if (!ResourceLoader.Exists(путь))
        {
            GD.PrintErr($"[мебель] нет модели {путь}");
            return null;
        }
        return GD.Load<PackedScene>(путь).Instantiate<Node3D>();
    }

    /// <summary>Рамка видимых сеток в осях самой сцены модели.</summary>
    private static Aabb Рамка(Node3D сцена)
    {
        Aabb? р = null;
        foreach (var н in сцена.FindChildren("*", "MeshInstance3D", true, false))
        {
            var mi = (MeshInstance3D)н;
            if (!mi.Visible)
                continue;
            // путь от сетки до корня модели: тот же, что и в мире
            var т = Transform3D.Identity;
            for (Node? у = mi; у is not null && у != сцена; у = у.GetParent())
                if (у is Node3D у3)
                    т = у3.Transform * т;
            var а = т * mi.GetAabb();
            р = р is { } r ? r.Merge(а) : а;
        }
        return р ?? new Aabb(Vector3.Zero, Vector3.One * 0.1f);
    }

    private static Aabb? Рамка_файла(string файл)
    {
        var сцена = Загрузить(файл);
        if (сцена is null)
            return null;
        var р = Рамка(сцена);
        сцена.Free();
        return р;
    }

    // ------------------------------------------------------------ управление

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            Input.MouseMode = Input.MouseModeEnum.Captured;
        else if (e is InputEventMouseMotion м && Input.MouseMode == Input.MouseModeEnum.Captured)
        {
            _рыск -= м.Relative.X * 0.003f;
            _тангаж = Mathf.Clamp(_тангаж - м.Relative.Y * 0.003f, -1.4f, 1.4f);
        }
        else if (e is InputEventKey { Pressed: true, Echo: false } к)
        {
            switch (к.Keycode)
            {
                case Key.Escape:
                    Input.MouseMode = Input.MouseModeEnum.Visible;
                    break;
                case Key.T:     // клавиша: комната мебели — стенд, не игра
                    _игровой = !_игровой;
                    Освещение();
                    break;
                case Key.P:     // клавиша: комната мебели — стенд, не игра
                    _пиксели.Visible = !_пиксели.Visible;
                    break;
                case Key.H:     // клавиша: комната мебели — стенд, не игра
                    foreach (var п in _подписи)
                        п.Visible = !п.Visible;
                    break;
                case Key.R:     // клавиша: комната мебели — стенд, не игра
                    _крутить = !_крутить;
                    break;
            }
            Подсказка();
        }
    }

    public override void _Process(double delta)
    {
        float d = (float)delta;
        _глаза.Rotation = new Vector3(_тангаж, _рыск, 0);
        var ход = Vector3.Zero;
        if (Input.IsKeyPressed(Key.W)) ход.Z -= 1;     // клавиша: комната мебели — стенд, не игра
        if (Input.IsKeyPressed(Key.S)) ход.Z += 1;     // клавиша: комната мебели — стенд, не игра
        if (Input.IsKeyPressed(Key.A)) ход.X -= 1;     // клавиша: комната мебели — стенд, не игра
        if (Input.IsKeyPressed(Key.D)) ход.X += 1;     // клавиша: комната мебели — стенд, не игра
        float вверх = (Input.IsKeyPressed(Key.E) ? 1 : 0) - (Input.IsKeyPressed(Key.Q) ? 1 : 0);     // клавиша: комната мебели — стенд, не игра
        float скорость = Input.IsKeyPressed(Key.Shift) ? 5f : 2f;
        var вперёд = new Basis(Vector3.Up, _рыск) * ход.Normalized();
        _глаза.Position += (вперёд + Vector3.Up * вверх) * скорость * d;
        if (_крутить)
            foreach (var о in _опоры)
                о.RotateY(0.6f * d);
    }

    private void Подсказка()
        => _подсказка.Text = "щелчок — мышь, Esc — отпустить · WASD, Shift, Q/E — ходить\n"
                             + $"T — свет: {(_игровой ? "как в игре" : "ровный")} · P — пиксели: {(_пиксели.Visible ? "да" : "нет")}"
                             + $" · H — подписи · R — крутить: {(_крутить ? "да" : "нет")}";
}
