// Сосед на пороге (ночь 03.12.2026; просьба автора — «чтобы NPC
// взаимодействовали с игроком правильно»). Позвонил или постучал, сосед
// открыл — а в проёме никого: дверь стояла закрытой, разговор шёл с ней
// и с лицом в окне, звучал только щелчок замка. Теперь створка
// приоткрывается наружу, на площадку (так открываются двери квартир
// в хрущёвке), за ней — тёмная прихожая, а в проёме стоит хозяин лицом
// к герою. Фигура носит имя «дверьN_id», как всякий у двери: прицел
// узнаёт её (`Прицел`), окно с её лицом держит её (`Слушает_героя`),
// говорит — кивает.
//
// За чужой дверью по-прежнему ничего не построено, и это правило: чужая
// комната — чужая правда. Прихожая — тёмный короб, видный только
// изнутри (рисуются обратные грани), так что фигура в нём видна,
// а что за ней — нет.
//
// Забитую досками дверь не распахивают: говорят через неё (обитая железом
// открывается, как всякая). Сосед, чья фигура уже стоит в мире
// (на площадке, во дворе), второй раз из двери не выходит.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    // на сколько открыта створка, градусы: наполовину (58°) она заслоняла
    // полпроёма тому, кто стоит перед дверью, — хозяина за ней не было видно
    private const float ПОРОГ_УГОЛ = 95f;
    private const float ПОРОГ_ОТКРЫТЬ = 0.45f;      // секунд на то, чтобы открыть
    private const float ПОРОГ_ЗАКРЫТЬ = 0.3f;       // и закрыть
    private const float ПОРОГ_ДАЛЕКО = 3.5f;        // отошёл дальше — дверь закрыли
    private const float ПОРОГ_ЖДЁТ = 6f;            // ждёт ответа на тему, без окна, не дольше

    /// <summary>Открытая на разговор дверь: чья, кто в проёме, исходное
    /// положение створки, твёрдость, петля и сторона, сколько стоит без окна.</summary>
    private sealed class Порог
    {
        public required ДверьКвартиры дверь;
        public required string id;
        public Сосед3D? фигура;
        public required Transform3D исход;
        public required uint слой;
        public required Vector3 петля;
        public required float угол;              // со знаком: наружу
        public float открыта;                    // 0…1
        public float без_окна;
        public Tween? ход;
    }

    private Порог? _порог;
    private MeshInstance3D? _прихожая;
    private StandardMaterial3D? _темно;

    /// <summary>Кто сейчас стоит на пороге своей двери — или null.</summary>
    public string? На_пороге_кто => _порог?.id;

    /// <summary>У какой двери — или null.</summary>
    public int? На_пороге_кв => _порог?.дверь.квартира;

    /// <summary>
    /// Сосед открыл дверь <paramref name="кв"/> на разговор: через
    /// <paramref name="через"/> секунд (столько идёт щелчок замка) створка
    /// приоткрывается, и он встаёт в проёме лицом к площадке. false —
    /// не встал: двери нет, она забита досками, его фигура уже в мире.
    /// </summary>
    public bool На_пороге(int кв, string id, string имя, float через)
    {
        if (_порог is { } было)
        {
            if (было.дверь.квартира == кв && было.id == id)
            {
                было.без_окна = 0;                // тот же разговор продолжается
                return true;
            }
            Закрыть_порог(сразу: true);
        }
        var д = _двери.FirstOrDefault(x => x.квартира == кв);
        if (д is null || !GodotObject.IsInstanceValid(д.узел) || кв == _своя)
            return false;
        // створка ещё ходит за вышедшим или вошедшим (`Мир.Створки.cs`) — на место сразу:
        // порог считает её исходное положение от закрытой
        if (_распахи.TryGetValue(кв, out var распах))
        {
            распах.ход?.Kill();
            Распах_убрать(распах);
        }
        // доски поперёк — дверь забита, говорят через неё; обитая железом
        // открывается, как всякая (доски под листом не видны и не держат)
        if (_укрепления.TryGetValue(кв, out var у)
            && GodotObject.IsInstanceValid(у.доски) && у.доски.Visible
            && !(GodotObject.IsInstanceValid(у.лист) && у.лист.Visible))
            return false;                         // забита — говорят через дверь
        if (Сосед_по_id(id) is not null)
            return false;                         // уже стоит в мире — второй из двери не выйдет
        var исход = д.узел.Transform;
        // петля — на ребре створки со стороны площадки (в_дом смотрит на площадку),
        // с той стороны, где по стене больше места до соседней двери
        float сторона = Сторона_петли(д);
        var петля = исход.Origin + new Vector3(д.в_дом * 0.07f, 0, сторона * 0.475f);
        _порог = new Порог
        {
            дверь = д,
            id = id,
            исход = исход,
            слой = д.узел.CollisionLayer,
            петля = петля,
            // свободный край — на −сторона·0.95 от петли; наружу (к в_дом) он уходит
            // при повороте вокруг вертикали на −в_дом·сторона
            угол = -д.в_дом * сторона * Mathf.DegToRad(ПОРОГ_УГОЛ),
        };
        var п = _порог;
        п.ход = CreateTween();
        п.ход.TweenInterval(Mathf.Max(0f, через));
        п.ход.TweenCallback(Callable.From(() => Выйти_на_порог(п, имя)));
        п.ход.TweenMethod(Callable.From<float>(к => Створка_порога(п, к)), 0f, 1f, ПОРОГ_ОТКРЫТЬ)
             .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
        return true;
    }

    /// <summary>
    /// Каждый кадр, пока дверь открыта: держат ли её — окно с лицом того,
    /// кто в проёме, или его ответ на тему ещё в пути, — и не ушёл ли
    /// герой. Не держат — закрыли. true — дверь в этом кадре закрылась
    /// (звук хлопка — у узла: он знает, чем звучит дверь).
    /// </summary>
    public bool Порог_кадр(double dt, Vector3 герой, bool окно, bool ждёт)
    {
        if (_порог is not { } п)
            return false;
        float до = (п.дверь.перед - герой) with { Y = 0 } is var к ? к.Length() : 0f;
        if (до > ПОРОГ_ДАЛЕКО)
            п.без_окна = ПОРОГ_ЖДЁТ;
        else if (окно)
            п.без_окна = 0;
        else
            п.без_окна += (float)dt;
        float можно = ждёт ? ПОРОГ_ЖДЁТ : 0.35f;
        if (п.без_окна < можно)
            return false;
        Закрыть_порог(сразу: false);
        return true;
    }

    /// <summary>Закрыть дверь на пороге: хозяин уходит в квартиру, створка
    /// встаёт на место, твёрдость возвращается. Новая жизнь — сразу.</summary>
    public void Закрыть_порог(bool сразу)
    {
        if (_порог is not { } п)
            return;
        _порог = null;
        п.ход?.Kill();
        if (п.фигура is { } ф && GodotObject.IsInstanceValid(ф))
            ф.QueueFree();
        if (сразу || !GodotObject.IsInstanceValid(п.дверь.узел))
        {
            Створка_порога(п, 0f);
            return;
        }
        var ход = CreateTween();
        ход.TweenMethod(Callable.From<float>(к => Створка_порога(п, к)), п.открыта, 0f, ПОРОГ_ЗАКРЫТЬ)
           .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
    }

    /// <summary>Створка на долю <paramref name="к"/> открытия: поворот вокруг петли.
    /// Пока открыта — без твёрдости (наружу она встаёт поперёк площадки,
    /// где стоит герой), прихожая — за ней.</summary>
    private void Створка_порога(Порог п, float к)
    {
        if (!GodotObject.IsInstanceValid(п.дверь.узел))
            return;
        п.открыта = к;
        var поворот = new Basis(Vector3.Up, п.угол * к);
        var и = п.исход;
        п.дверь.узел.Transform = new Transform3D(поворот * и.Basis, п.петля + поворот * (и.Origin - п.петля));
        п.дверь.узел.CollisionLayer = к > 0.001f ? 0u : п.слой;
        if (_прихожая is not null && GodotObject.IsInstanceValid(_прихожая))
            _прихожая.Visible = к > 0.001f && _порог == п;
    }

    /// <summary>Створка тронулась — хозяин в проёме, за ним темно.</summary>
    private void Выйти_на_порог(Порог п, string имя)
    {
        if (_порог != п || !GodotObject.IsInstanceValid(п.дверь.узел))
            return;
        var д = п.дверь;
        var место = п.исход.Origin;
        float пол = место.Y - 1.05f;
        // прихожая — короб за проёмом, видный только изнутри
        _темно ??= new StandardMaterial3D
        {
            AlbedoColor = new Color(0.045f, 0.038f, 0.034f),
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            CullMode = BaseMaterial3D.CullModeEnum.Front,
        };
        if (_прихожая is null || !GodotObject.IsInstanceValid(_прихожая))
        {
            _прихожая = new MeshInstance3D
            {
                Name = "прихожая",
                Mesh = new BoxMesh { Size = new Vector3(1.6f, 2.2f, 1.3f) },
                MaterialOverride = _темно,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            AddChild(_прихожая);
        }
        _прихожая.Position = new Vector3(место.X - д.в_дом * (0.07f + 0.8f), пол + 1.1f, место.Z);
        _прихожая.Visible = true;
        // хозяин — в проёме, чуть за порогом, лицом на площадку
        var ф = Сосед3D.Собрать(п.id, имя, Пальто(п.id), new Color("#8a6f56"));
        ф.Без_шапки();                            // дома — без шапки
        _соседи ??= Узел("соседи");
        _соседи.AddChild(ф);
        var где = new Vector3(место.X - д.в_дом * 0.32f, пол, место.Z);
        ф.Встать(где, -90f * д.в_дом, $"дверь{д.квартира}_{п.id}", твёрдый: true);
        п.фигура = ф;
    }

    /// <summary>С какой стороны петля: со стороны дальше от соседней двери
    /// на той же стене и этаже — туда створке есть куда открыться.</summary>
    private float Сторона_петли(ДверьКвартиры д)
    {
        var я = д.узел.Transform.Origin;
        ДверьКвартиры? сосед = null;
        float ближе = float.MaxValue;
        foreach (var о in _двери)
        {
            if (о == д || !GodotObject.IsInstanceValid(о.узел))
                continue;
            var т = о.узел.Transform.Origin;
            if (Mathf.Sign(т.X) != Mathf.Sign(я.X) || Mathf.Abs(т.Y - я.Y) > 1f)
                continue;
            float d = Mathf.Abs(т.Z - я.Z);
            if (d < ближе)
            {
                ближе = d;
                сосед = о;
            }
        }
        return сосед is null ? 1f : Mathf.Sign(я.Z - сосед.узел.Transform.Origin.Z) is var з && з != 0 ? з : 1f;
    }

    /// <summary>Фигура на пороге — для поиска по id и прицела.</summary>
    private Сосед3D? Фигура_на_пороге
        => _порог?.фигура is { } ф && GodotObject.IsInstanceValid(ф) && ф.IsInsideTree() ? ф : null;
}
