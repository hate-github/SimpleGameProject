// Своя квартира обжита (план ночи 02.12.2026, блок 1). Мебель и печь в ней
// были, а стены голые — хрущёвку выдаёт не мебель, а то, что висит:
//
//   ковёр — над кроватью или напротив окна (`конвейер/квартира_стены.py`);
//   ходики — над столом, стрелки по часам героя, маятник качается (`Ходики`);
//   отрывной календарь — рядом, листок по дню героя (`Дом.Экран.Календарь`).
//
// Места — по заготовке квартиры (ближняя однушка и дальняя двушка), в её
// местной системе (`Точка`): ближняя — ковёр на стене у шахты, часы и календарь
// на стене за столом; дальняя — ковёр в спальне у изголовья, часы и календарь
// на кухне над столом. Своя квартира пересобирается с миром — и вещи с ней.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    /// <summary>Где что висит: точка (lx, y, z) в местной системе
    /// заготовки и куда смотрит — вдоль +lx (стена у шахты) или вдоль +z.</summary>
    private readonly record struct НаСтене(float lx, float y, float z, bool вдоль_lx);

    private static readonly (НаСтене ковёр, НаСтене часы, НаСтене календарь) БЛИЖНЯЯ_СТЕНЫ = (
        new НаСтене(1.33f + 0.015f, 1.5f, -1.75f, true),
        new НаСтене(4.85f, 1.85f, -3.637f + Ходики.ОТ_СТЕНЫ, false),
        new НаСтене(4.05f, 1.5f, -3.637f + 0.012f, false));

    private static readonly (НаСтене ковёр, НаСтене часы, НаСтене календарь) ДАЛЬНЯЯ_СТЕНЫ = (
        new НаСтене(5.0f, 1.45f, 3.363f + 0.015f, false),
        new НаСтене(0.003f + Ходики.ОТ_СТЕНЫ, 1.85f, 4.4f, true),
        new НаСтене(0.003f + 0.012f, 1.5f, 3.85f, true));

    /// <summary>Календарь и ходики под прицелом — подсказку ставит узел.</summary>
    public Предмет? Календарь_предмет { get; private set; }
    public Предмет? Ходики_предмет { get; private set; }

    private Ходики? _ходики;
    private Label3D? _лист_число;
    private Label3D? _лист_месяц;
    private Label3D? _лист_неделя;
    private int _лист_день = int.MinValue;

    /// <summary>Повесить на стены своей квартиры ковёр, часы и календарь.</summary>
    private void Стены_квартиры(float с, float y, bool дальняя)
    {
        var (ковёр, часы, календарь) = дальняя ? ДАЛЬНЯЯ_СТЕНЫ : БЛИЖНЯЯ_СТЕНЫ;
        float Рыск(НаСтене н) => н.вдоль_lx ? с * 90 : 0;

        // ковёр: картинка 10 × 7, полтора метра шириной — до двух
        if (ResourceLoader.Exists("res://модели/квартира/ковёр.jpg"))
        {
            var т = GD.Load<Texture2D>("res://модели/квартира/ковёр.jpg");
            float ширина = дальняя ? 2.0f : 1.8f;
            AddChild(new MeshInstance3D
            {
                Name = "ковёр",
                Mesh = new QuadMesh { Size = new Vector2(ширина, ширина * т.GetHeight() / т.GetWidth()) },
                Position = Точка(с, ковёр.lx, y + ковёр.y, ковёр.z),
                RotationDegrees = new Vector3(0, Рыск(ковёр), 0),
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoTexture = т,
                    Roughness = 1.0f,
                    TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps,
                },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }

        _ходики = new Ходики
        {
            Name = "ходики",
            Position = Точка(с, часы.lx, y + часы.y, часы.z),
            RotationDegrees = new Vector3(0, Рыск(часы), 0),
        };
        AddChild(_ходики);

        // календарь: картонка, на ней стопка листков; верхний — сегодняшний
        var лист = new Node3D
        {
            Name = "календарь",
            Position = Точка(с, календарь.lx, y + календарь.y, календарь.z),
            RotationDegrees = new Vector3(0, Рыск(календарь), 0),
        };
        AddChild(лист);
        лист.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.26f, 0.4f, 0.006f) },
            Position = new Vector3(0, 0.02f, -0.006f),
            MaterialOverride = Материал(new Color("#7a2e26"), 0.9f),
        });
        лист.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.21f, 0.24f, 0.012f) },
            Position = new Vector3(0, -0.035f, 0),
            MaterialOverride = Материал(new Color("#ece6d6"), 0.95f),
        });
        // под прицелом — что на листке и на циферблате (слова ставит узел)
        Календарь_предмет = Предмет.Вокруг(лист, new Aabb(new Vector3(-0.13f, -0.18f, -0.01f), new Vector3(0.26f, 0.4f, 0.03f)), 0.08f, "календарь");
        Ходики_предмет = Предмет.Вокруг(_ходики, new Aabb(new Vector3(-0.15f, -0.17f, -0.07f), new Vector3(0.3f, 0.4f, 0.08f)), 0.08f, "ходики");
        _лист_месяц = Строка_листка(лист, 0.14f, "#f2e6c8", 32, 0.0018f);      // по картонке над стопкой
        _лист_число = Строка_листка(лист, -0.02f, "#1e1a18", 96, 0.0016f);
        _лист_неделя = Строка_листка(лист, -0.125f, "#7a2e26", 28, 0.0011f);
        _лист_день = int.MinValue;
    }

    private static Label3D Строка_листка(Node3D лист, float y, string цвет, int шрифт, float пиксель)
    {
        var л = new Label3D
        {
            Position = new Vector3(0, y, 0.0075f),
            Modulate = new Color(цвет),
            FontSize = шрифт,
            PixelSize = пиксель,
            OutlineSize = 0,
            Shaded = true,
            DoubleSided = false,
            AlphaCut = Label3D.AlphaCutMode.Discard,
        };
        лист.AddChild(л);
        return л;
    }

    private Vector3? _окно_комнаты;
    private AudioStreamPlayer3D? _ветер_в_окне;

    /// <summary>Свист в раме окна своей комнаты (`Дом.Экран.Фон.Сквозняк`):
    /// громкость в дБ или null — тихо. Плеер заводится, когда впервые свистит.</summary>
    public void Сквозняк(float? громкость)
    {
        if (_окно_комнаты is not Vector3 где)
            return;
        if (_ветер_в_окне is not null && !IsInstanceValid(_ветер_в_окне))
            _ветер_в_окне = null;
        if (громкость is not float г)
        {
            _ветер_в_окне?.Stop();
            return;
        }
        _ветер_в_окне ??= Звуки.Точка(this, "ветер_в_окне", где, громкость: г, размер: 1.5f, дальше_не: 10f, петля: true);
        _ветер_в_окне.VolumeDb = г;
        if (!_ветер_в_окне.Playing)
            _ветер_в_окне.Play();
    }

    /// <summary>Что на листке календаря (проба).</summary>
    public string Календарь_словами()
        => _лист_число is null ? "нет" : $"{_лист_число.Text} {_лист_месяц?.Text}, {_лист_неделя?.Text}";

    /// <summary>Часы героя (от полуночи) и его день — стрелкам и календарю.</summary>
    public void Час_квартиры(double час, int день)
    {
        if (_ходики is null || !IsInstanceValid(_ходики))
            return;
        _ходики.Час(час);
        if (день == _лист_день || _лист_число is null)
            return;
        _лист_день = день;
        var л = Дом.Экран.Календарь.На_день(день);
        _лист_число!.Text = л.число.ToString(System.Globalization.CultureInfo.InvariantCulture);
        _лист_месяц!.Text = л.месяц;
        _лист_неделя!.Text = л.день_недели;
    }
}
