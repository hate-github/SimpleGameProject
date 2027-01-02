// Волосы соседей и платок соседки (24.12.2026; мужчины — 28.12): модель на кости головы. Какая — правило
// `Дом.Экран/Причёска.cs`, сами модели — `конвейер/причёски_кодом.py`.

using System.Collections.Generic;
using System.Linq;
using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Сосед3D
{
    private const string ПРИЧЁСКИ = "res://модели/причёски/";
    private const string ГОЛОВА_КОСТЬ = "mixamorig_Head";
    /// <summary>Шапка в файле тела поперёк, м: в её мерке сделаны и причёски.</summary>
    private const float ШАПКА_ШИРИНА = 0.194f;

    private static readonly Dictionary<string, StandardMaterial3D> _волос = new(System.StringComparer.Ordinal);
    private bool _без_шапки;
    private (string файл, string цвет)? _причёска;
    private BoneAttachment3D? _голова_узел;
    private string? _пол_вид;
    private int _возраст_вид;

    /// <summary>По полу и возрасту — что на голове.</summary>
    private void Причесать()
    {
        bool голая = _без_шапки || Причёска.Ходит_без_шапки(id, _возраст_вид);
        var какая = Причёска.Для(id, _пол_вид, _возраст_вид, голая);
        Шапка_видна(this, Причёска.Шапка(какая?.файл, голая));
        if (какая == _причёска)
            return;
        _причёска = какая;
        if (_голова_узел is { } был && IsInstanceValid(был))
            был.QueueFree();
        _голова_узел = null;
        if (какая is not { } к || _лицо?.GetParent() is not Skeleton3D скелет || скелет.FindBone(ГОЛОВА_КОСТЬ) < 0
            || !ResourceLoader.Exists(ПРИЧЁСКИ + к.файл + ".glb") || GD.Load<PackedScene>(ПРИЧЁСКИ + к.файл + ".glb") is not { } сцена)
            return;
        _голова_узел = new BoneAttachment3D { Name = "причёска", BoneName = ГОЛОВА_КОСТЬ };
        скелет.AddChild(_голова_узел);
        var волосы = сцена.Instantiate<Node3D>();
        _голова_узел.AddChild(волосы);
        волосы.Scale = Vector3.One * Мерка(скелет);
        if (!_волос.TryGetValue(к.цвет, out var м))
            _волос[к.цвет] = м = new StandardMaterial3D
            {
                AlbedoColor = new Color(к.цвет), Roughness = 1f, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            };
        foreach (var меш in волосы.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>())
            меш.MaterialOverride = м;
    }

    /// <summary>Во сколько раз единицы кости больше метра файла тела — по шапке
    /// в осях кости головы: каким бы масштабом ни пришёл скелет.</summary>
    private static float Мерка(Skeleton3D скелет)
    {
        foreach (var меш in скелет.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>())
        {
            if (меш.Skin is not { } кожа || меш.Mesh is null || !Шапка_ли(меш.Name))
                continue;
            for (int b = 0; b < кожа.GetBindCount(); b++)
                if ((кожа.GetBindName(b) == ГОЛОВА_КОСТЬ) || кожа.GetBindBone(b) == скелет.FindBone(ГОЛОВА_КОСТЬ))
                    return (кожа.GetBindPose(b) * меш.Mesh.GetAabb()).Size.X / ШАПКА_ШИРИНА;
        }
        return 1f;
    }

    private static bool Шапка_ли(string сетка) => Тела.МУЖЧИНА.вещи.Any(в => в.прячет.Count == 0 && в.сетка == сетка);

    private static void Шапка_видна(Node фигура, bool видна)
    {
        foreach (var вещь in Тела.МУЖЧИНА.вещи.Where(в => в.прячет.Count == 0))
            foreach (var н in фигура.FindChildren(вещь.сетка, "MeshInstance3D", true, false))
                ((MeshInstance3D)н).Visible = видна;
    }

    /// <summary>Дома шапку не носят (сосед на пороге своей квартиры, `Мир.НаПороге.cs`).
    /// Снимается только шапка: под курткой и перчатками зоны тела вынуты из сетки
    /// (`ВещьТела.прячет`), без них сосед остался бы без рук и груди.</summary>
    public void Без_шапки()
    {
        _без_шапки = true;
        Причесать();
    }

    /// <summary>То же — у фигуры, что собрана без соседа (старик в окне, `Мир.Замер.cs`).</summary>
    public static void Без_шапки(Node фигура) => Шапка_видна(фигура, false);
}
