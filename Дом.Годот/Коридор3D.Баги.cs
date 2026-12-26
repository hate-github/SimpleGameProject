// Недоделки жёлтого коридора (26.12.2026, замечание автора F2 № 32): человек в текстурах, заготовка без красок,
// дверь боком, кусок чужой комнаты, вещь в воздухе. Где какая — `Дом.Экран.БагиМира`; здесь — как выглядит.
//
// Ставятся по одной за кадр, вслед за клетками: человек — это скелет и десяток сеток, рывка он бы стоил.
// Ни одна ничего не делает: не оборачивается, не звучит. Подойти можно ко всем, пройти сквозь — нельзя.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Коридор3D
{
    private readonly List<(int x, int z)> _баги_ждут = new();
    private StandardMaterial3D _чужие_обои = null!, _паркет = null!, _раствор = null!;

    private void Баги_загрузить()
    {
        _чужие_обои = Плиткой(ОБОИ + "wallpaper_beige.jpg", 0.9f, "#b9c7b0");
        _паркет = Плиткой(ОБОИ + "parquet.jpg", 0.8f, "#c9a878", 0.6f);
        _раствор = Плиткой("res://модели/дом/отделка/brick.jpg", 0.7f, "#a99a86");
    }

    /// <summary>Очередная недоделка; клетку могли уже убрать — тогда ничего.</summary>
    private void Следующий_баг()
    {
        var к = _баги_ждут[0];
        _баги_ждут.RemoveAt(0);
        if (_клетки.TryGetValue(к, out var клетка) && БагиМира.У(к.x, к.z) is { что: not БагМира.НЕТ } н)
            Баг(клетка, н);
    }

    /// <summary>У глухой стены: +Z узла — от стены в коридор, низ — на полу.</summary>
    private void Баг(Клетка клетка, Недоделка н)
    {
        long т = Куски.Начать();
        var лицо = -ВПЕРЁД[н.сторона];
        var у = new Node3D { Name = "bug", Position = -лицо * П, Rotation = new(0, Mathf.Atan2(лицо.X, лицо.Z), 0) };
        клетка.узел.AddChild(у);
        bool второй = н.вид == 1;
        switch (н.что)
        {
            case БагМира.ПО_ПОЯС when второй:                 // вкопан в пол по пояс, смотрит вдоль стены
                Человек(у, new(0.1f, -0.98f, 0.5f), 78f, "Idle", 0.4f, Одет(н));
                Твердь(у, Поверхность.БЕТОН, (new(0.5f, 0.8f, 0.45f), new(0.1f, 0.4f, 0.5f)));
                break;
            case БагМира.ПО_ПОЯС:                             // идёт лицом в стену — и наполовину уже в ней
                Человек(у, new(0, 0, 0.1f), 0f, "Walk", null, Одет(н));
                Твердь(у, Поверхность.БЕТОН, (new(0.5f, 1.75f, 0.5f), new(0, 0.88f, 0.25f)));
                break;
            case БагМира.ЗАГОТОВКА:                           // без красок и без клипа: руки в стороны, пола не касается
                Человек(у, второй ? new(0.25f, 0.12f, 0.06f) : new(0, 0.12f, 0.42f), второй ? 180f : 90f, null, null, null);
                Твердь(у, Поверхность.БЕТОН, второй ? (new(0.35f, 1.8f, 1.7f), new(0.25f, 0.95f, 0.1f)) : (new(1.7f, 1.8f, 0.35f), new(0, 0.95f, 0.42f)));
                break;
            case БагМира.ДВЕРЬ:                               // та же дверь — боком или вверх ногами
                Дверь(клетка, у.Position + Vector3.Up * (второй ? 1.72f : 1.15f)
                              + у.Basis.X * (второй ? 0f : 1.0f), лицо, второй ? 180f : 90f);
                break;
            case БагМира.КОМНАТА:
                Угол_комнаты(у, второй);
                break;
            case БагМира.ВИСИТ:
                if (второй)                                   // стул прошёл сквозь стол, оба — в воздухе
                {
                    Модель(МЕБЕЛЬ + "table.glb", new(0, 0.9f, 0.62f), 20f, 1f, у)!.RotationDegrees = new(0, 20f, 24f);
                    Модель(МЕБЕЛЬ + "chair.glb", new(0.1f, 1.05f, 0.62f), 200f, 1f, у)!.RotationDegrees = new(8f, 200f, -31f);
                }
                else
                    Модель(МЕБЕЛЬ + "stool.glb", new(0, 1.25f, 0.55f), 30f, 1f, у)!.RotationDegrees = new(160f, 30f, 12f);
                Твердь(у, Поверхность.БЕТОН, второй ? (new(1.1f, 1.2f, 0.8f), new(0, 1.3f, 0.6f)) : (new(0.45f, 0.5f, 0.45f), new(0, 1.2f, 0.55f)));
                break;
        }
        Куски.Отметить(т, "недоделка коридора");
    }

    /// <summary>Угол чужой комнаты торчит из стены: пол, две стены, табурет. Второй — от потолка, вверх ногами.</summary>
    private void Угол_комнаты(Node3D у, bool вверх_ногами)
    {
        var к = new Node3D
        {
            Position = new(0, вверх_ногами ? 1.95f : 0.62f, 0.02f),
            RotationDegrees = вверх_ногами ? new(0, 0, 187f) : new(6f, -9f, -8f),
        };
        у.AddChild(к);
        const float Д = 1.25f, Г = 0.66f, ВВ = 1.35f;
        Общий(new(Д, 0.05f, Г), new(0, 0, Г / 2), _паркет, к);
        Общий(new(Д, 0.09f, Г), new(0, -0.07f, Г / 2 - 0.015f), _раствор, к);       // перекрытие на сломе
        Общий(new(Д, ВВ, 0.03f), new(0, ВВ / 2, 0.02f), _чужие_обои, к);
        Общий(new(0.03f, ВВ, Г * 0.8f), new(-Д / 2, ВВ / 2, Г * 0.4f), _чужие_обои, к);
        Общий(new(0.07f, ВВ, Г * 0.8f), new(-Д / 2 - 0.05f, ВВ / 2, Г * 0.4f - 0.01f), _раствор, к);
        Общий(new(Д, 0.07f, 0.015f), new(0, 0.06f, 0.042f), _плинтус, к);
        Общий(new(0.015f, 0.07f, Г * 0.8f), new(-Д / 2 + 0.022f, 0.06f, Г * 0.4f), _плинтус, к);
        Модель(МЕБЕЛЬ + "stool.glb", new(0.18f, 0.025f, 0.33f), 25f, 1f, к);
        Твердь(у, Поверхность.БЕТОН, вверх_ногами ? (new(Д, 1.3f, Г), new(0, 1.35f, Г / 2)) : (new(Д, 1.5f, Г), new(0, 1.2f, Г / 2)));
    }

    private static readonly Color[] КУРТКИ = { new("#5b4a3a"), new("#3d4a58"), new("#6a3a34"), new("#4d5540") };

    /// <summary>Во что одет: обычный жилец, каких здесь нет.</summary>
    private static Люди.Цвета Одет(Недоделка н)
        => Люди.Цвета_соседа($"недоделка{(int)н.что}{н.вид}{н.сторона}", КУРТКИ[(н.сторона + н.вид) % КУРТКИ.Length], new Color("#c9a58c"));

    /// <summary>Фигура без жизни: <paramref name="клип"/> по кругу, стоп-кадр (<paramref name="стоит_на"/>) или поза заготовки.</summary>
    private static void Человек(Node3D куда, Vector3 где, float рыск, string? клип, float? стоит_на, Люди.Цвета? цвета)
    {
        var серый = цвета is null;
        цвета ??= new Люди.Цвета(System.Enum.GetValues<Дом.Экран.Краска>().ToDictionary(к => к, _ => new Color("#8f9399")));
        if (Люди.Собрать(цвета) is not { } м)
            return;
        var ф = new Node3D { Position = где, RotationDegrees = new(0, рыск, 0) };        // человек смотрит в −Z: в стену
        куда.AddChild(ф);
        ф.AddChild(м.корень);
        if (серый)
        {
            Люди.Без_верхнего(м);
            Руки_в_стороны(м);
        }
        else if (м.тело is { } тело)
            Люди.Лицо(тело, Черты.Для("недоделка" + клип, "м", 40), false, 0f);
        if (клип is null || !м.проигрыватель.HasAnimation(клип))
            return;
        м.проигрыватель.Play(клип);
        if (стоит_на is not float т)
            return;
        м.проигрыватель.Seek(т, true);
        м.проигрыватель.Pause();
    }

    /// <summary>Поза заготовки: руки в стороны, ступни — на нуле (в покое скелет лежит бёдрами в начале).</summary>
    private static void Руки_в_стороны(Люди.Модель м)
    {
        var с = м.скелет;
        foreach (var (бок, куда) in new[] { ("Left", 1f), ("Right", -1f) })
            foreach (var (кость, дальше) in new[] { ("Arm", "ForeArm"), ("ForeArm", "Hand") })
            {
                int к = с.FindBone("mixamorig_" + бок + кость), д = с.FindBone("mixamorig_" + бок + дальше), отец = к >= 0 ? с.GetBoneParent(к) : -1;
                if (к < 0 || д < 0 || отец < 0)
                    continue;
                var поза = с.GetBoneGlobalPose(к);
                var есть = (с.GetBoneGlobalPose(д).Origin - поза.Origin).Normalized();
                // вбок — от плеча к плечу, а не по оси: чьи оси у скелета, знает файл
                var вбок = (с.GetBoneGlobalPose(с.FindBone("mixamorig_LeftArm")).Origin - с.GetBoneGlobalPose(с.FindBone("mixamorig_RightArm")).Origin).Normalized() * куда;
                var стало = new Basis(new Quaternion(есть, вбок)) * поза.Basis.Orthonormalized();
                с.SetBonePoseRotation(к, (с.GetBoneGlobalPose(отец).Basis.Orthonormalized().Inverse() * стало).GetRotationQuaternion());
            }
        if (с.FindBone("mixamorig_LeftToeBase") is >= 0 and var носок && м.корень.GetParent() is Node3D ф)
        {
            var низ = м.корень.Transform * (м.корень.GlobalTransform.AffineInverse() * с.GlobalTransform * с.GetBoneGlobalPose(носок).Origin);
            ф.Position += Vector3.Down * (низ.Y - 0.03f);
        }
    }

    /// <summary>Проба: встать перед ближайшей недоделкой этого рода; без рода — перед ближайшей любой.</summary>
    public string Проба_к_багу(Герой герой, string что, int вид)
    {
        var от = герой.GlobalPosition - GlobalPosition;
        var тут = Коридор.Клетка(от.X, от.Z);
        for (int даль = 0; даль < 40; даль++)
            for (int dx = -даль; dx <= даль; dx++)
                foreach (int dz in new[] { даль - Mathf.Abs(dx), Mathf.Abs(dx) - даль })
                {
                    var (x, z) = (тут.x + dx, тут.z + dz);
                    if (БагиМира.У(x, z) is not { что: not БагМира.НЕТ } н || что.Length > 0 && (н.что.ToString() != что || н.вид != вид))
                        continue;
                    var к_стене = ВПЕРЁД[н.сторона];
                    герой.GlobalPosition = GlobalPosition + new Vector3(x * Ш, 0.02f, z * Ш) - к_стене * 1.0f;
                    герой.Rotation = new(0, Mathf.Atan2(-к_стене.X, -к_стене.Z), 0);
                    герой.Прямо();
                    герой.Глядеть_на = GlobalPosition + new Vector3(x * Ш, 0.95f, z * Ш) + к_стене * П;
                    герой.Глядеть_предел = герой.Глядеть_доля = 9f;
                    Обставить((x, z), сразу: true);
                    return $"{н.что} {н.вид} в ({x}, {z}), сторона {н.сторона}";
                }
        return "нет такой";
    }
}
