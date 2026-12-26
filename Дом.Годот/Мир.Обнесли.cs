// Своя квартира после налёта (26.12.2026; правило — `Дом.Экран.Обнесли`): компьютера нет, шкаф и холодильник
// нараспашку, одежда и посуда на полу, стул опрокинут. Стул можно поднять, шкаф — закрыть: одежда вернётся
// на место; к утру прибрано само. Зовётся после `Разобранное`: та каждый раз ставит посуду на стол.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    private Обнесено _обнесено;
    private bool _шкаф_настежь;
    private readonly HashSet<string> _лежат = new(StringComparer.Ordinal);
    private readonly Dictionary<Node3D, Transform3D> _стояло = new();

    /// <summary>Опрокинуто ли: стул или табурет лежит, пока не подняли.</summary>
    public bool Лежит(string id) => _лежат.Contains(id);

    /// <summary>Поставить опрокинутое на ножки. false — и так стоит.</summary>
    public bool Поднять(string id)
    {
        if (!_лежат.Remove(id))
            return false;
        if (Опора_дров(id) is { } опора)
            Вернуть_стоя(опора);
        return true;
    }

    public void Обнесённое(Обнесено что)
    {
        bool разгром = что == Обнесено.РАЗГРОМ;
        if (что != _обнесено)
        {
            foreach (string id in _лежат.ToList())
                Поднять(id);
            if (разгром)
                foreach (string id in Обнесли.НА_ПОЛУ)
                    _лежат.Add(id);
            Шкаф_настежь(разгром);
            Холодильник_настежь(разгром);
            _обнесено = что;
        }
        if (_ноутбук is { } н && IsInstanceValid(н))
            н.Visible = Обнесли.Компьютер_цел(что);
        if (_шкаф_куча is { } куча && IsInstanceValid(куча) && _шкаф is { } шкаф)
        {
            bool перед = _шкаф_настежь && шкаф.Visible;      // разобран на дрова — куча на его месте (`Шкаф_разобран`)
            куча.Visible = перед || !шкаф.Visible;
            куча.Position = шкаф.Position + (перед ? шкаф.Basis * new Vector3(Обнесли.КУЧА_ВПЕРЁД, 0, 0) : Vector3.Zero);
        }
        if (!_на_дрова.TryGetValue("стол", out var стол) || !IsInstanceValid(стол.опора))
            return;
        var пол = стол.опора.Position;
        var к = _на_дрова.TryGetValue("стул", out var стул) && IsInstanceValid(стул.опора) ? Стоя(стул.опора).Origin - пол : Vector3.Back;
        к = (к with { Y = 0 }).Normalized();
        foreach (string id in _лежат)
            if (Опора_дров(id) is { Visible: true } опора)
                Опрокинуть(опора, к);
        foreach (var (посуда, _) in стол.посуда)
        {
            if (!IsInstanceValid(посуда) || посуда == _ноутбук)
                continue;
            var где = Обнесли.ПОСУДА.FirstOrDefault(п => посуда.Name.ToString().StartsWith("мебель_" + п.что, StringComparison.Ordinal));
            if (!разгром || где.что is null || !стол.опора.Visible)
            {
                if (_стояло.Remove(посуда, out var было))
                    посуда.Basis = было.Basis;              // место ей уже вернула `Разобранное`
                continue;
            }
            var стоя = Стоя(посуда);
            var вбок = new Vector3(к.Z, 0, -к.X);
            посуда.Transform = Transform3D.Identity;
            var рамка = Рамка_сцены(посуда);
            var поза = где.боком ? new Basis(к, Mathf.Pi / 2) * стоя.Basis : стоя.Basis;
            посуда.Transform = На_пол(поза, рамка, (пол + к * где.вперёд + вбок * где.вбок) with { Y = пол.Y });
        }
    }

    /// <summary>Как вещь стояла до налёта: первый раз — запомнить.</summary>
    private Transform3D Стоя(Node3D вещь)
    {
        if (!_стояло.TryGetValue(вещь, out var стоя))
            _стояло[вещь] = стоя = вещь.Transform;
        return стоя;
    }

    private void Вернуть_стоя(Node3D вещь)
    {
        if (IsInstanceValid(вещь) && _стояло.Remove(вещь, out var стоя))
            вещь.Transform = стоя;
        foreach (var т in IsInstanceValid(вещь) ? вещь.FindChildren("*", "StaticBody3D", true, false) : new())
            ((StaticBody3D)т).CollisionLayer = вещь.Visible ? Хранилище.СЛОЙ_МЕБЕЛИ : 0u;
    }

    /// <summary>Набок, спинкой прочь от стола. Не твёрдая: лежит по колено, а проход узкий.</summary>
    private void Опрокинуть(Node3D вещь, Vector3 прочь)
    {
        var стоя = Стоя(вещь);
        вещь.Transform = Transform3D.Identity;
        var рамка = Рамка_сцены(вещь);
        вещь.Transform = На_пол(new Basis(Vector3.Up.Cross(прочь).Normalized(), Mathf.Pi / 2) * стоя.Basis, рамка, стоя.Origin);
        foreach (var т in вещь.FindChildren("*", "StaticBody3D", true, false))
            ((StaticBody3D)т).CollisionLayer = 0u;
    }

    /// <summary>Повёрнутую вещь — нижним краем на пол, серединой рамки над <paramref name="где"/>.</summary>
    private static Transform3D На_пол(Basis поза, Aabb рамка, Vector3 где)
    {
        var р = new Transform3D(поза, Vector3.Zero) * рамка;
        var середина = р.Position + р.Size / 2;
        return new Transform3D(поза, где - new Vector3(середина.X, р.Position.Y - 0.005f, середина.Z));
    }

    /// <summary>Дверцы — разом, без хода и звука; сами не закроются (`Шкаф_кадр`), и не твёрдые: между шкафом
    /// и кроватью открытые насовсем стали бы загородкой.</summary>
    private void Шкаф_настежь(bool да)
    {
        if (_шкаф_настежь == да)
            return;
        _шкаф_настежь = да;
        _шкаф_ход?.Kill();
        _шкаф_ход = null;
        Шкаф_открыт = да;
        foreach (var (петля, знак, форма) in _шкаф_дверцы)
        {
            if (!IsInstanceValid(петля))
                continue;
            петля.Rotation = петля.Rotation with { Y = да ? знак * Mathf.DegToRad(ШкафСОдеждой.ОТКРЫТА) : 0f };
            форма.Disabled = true;
        }
        Шкаф_показать();
    }

    /// <summary>Дверца брошена открытой; откроет и закроет сам — дальше как всегда.</summary>
    private void Холодильник_настежь(bool да)
    {
        if (_дверца_петля is not { } петля || !IsInstanceValid(петля) || _нутро is not { } нутро)
            return;
        _дверца_ход?.Kill();
        петля.Rotation = петля.Rotation with { Y = да ? -_дверца_знак * Mathf.DegToRad(ДВЕРЦА_ГРАДУСОВ) : 0f };
        нутро.Visible = да;
        foreach (var з in new[] { _запас_утро, _запас_остаток, _запас_покупки })
            if (з is not null)
                з.Visible = false;
        if (_запас_свой is { } св)
            св.Visible = да;
        if (_лампочка_холодильника is { } л)
            л.Visible = да && _холодильник_ток;
    }
}
