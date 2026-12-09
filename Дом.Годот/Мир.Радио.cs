// Радио на кухне своей квартиры (план ночи 02.12.2026, блок 2): приёмник
// на стене — коробка с решёткой динамика, ручкой и шнуром. Что передают,
// решает `Дом.Экран.Радио`, а ведёт узел (`ДомУзел.Радио.cs`); мир держит
// вещь, её область для прицела и три звука: шорох эфира, голос, музыку.
// Работает от батареек — тока ему не надо: передача идёт, пока станция
// в эфире, а дальше — треск.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    /// <summary>Что звучит из приёмника.</summary>
    public enum ЗвукРадио { ТИХО, ГОЛОС, МУЗЫКА, ТРЕСК }

    // где висит: точка в местной системе заготовки и куда смотрит (рыск
    // в её осях: 180 — в −z, −90 — в −lx); у дальней — на кухне, на стене
    // к комнате (лицо 2.837), между плитой и генератором
    private static readonly (float lx, float y, float z, float рыск) БЛИЖНЯЯ_РАДИО = (4.17f, 1.55f, -3.763f - 0.05f, 180f);
    private static readonly (float lx, float y, float z, float рыск) ДАЛЬНЯЯ_РАДИО = (2.837f - 0.05f, 1.55f, 4.3f, -90f);

    private Node3D? _радио;
    private AudioStreamPlayer3D? _радио_шорох, _радио_голос, _радио_музыка;

    /// <summary>Приёмник под прицелом — подсказку и действие ставит узел.</summary>
    public Предмет? Радио { get; private set; }

    /// <summary>Где приёмник (середина), если он есть в мире.</summary>
    public Vector3? Радио_где => _радио is not null && IsInstanceValid(_радио) ? _радио.GlobalPosition : null;

    private void Радио_на_кухне(float с, float y, bool дальняя)
    {
        var (lx, ry, z, рыск) = дальняя ? ДАЛЬНЯЯ_РАДИО : БЛИЖНЯЯ_РАДИО;
        _радио = new Node3D
        {
            Name = "радио",
            Position = Точка(с, lx, y + ry, z),
            RotationDegrees = new Vector3(0, с > 0 ? рыск : (рыск == 180f ? 180f : -рыск), 0),
        };
        AddChild(_радио);
        var корпус = Материал(new Color("#c9b48a"), 0.6f);
        var тёмный = Материал(new Color("#2a2622"), 0.8f);
        Деталь(корпус, new Vector3(0.27f, 0.17f, 0.09f), Vector3.Zero);
        // решётка динамика: тёмная ткань и полоски
        Деталь(тёмный, new Vector3(0.15f, 0.12f, 0.004f), new Vector3(-0.045f, 0, 0.046f));
        for (int i = 0; i < 5; i++)
            Деталь(корпус, new Vector3(0.15f, 0.006f, 0.006f), new Vector3(-0.045f, -0.048f + i * 0.024f, 0.049f));
        // шкала и ручка
        Деталь(Материал(new Color("#e8dfc4"), 0.5f), new Vector3(0.07f, 0.03f, 0.004f), new Vector3(0.085f, 0.04f, 0.046f));
        var ручка = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.018f, BottomRadius = 0.02f, Height = 0.02f },
            Position = new Vector3(0.085f, -0.03f, 0.052f),
            RotationDegrees = new Vector3(90, 0, 0),
            MaterialOverride = тёмный,
        };
        _радио.AddChild(ручка);
        // шнур — вниз по стене
        Деталь(тёмный, new Vector3(0.006f, 0.75f, 0.006f), new Vector3(0.11f, -0.46f, -0.04f));

        Радио = Предмет.Вокруг(_радио, new Aabb(new Vector3(-0.135f, -0.085f, -0.045f), new Vector3(0.27f, 0.17f, 0.09f)),
                               0.15f, "радио");
        _радио_шорох = Звуки.Точка(_радио, "радио_помехи", Vector3.Zero, громкость: -20f, размер: 1.2f, дальше_не: 9f, петля: true);
        _радио_голос = Звуки.Точка(_радио, "радио_голос", Vector3.Zero, громкость: -12f, размер: 1.2f, дальше_не: 9f, петля: true);
        _радио_музыка = Звуки.Точка(_радио, "радио_музыка", Vector3.Zero, громкость: -13f, размер: 1.2f, дальше_не: 9f, петля: true);

        void Деталь(StandardMaterial3D м, Vector3 размер, Vector3 где)
            => _радио.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = размер }, Position = где, MaterialOverride = м });
    }

    /// <summary>Что звучит из приёмника сейчас. Шорох эфира — под всем,
    /// кроме тишины; треск — громче, один.</summary>
    public void Радио_звук(ЗвукРадио что)
    {
        if (_радио_шорох is null || !IsInstanceValid(_радио_шорох))
            return;
        Петля(_радио_шорох, что != ЗвукРадио.ТИХО, что == ЗвукРадио.ТРЕСК ? -13f : -20f);
        Петля(_радио_голос!, что == ЗвукРадио.ГОЛОС, -12f);
        Петля(_радио_музыка!, что == ЗвукРадио.МУЗЫКА, -13f);

        static void Петля(AudioStreamPlayer3D п, bool играть, float громкость)
        {
            п.VolumeDb = громкость;
            if (играть && !п.Playing)
                п.Play();
            else if (!играть && п.Playing)
                п.Stop();
        }
    }
}
