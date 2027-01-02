// Дом вокруг своего подъезда (30.12.2026, автор: «чтобы был подвал у дома, была крыша… можно было бы зайти в чужой подъезд»):
// двери чужих квартир, лестницы, лампы, люки на крышу и своя лестница в подвал. Что видно и что можно — `Дом.Экран/ЧужиеПодъезды.cs`,
// места — из описи дома (`модели/дом/дом.json`, пишет `конвейер/дом_игре.py`), сетки — `Мир.ДомФайлом.cs`.
//
// Соседи сюда не ходят: сетка ходьбы кончается своим подъездом, а дверь подвала для неё закрыта бортом — их дорога в погреб прежняя,
// через неё, и она открывается им сама.

using System.Text.Json;
using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    /// <summary>Чужая дверь: ходит на петле, у неё — предмет с колесом.</summary>
    public sealed class ЧужаяДверь
    {
        public required Node3D петля;
        public required int кв;                 // 0 — дверь из тамбура в подвал
        public required string заперта;
        public required float была, настежь;    // градусы: как стоит в файле и как открыта
        public required StaticBody3D тело;
        public required Предмет предмет;
        public bool открыта;
        public Tween? ход;
    }

    private readonly Dictionary<int, ЧужаяДверь> _чужие_двери = new();
    private readonly List<Vector3> _чужие_лампы = new();
    private readonly List<OmniLight3D> _свет_рядом = new();
    private readonly List<StandardMaterial3D> _нити_рядом = new();
    private double _до_света;
    private const int СВЕТА_РЯДОМ = 5;
    private const float ДВЕРЬ_ЗА = 0.55f;

    public ЧужаяДверь? Чужая_дверь(int кв) => _чужие_двери.GetValueOrDefault(кв);

    /// <summary>Куда лезут по стремянке: снизу на крышу и обратно. Дело ставит узел (`ДомУзел.ЗаСтеной.cs`): переносит героя он.</summary>
    public List<(Предмет предмет, Vector3 куда, float рыск, bool вверх)> Люки { get; } = new();

    private void Чужие_подъезды(JsonElement опись)
    {
        _чужие_двери.Clear();
        _чужие_лампы.Clear();
        _свет_рядом.Clear();
        _нити_рядом.Clear();
        Люки.Clear();
        _до_света = 0;
        float[] Числа(JsonElement e) => e.EnumerateArray().Select(x => x.GetSingle()).ToArray();
        Vector3 Точка(JsonElement e) => Числа(e) is var v ? new Vector3(v[0], v[1], v[2]) : default;

        var твёрдо = new StaticBody3D { Name = "вещи_подъездов", CollisionLayer = Хранилище.СЛОЙ_МЕБЕЛИ, CollisionMask = 0 };
        AddChild(твёрдо, forceReadableName: true);
        foreach (var т in опись.GetProperty("твёрдо").EnumerateArray())
        {
            var v = Числа(т);
            твёрдо.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(v[3], v[4], v[5]) }, Position = new Vector3(v[0], v[1], v[2]), RotationDegrees = new Vector3(0, v[6], 0) });
        }
        int n = 0;
        foreach (var т in опись.GetProperty("скаты").EnumerateArray())
        {
            float Ч(string и) => т.GetProperty(и).GetSingle();
            float x0 = Ч("x0"), x1 = Ч("x1"), z0 = Ч("z0"), z1 = Ч("z1"), y0 = Ч("y0"), y1 = Ч("y1");
            var низ = y0 < y1 ? (y: y0, z: z0) : (y: y1, z: z1);
            var верх = y0 < y1 ? (y: y1, z: z1) : (y: y0, z: z0);
            Чужой_марш($"пандус_чужой{n++}", (x0 + x1) / 2, Mathf.Abs(x1 - x0), низ.y, низ.z, верх.y, верх.z, т.GetProperty("ступеней").GetInt32());
        }
        var перила = new StaticBody3D { Name = "перила_подъездов", CollisionLayer = СЛОЙ_ПЕРИЛ, CollisionMask = 0 };
        AddChild(перила, forceReadableName: true);
        foreach (var т in опись.GetProperty("перила").EnumerateArray())
        {
            var v = Числа(т);                                   // x, z0, z1, y0, y1 — стенка по краю марша
            var точки = new List<Vector3>();
            foreach (var (z, y) in new[] { (v[1], v[3]), (v[2], v[4]) })
                foreach (float x in new[] { v[0] - 0.03f, v[0] + 0.03f })
                    foreach (float в in new[] { 0f, 1f })
                        точки.Add(new Vector3(x, y + в, z));
            перила.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = точки.ToArray() } });
        }
        foreach (var т in опись.GetProperty("двери").EnumerateArray())
            Чужую_дверь_повесить(т, Точка(т.GetProperty("петля")));
        foreach (var т in опись.GetProperty("лампы").EnumerateArray())
            _чужие_лампы.Add(Точка(т));
        foreach (var т in опись.GetProperty("люки").EnumerateArray())
        {
            Vector3 низ = Точка(т.GetProperty("низ")), верх = Точка(т.GetProperty("верх"));
            var лаз = new Vector3(низ.X + 0.1f, 0, -2.05f);
            Люки.Add((Предмет.Вокруг(this, new Aabb(new Vector3(лаз.X - 0.3f, низ.Y + 0.4f, лаз.Z - 0.35f), new Vector3(0.6f, 2.1f, 0.5f)), 0f, $"люк_снизу{Люки.Count}"), верх, 180f, true));
            Люки.Add((Предмет.Вокруг(this, new Aabb(new Vector3(верх.X - 0.4f, верх.Y - 0.1f, лаз.Z - 0.4f), new Vector3(0.8f, 0.35f, 0.8f)), 0f, $"люк_сверху{Люки.Count}"),
                      низ + new Vector3(-0.2f, 0.05f, 0.15f), 90f, false));
        }
        for (int i = 0; i < СВЕТА_РЯДОМ; i++)
        {
            var нить = new StandardMaterial3D { AlbedoColor = new Color("#fff2d8"), EmissionEnabled = true, Emission = new Color("#ffd9a0"), EmissionEnergyMultiplier = 2.5f };
            var л = new OmniLight3D
            {
                Name = $"свет_рядом{i}", LightColor = new Color("#ffdca8"), LightEnergy = 0f, OmniRange = 7f, OmniAttenuation = 1.5f, Visible = false,
                LightCullMask = uint.MaxValue & ~(СЛОИ_КВАРТИРЫ | СЛОЙ_ЗАЛА),
            };
            л.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.045f, Height = 0.1f, RadialSegments = 10, Rings = 6 }, MaterialOverride = нить, Position = new Vector3(0, 0.1f, 0) });
            AddChild(л, forceReadableName: true);
            _свет_рядом.Add(л);
            _нити_рядом.Add(нить);
        }
    }

    /// <summary>Марш чужой лестницы: пандус, по которому идут, и ступени под стопы героя (`Марш_под`).</summary>
    private void Чужой_марш(string имя, float x, float ширина, float низ, float откуда, float верх, float куда, int ступеней)
    {
        float подъём = верх - низ, пробег = куда - откуда;
        _марши.Add(new Марш_(x, ширина, низ, откуда, куда, подъём, ступеней));
        Плита(имя, new Vector3(x, низ + подъём / 2 - 0.12f, откуда + пробег / 2), -Mathf.Atan2(подъём, пробег),
              new Vector3(ширина, 0.2f, Mathf.Sqrt(пробег * пробег + подъём * подъём)));
    }

    private void Чужую_дверь_повесить(JsonElement т, Vector3 петля)
    {
        int кв = т.GetProperty("кв").GetInt32();
        if (!_куски_дома.TryGetValue(кв switch { 0 => "дверь_подвала", < 0 => $"дверь_подвала{-кв}", _ => $"дверь{кв}" }, out var узел) || узел is not MeshInstance3D { Mesh: { } меш } || _чужие_двери.ContainsKey(кв))
            return;
        var ось = new Node3D { Name = $"петля_чужая{кв}", Position = петля };
        AddChild(ось, forceReadableName: true);
        узел.GetParent().RemoveChild(узел);
        ось.AddChild(узел);
        узел.Position = Vector3.Zero;                          // начало сетки — на петле (`дом_игре.py`)
        var а = меш.GetAabb();
        var тело = new StaticBody3D { Name = "створка", CollisionLayer = СЛОЙ_ДВЕРЕЙ, CollisionMask = 0 };
        тело.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = а.Size.Max(Vector3.One * 0.05f) }, Position = а.GetCenter() });
        ось.AddChild(тело);
        float сейчас = т.GetProperty("сейчас").GetSingle();
        var д = new ЧужаяДверь
        {
            петля = ось, кв = кв, заперта = т.GetProperty("заперта").GetString()!, была = сейчас, настежь = т.GetProperty("настежь").GetSingle(),
            тело = тело, предмет = Предмет.Вокруг(ось, а, 0.06f, $"чужая_дверь{кв}"), открыта = Mathf.Abs(сейчас) > 5f,
        };
        д.предмет.Подсказка = () => ЧужиеПодъезды.Дела(д.заперта, д.открыта).Count == 0 ? "" : Имя_чужой_двери(д);
        д.предмет.Колесо = () => ЧужиеПодъезды.Дела(д.заперта, д.открыта).Select(и => Дело_двери(д, и)).ToList();
        _чужие_двери[кв] = д;
    }

    private static string Имя_чужой_двери(ЧужаяДверь д) => д.кв <= 0 ? "дверь в подвал" : $"кв.{д.кв}";

    private КолесоUI.Дело Дело_двери(ЧужаяДверь д, string имя)
        => new(new ПунктКолеса(имя, имя == ЧужиеПодъезды.ПОСТУЧАТЬ ? "есть ли кто" : д.кв <= 0 ? "лестница вниз, к сараям" : "квартира"),
               имя == ЧужиеПодъезды.ПОСТУЧАТЬ ? () => Постучать_в_пустую(д) : () => Чужую_дверь(д, !д.открыта));

    /// <summary>Открыть или закрыть. Пока створка идёт, она не твёрдая: иначе толкает и запирает того, кто в проёме.</summary>
    public void Чужую_дверь(ЧужаяДверь д, bool открыть, bool сразу = false)
    {
        if (д.открыта == открыть)
            return;
        д.открыта = открыть;
        д.ход?.Kill();
        д.тело.CollisionLayer = 0;
        float угол = Mathf.DegToRad((открыть ? д.настежь : 0f) - д.была);
        if (сразу)
        {
            д.петля.Rotation = new Vector3(0, угол, 0);
            д.тело.CollisionLayer = СЛОЙ_ДВЕРЕЙ;
            return;
        }
        д.ход = CreateTween();
        д.ход.TweenProperty(д.петля, "rotation:y", угол, ДВЕРЬ_ЗА).SetTrans(Tween.TransitionType.Sine);
        д.ход.TweenCallback(Callable.From(() => д.тело.CollisionLayer = СЛОЙ_ДВЕРЕЙ));
        Звуки.Точка(this, открыть ? "дверь_открыть" : "дверь_закрыть", Середина_двери(д), -8f, 3f, 18f).Play();
    }

    public static Vector3 Середина_двери(ЧужаяДверь д) => д.предмет.GlobalPosition;

    /// <summary>За этой дверью никого: стук — и тишина.</summary>
    private void Постучать_в_пустую(ЧужаяДверь д) => Звуки.Точка(this, "стук_дерево", Середина_двери(д), -4f, 3f, 18f).Play();

    private Vector3? _порог_подвала;
    private bool _открыл_сосед;
    private double _никого_у_подвала;

    /// <summary>Сосед идёт в подвал или из него — дверь перед ним открывается, за ним закрывается; открытую героем не трогает.</summary>
    private void Дверь_подвала_соседу(double delta, Vector3 герой)
    {
        if (_порог_подвала is not Vector3 порог || Чужая_дверь(0) is not { } д)
            return;
        bool сосед = Сосед_у_порога(порог);
        if (сосед && !д.открыта)
        {
            Чужую_дверь(д, открыть: true);
            _открыл_сосед = true;
        }
        _никого_у_подвала = сосед || герой.DistanceTo(порог) < 1.7f ? 0 : _никого_у_подвала + delta;
        if (_открыл_сосед && д.открыта && _никого_у_подвала > 1.5)
            Чужую_дверь(д, открыть: false);
        _открыл_сосед &= д.открыта;
    }

    /// <summary>Своя лестница из тамбура в подвал: марш, а в проёме — дверь.</summary>
    private void Спуск_в_подвал()
    {
        _порог_подвала = null;
        if (_дом?.Гнездо("спуск") is not Transform3D г || _дом.Гнездо("дверь_подвала") is not Transform3D дверь)
        {
            GD.PrintErr("локация.tscn: нет гнезда «спуск» или «дверь_подвала»");
            return;
        }
        Короткий_марш("пандус_подвал", г, ступеней: 10, ширина: г.Basis.Scale.X);
        _порог_подвала = дверь.Origin;
    }

    /// <summary>Кадр: какие зоны видно и куда поставить свет.</summary>
    private void Дом_вокруг_кадр(double delta)
    {
        if (_герой_был is not Vector3 герой || _зоны.Count == 0)
            return;
        var где = ЧужиеПодъезды.Место(герой.X, герой.Y, герой.Z, Под_крышей_дома(герой));
        if (где != _зона_была)
        {
            _зона_была = где;
            foreach (var ((подъезд, этаж), узлы) in _зоны)
            {
                bool видно = ЧужиеПодъезды.Видно(подъезд, этаж, где, Стена_пробита);
                foreach (var у in узлы)
                    if (IsInstanceValid(у))
                        у.Visible = видно;
            }
            _до_света = 0;
        }
        if ((_до_света -= delta) > 0)
            return;
        _до_света = 0.2;
        Дверь_подвала_соседу(0.2, герой);
        // ламп в чужих подъездах под сотню, а светят пять ближних
        double ток = _свет_был < 0 ? 1.0 : _свет_был;
        var рядом = где.этаж == ЧужиеПодъезды.НЕТ ? new List<Vector3>()
            : _чужие_лампы.Where(л => л.Y > герой.Y - 1.2f && л.Y < герой.Y + 3.6f && л.DistanceTo(герой) < 13f && (ток >= 0.2 || ЧужиеПодъезды.Своя_сеть(л.Y)))
                          .OrderBy(л => л.DistanceSquaredTo(герой)).Take(СВЕТА_РЯДОМ).ToList();
        for (int i = 0; i < _свет_рядом.Count; i++)
        {
            var л = _свет_рядом[i];
            л.Visible = i < рядом.Count;
            if (!л.Visible)
                continue;
            л.Position = рядом[i] + Vector3.Down * 0.12f;
            bool подвал = ЧужиеПодъезды.Своя_сеть(рядом[i].Y);
            Не_сквозь_пол(л, подвал && ЧужиеПодъезды.Над_лампой(рядом[i].Y, герой.Y), ~(СЛОИ_КВАРТИРЫ | СЛОЙ_ЗАЛА));
            л.LightEnergy = ЧужиеПодъезды.Сила_лампы(рядом[i].X, рядом[i].Y, рядом[i].Z) * (подвал ? 1f : (float)(0.2 + 0.8 * ток));
            л.LightColor = new Color(подвал ? "#ffeed8" : "#ffdca8");
        }
        Лампы_подвала_кадр(герой, рядом.Count);
    }

    /// <summary>Своих подвальных ламп горит столько, чтобы вместе с чужими у героя их было не больше восьми: больше на одну
    /// сетку движок не берёт, а какие возьмёт — случай. Гаснут дальние — их не видно и так.</summary>
    private void Лампы_подвала_кадр(Vector3 герой, int чужих)
    {
        bool там = В_подвале(герой);
        int можно = ЧужиеПодъезды.Ламп_подвала(чужих, там, с_этажа: В_секции(герой) && герой.Y > С_ПЛОЩАДКИ);
        foreach (var л in _лампы)               // а лампы этажей из подвала не видны
            л.Visible = !там || л.Position.Y < Пол(1) + 1f;
        foreach (var л in _лампы_подвала)
        {
            float до = л.Position.DistanceSquaredTo(герой);
            int ближе = 0;
            foreach (var другая in _лампы_подвала)
                if (другая.Position.DistanceSquaredTo(герой) < до)
                    ближе++;
            л.Visible = ближе < можно;
            Не_сквозь_пол(л, ЧужиеПодъезды.Над_лампой(л.Position.Y, герой.Y), ~(СЛОИ_КВАРТИРЫ | СЛОЙ_ЗАЛА));
        }
    }

    /// <summary>
    /// Подвальная лампа, пока герой на этаже, светит только подвалу (F2 02.01.2027, № 17): теней у неё нет, и стены первого
    /// этажа горели снизу, сквозь пол. Спрятать и показать — движок пересчитает, на кого она светит.
    /// </summary>
    private static void Не_сквозь_пол(OmniLight3D л, bool герой_выше, uint всё)
    {
        uint надо = герой_выше ? СЛОЙ_ПОДВАЛА : всё;
        if (л.LightCullMask == надо)
            return;
        bool горит = л.Visible;
        л.Visible = false;
        л.LightCullMask = надо;
        л.Visible = горит;
    }

    /// <summary>Выше этого герой уже на площадке: сквозь дверь подвала ничего не видно.</summary>
    private const float С_ПЛОЩАДКИ = 0.7f;
}
