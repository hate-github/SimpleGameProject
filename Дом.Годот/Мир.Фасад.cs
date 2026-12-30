// Фасад дома моделями (утро 05.12.2026; просьба автора 04.12: «хочется, чтобы
// ты в блендере сделал дом»). Со двора дом был ровными панелями с окнами.
// Теперь на простенках без окон — водосточные трубы (стык секций и углы, со
// двора и с улицы), на крышах трёх секций — телеантенны, одна погнута ветром.
// Модели — кодом (`конвейер/фасад_кодом.py` → `модели/фасад/`). Ставятся
// нулём модели в точку, без пересчёта рамки (не `Мебель_в_мир`): у водостока
// ноль — на плоскости стены у земли под осью трубы, у антенны — низ груза.
// Нет файла — фасад, как был. Раздел «квартира обжита», часть 7
// (`Проверки.Фасад.cs`) сверяет места с файлом дома: труба у стены и не в ней,
// не у окна и не у входа, антенна целиком на крыше.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private const string ФАСАД_МОДЕЛИ = "res://модели/фасад/";

    /// <summary>Наружная плоскость длинных стен дома (|z|) — по файлу дома.</summary>
    public const float ФАСАД_Z = Дом.Экран.ПланДома.ФАСАД;

    /// <summary>Верх крыши (y) и верх трубы в модели: её тянут до карниза.</summary>
    public const float КРЫША_ВЕРХ = Дом.Экран.ПланДома.КРЫША, ТРУБА_МОДЕЛИ = 14.05f;

    /// <summary>Водостоки: x простенка и сторона (−1 — двор, +1 — улица).
    /// Простенки — там, где окон нет: стыки подъездов и углы дома.</summary>
    public static readonly (float x, int сторона)[] ВОДОСТОКИ =
    {
        (-47.3f, -1), (-30f, -1), (-10f, -1), (10f, -1), (30f, -1), (47.3f, -1),
        (-47.3f, 1), (-30f, 1), (-10f, 1), (10f, 1), (30f, 1), (47.3f, 1),
    };

    /// <summary>Антенны на крыше: место мачты (x, z), рыск и погнута ли. Ближе
    /// к краю двора — чтобы мачту было видно из двора поверх края крыши.</summary>
    public static readonly (float x, float z, float рыск, bool погнута)[] АНТЕННЫ =
    {
        (-5.2f, -4.4f, 20f, false), (4.6f, -4.3f, -35f, false), (-19.5f, -4.0f, 60f, true),
        (13.5f, -4.2f, 10f, false), (21.0f, 3.8f, -20f, false), (-12.5f, 4.0f, 45f, false),
    };

    /// <summary>Твёрдость трубы у земли: сквозь неё не пройти (выше — не достать).</summary>
    public static readonly Vector3 ТРУБА_ТВЁРДО = new(0.16f, 2.6f, 0.2f);

    private int _фасад_вещей;

    /// <summary>Водостоки и антенны (вызывает `Двор_модели` вместе с прочим двором).</summary>
    private void Фасад_модели()
    {
        _фасад_вещей = 0;
        foreach (var (x, сторона) in ВОДОСТОКИ)
        {
            var где = new Vector3(x, 0, сторона * ФАСАД_Z);
            // лицо модели (+Z) — от стены: на улицу +Z, во двор −Z
            if (Фасад_вещь("Drainpipe", null, где, сторона > 0 ? 0 : 180) is not { } опора)
                continue;
            опора.Scale = new Vector3(1, (КРЫША_ВЕРХ - 0.24f) / ТРУБА_МОДЕЛИ, 1);
            var тело = new StaticBody3D
            {
                CollisionLayer = Хранилище.СЛОЙ_МЕБЕЛИ,
                Position = new Vector3(0, ТРУБА_ТВЁРДО.Y / 2, ТРУБА_ТВЁРДО.Z / 2 + 0.03f),
            };
            тело.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = ТРУБА_ТВЁРДО } });
            Поверхность.Пометить(тело, Поверхность.БЕТОН);     // шагать по ней не будут — звук не нужен свой
            опора.AddChild(тело);
        }
        foreach (var (x, z, рыск, погнута) in АНТЕННЫ)
            Фасад_вещь("TvAntenna", погнута ? "antenna_bent" : "antenna_straight", new Vector3(x, КРЫША_ВЕРХ, z), рыск);
    }

    /// <summary>Вещь фасада нулём в точку; часть — какую из вариантов показать.</summary>
    private Node3D? Фасад_вещь(string файл, string? часть, Vector3 где, float рыск)
    {
        string путь = ФАСАД_МОДЕЛИ + файл + ".glb";
        if (!ResourceLoader.Exists(путь) || GD.Load<PackedScene>(путь)?.Instantiate() is not Node3D сцена)
            return null;
        if (часть is not null)
            foreach (var н in сцена.FindChildren("*", "MeshInstance3D", true, false))
                ((Node3D)н).Visible = н.Name.ToString().Contains(часть, StringComparison.Ordinal);
        foreach (var н in сцена.FindChildren("*", "MeshInstance3D", true, false))
            ((GeometryInstance3D)н).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        var опора = new Node3D { Name = $"фасад_{файл}_{_фасад_вещей++}", Position = где, RotationDegrees = new Vector3(0, рыск, 0) };
        AddChild(опора);
        опора.AddChild(сцена);
        return опора;
    }

    /// <summary>Сколько вещей фасада стоит (проба).</summary>
    public string Фасад_вид() => $"фасад: вещей {_фасад_вещей}";
}
