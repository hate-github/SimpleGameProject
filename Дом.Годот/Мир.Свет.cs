// Свет своей квартиры (01.01.2027, кубик автора: «заменить лампу, сделать переключатели на стенах»). Был один шнурок на всю
// квартиру и бумажный конус; теперь в зале люстра, а у каждой лампы — свой клавишный выключатель на стене
// (`Дом.Экран/ОбстановкаГероя.cs`). Есть ли ток, говорит дом; выключатель только гасит. Голые лампочки кухни, прихожей и
// спальни ставит `Мир.Отделка.cs`, мигание сети — `Мир.Мигание.cs`.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    private sealed class ЛампаКомнаты
    {
        public required OmniLight3D свет;
        public required float сила;
        public readonly List<(StandardMaterial3D краска, float сила)> горит = new();
    }

    private readonly Dictionary<string, ЛампаКомнаты> _лампы_комнат = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (Предмет предмет, Node3D? клавиша)> _выключатели = new(StringComparer.Ordinal);
    private readonly HashSet<string> _погашено = new(StringComparer.Ordinal);      // новый мир — всё включено
    private bool _ток_в_комнате;
    private const float ЛЮСТРА_СИЛА = 2.4f, КЛАВИША_ГРАДУСОВ = 9f;

    /// <summary>Выключатели под прицелом: подсказку и дело ставит узел.</summary>
    public IEnumerable<(string комната, Предмет предмет)> Выключатели => _выключатели.Select(в => (в.Key, в.Value.предмет));

    /// <summary>Погашен ли свет в комнате своим выключателем: тогда и при токе темно.</summary>
    public bool Погашено(string комната) => _погашено.Contains(комната);

    private void Свет_сначала()
    {
        _лампы_комнат.Clear();
        _выключатели.Clear();
        _погашено.Clear();
    }

    /// <summary>Щёлкнуть выключателем: погасить или зажечь; тока нет — щёлкает впустую (вернёт false).</summary>
    public bool Щёлкнуть(string комната)
    {
        if (!_погашено.Remove(комната))
            _погашено.Add(комната);
        Клавиша(комната);
        Абажур_свет(_ток_в_комнате);
        return _ток_в_комнате;
    }

    private void Клавиша(string комната)
    {
        if (_выключатели.TryGetValue(комната, out var в) && в.клавиша is { } к && IsInstanceValid(к))
            к.RotationDegrees = new Vector3(Погашено(комната) ? КЛАВИША_ГРАДУСОВ : -КЛАВИША_ГРАДУСОВ, 0, 0);
    }

    /// <summary>Есть ли в квартире ток: горят лампы, которых не погасили.</summary>
    private void Абажур_свет(bool свет)
    {
        _ток_в_комнате = свет;
        Лампы_горят(свет);
    }

    private void Лампы_горят(bool ток)
    {
        foreach (var (комната, л) in _лампы_комнат)
        {
            bool горит = ток && !Погашено(комната);
            foreach (var (краска, сила) in л.горит)
                краска.EmissionEnergyMultiplier = горит ? сила : 0f;
            if (IsInstanceValid(л.свет))
                л.свет.LightEnergy = горит ? л.сила : 0f;
        }
    }

    private static StandardMaterial3D Светящаяся(StandardMaterial3D? из, Color чем)
    {
        var м = из?.Duplicate() as StandardMaterial3D ?? new StandardMaterial3D { AlbedoColor = new Color("#f4ead0") };
        (м.EmissionEnabled, м.Emission, м.EmissionEnergyMultiplier) = (true, чем, 0f);
        return м;
    }

    /// <summary>Люстра зала: латунные рожки, матовые плафоны светятся вместе с лампочками. <paramref name="лампа"/> — точка света
    /// под потолком.</summary>
    private void Люстра(Vector3 лампа, OmniLight3D свет)
    {
        float потолок = лампа.Y + 0.25f;
        var л = new ЛампаКомнаты { свет = свет, сила = ЛЮСТРА_СИЛА };
        _лампы_комнат[ОбстановкаГероя.ЗАЛ] = л;
        свет.Position = new Vector3(лампа.X, потолок - 0.52f, лампа.Z);       // из-под плафонов: вниз, а не в потолок
        if (GD.Load<PackedScene>(МЕБЕЛЬ + "Chandelier.glb")?.Instantiate() is not Node3D сцена)
        {
            GD.PrintErr("нет люстры");
            return;
        }
        сцена.Name = "люстра";
        сцена.Position = new Vector3(лампа.X, потолок, лампа.Z);
        AddChild(сцена);
        foreach (var (имя, чем, сила) in new[] { ("Shades", new Color("#ffdcae"), 0.55f), ("Bulbs", new Color("#ffd9a0"), 3.0f) })
            if (сцена.FindChild(имя, true, false) is MeshInstance3D м)
            {
                var краска = Светящаяся(м.GetActiveMaterial(0) as StandardMaterial3D, чем);
                м.MaterialOverride = краска;
                м.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                л.горит.Add((краска, сила));
            }
    }

    /// <summary>По выключателю на лампу: модель на стене, клавиша на оси.</summary>
    private void Выключатели_поставить(float с, float y)
    {
        foreach (var в in ОбстановкаГероя.ВЫКЛЮЧАТЕЛИ)
        {
            var узел = new Node3D
            {
                Name = "выключатель_" + в.комната, Position = Точка(с, в.lx, y + ОбстановкаГероя.ВЫСОТА, в.z), RotationDegrees = new Vector3(0, с * в.рыск, 0),
            };
            AddChild(узел);
            Node3D? клавиша = null;
            if (GD.Load<PackedScene>(МЕБЕЛЬ + "Switch.glb")?.Instantiate() is Node3D сцена)
            {
                узел.AddChild(сцена);
                клавиша = сцена.FindChild("Key", true, false) as Node3D;
            }
            const float К = ОбстановкаГероя.СТОРОНА;
            _выключатели[в.комната] = (Предмет.Вокруг(узел, new Aabb(new Vector3(-К / 2, 0, 0), new Vector3(К, К, ОбстановкаГероя.ТОРЧИТ)), 0.12f,
                                                     "выключатель_" + в.комната), клавиша);
            Клавиша(в.комната);
        }
    }
}
