// Железные стеллажи строительного (утро 05.12.2026; список автора
// `референсы/модели_нужны.txt`, п. 15: «Строительный: те же стеллажи, только
// железные»). У задней стены лавки на Заречной висели три полосы железа
// без стоек, а мешки угля и ящики стояли в них на 2–2.5 см. Теперь — четыре
// секции стеллажа из уголка моделью кодом (`конвейер/стеллаж_кодом.py` →
// `модели/строймаг/SteelRack.glb`), и товар лежит на верхе листа полок —
// тех же `ПОЛКИ_СТРОЙКИ`, что `ПОЛКИ` конвейера. Секция ставится нулём модели
// в точку (ноль — пол под её серединой, лицо — в зал, +Z), твёрдость — коробкой
// по рамке секции, как прежние полосы. Нет файла — полосы на тех же высотах.
// Раздел «строительный», часть 8 (`Проверки.Стеллажи.cs`) сверяет полки
// с вершинами модели, место — со стенами лавки, товар — с полками и стойками.
// Те же секции — в кладовой участка (`Мир.Участок.cs`, две у задней стены):
// там был дощатый брус, а коробки второго и третьего ряда висели перед ним
// в воздухе.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private const string СТРОЙМАГ_МОДЕЛИ = "res://модели/строймаг/";

    /// <summary>Верх листа полок стеллажа (y от пола): доски, мешки угля, ящики.</summary>
    public static readonly float[] ПОЛКИ_СТРОЙКИ = { 0.53f, 1.28f, 2.03f };

    /// <summary>Середины секций вдоль задней стены (x от середины лавки).</summary>
    public static readonly float[] СТЕЛЛАЖИ_X = { -3f, -1f, 1f, 3f };

    /// <summary>Середина секции от задней стены лавки (z).</summary>
    public const float СТЕЛЛАЖ_ОТ_СТЕНЫ = 0.4f;

    /// <summary>Коробки с инструментом на верхней полке — картон в разный тон:
    /// цветами товара продуктовой лавки они выходили детскими кубиками (снимок пробы).</summary>
    private static readonly Color[] КАРТОН_СТРОЙКИ =
    {
        new("#8b6c45"), new("#76593a"), new("#9a7c55"), new("#6d5539"),
    };

    /// <summary>Твёрдость секции — по её рамке.</summary>
    public static readonly Vector3 СТЕЛЛАЖ_ТВЁРДО = new(1.99f, 2.4f, 0.61f);

    /// <summary>Стеллажи у задней стены: <paramref name="середина"/> — пол
    /// под серединой ряда.</summary>
    private void Стеллажи_стройки(Vector3 середина, StandardMaterial3D железо)
    {
        string путь = СТРОЙМАГ_МОДЕЛИ + "SteelRack.glb";
        if (!ResourceLoader.Exists(путь) || GD.Load<PackedScene>(путь) is not { } сцена)
        {
            for (int ряд = 0; ряд < ПОЛКИ_СТРОЙКИ.Length; ряд++)    // нет файла — полосы железа, как было
                Коробка(железо, new Vector3(8.0f, 0.06f, 0.6f), середина + new Vector3(0, ПОЛКИ_СТРОЙКИ[ряд] - 0.03f, 0));
            return;
        }
        for (int i = 0; i < СТЕЛЛАЖИ_X.Length; i++)
            Секция_стеллажа(сцена, середина + new Vector3(СТЕЛЛАЖИ_X[i], 0, 0), $"стеллаж_строительного_{i}");
    }

    /// <summary>Есть ли файл секции (участок без него ставит прежний брус).</summary>
    private static bool Стеллаж_есть()
        => ResourceLoader.Exists(СТРОЙМАГ_МОДЕЛИ + "SteelRack.glb");

    /// <summary>Одна секция нулём в точку <paramref name="где"/> (пол под её
    /// серединой, лицо — +Z) и твёрдость по рамке.</summary>
    private void Секция_стеллажа(PackedScene? сцена, Vector3 где, string имя)
    {
        сцена ??= GD.Load<PackedScene>(СТРОЙМАГ_МОДЕЛИ + "SteelRack.glb");
        if (сцена?.Instantiate() is not Node3D стеллаж)
            return;
        стеллаж.Name = имя;
        стеллаж.Position = где;
        AddChild(стеллаж);
        var тело = new StaticBody3D { Position = где + new Vector3(0, СТЕЛЛАЖ_ТВЁРДО.Y / 2, 0) };
        тело.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = СТЕЛЛАЖ_ТВЁРДО } });
        AddChild(тело);
    }

    /// <summary>Мешок угля моделью (`CoalSack`, тот же конвейер) нулём в точку —
    /// низ на листе полки; нечётные развёрнуты задом наперёд, чтобы бугры
    /// не повторялись. Нет файла — false, и лавка ставит прежний брусок
    /// (модель — внутри него, сверяет раздел).</summary>
    private bool Мешок_угля(Vector3 где, int i)
    {
        string путь = СТРОЙМАГ_МОДЕЛИ + "CoalSack.glb";
        if (!ResourceLoader.Exists(путь) || GD.Load<PackedScene>(путь)?.Instantiate() is not Node3D мешок)
            return false;
        мешок.Name = $"мешок_угля_{i}";
        мешок.Position = где;
        мешок.Rotation = new Vector3(0, i % 2 == 1 ? Mathf.Pi : 0f, 0);
        AddChild(мешок);
        return true;
    }

    /// <summary>Сколько секций стоит (проба).</summary>
    public string Стеллажи_вид()
    {
        int n = 0, у = 0, м = 0;
        foreach (var н in GetChildren())
            if (н.Name.ToString().StartsWith("стеллаж_строительного_", StringComparison.Ordinal))
                n++;
            else if (н.Name.ToString().StartsWith("стеллаж_участка_", StringComparison.Ordinal))
                у++;
            else if (н.Name.ToString().StartsWith("мешок_угля_", StringComparison.Ordinal))
                м++;
        return $"стеллажи: секций {n}, в участке {у}, мешков угля {м}";
    }
}
