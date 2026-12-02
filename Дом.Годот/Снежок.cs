// Снежок (вечер 02.12.2026): комок из сугроба, брошенный туда, куда смотрит
// герой (`ДомУзел.Снежок.cs`). Тело движка: летит дугой и рассыпается о стену,
// о землю, о лавочку — облачком снега и хрустом. Соседи — не тела (слой 0),
// поэтому попадание в человека решает зовущий по месту (`Попал`): попал —
// рассыпается на нём. Не долетел никуда — тает через ЖИВЁТ секунд.

using Godot;

namespace Дом.Годот;

public partial class Снежок : RigidBody3D
{
    public const float РАДИУС = 0.06f;
    public const float СКОРОСТЬ = 12f;      // м/с вперёд
    public const float ПОДКИНУТЬ = 2f;      // м/с вверх: бросок дугой
    public const float ЖИВЁТ = 4f;

    /// <summary>Попал ли в кого-то в этой точке — решает зовущий; да — рассыпаться.</summary>
    public System.Func<Vector3, bool>? Попал { get; set; }

    private float _летит;
    private bool _удар;
    private bool _рассыпался;

    /// <summary>Бросить из <paramref name="откуда"/> в сторону <paramref name="куда"/>;
    /// <paramref name="кроме"/> — тело бросающего, о него не бьётся.</summary>
    public static Снежок Бросить(Node3D родитель, Vector3 откуда, Vector3 куда, PhysicsBody3D? кроме)
    {
        var с = new Снежок
        {
            Name = "снежок",
            Mass = 0.2f,
            ContinuousCd = true,
            ContactMonitor = true,
            MaxContactsReported = 1,
            CollisionLayer = 0,
            CollisionMask = 1u | Хранилище.СЛОЙ_МЕБЕЛИ,
        };
        с.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = РАДИУС } });
        с.AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = РАДИУС, Height = 2 * РАДИУС, RadialSegments = 10, Rings = 6 },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#e8ecef"), Roughness = 1f },
        });
        родитель.AddChild(с);
        с.GlobalPosition = откуда;
        if (кроме is not null)
            с.AddCollisionExceptionWith(кроме);
        с.LinearVelocity = куда.Normalized() * СКОРОСТЬ + Vector3.Up * ПОДКИНУТЬ;
        с.BodyEntered += _ => с._удар = true;       // рассыпаться — в следующем кадре, не посреди шага физики
        return с;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_рассыпался)
            return;
        _летит += (float)delta;
        if (_летит > ЖИВЁТ)
        {
            QueueFree();
            return;
        }
        if (Попал?.Invoke(GlobalPosition) == true || _удар)
            Рассыпаться();
    }

    /// <summary>Ближе этого к глазам брызг не видно: у самой камеры частицы —
    /// во весь экран кляксами; там снег ложится на края (`ПодачаUI.Залепило`).</summary>
    public const float БРЫЗГИ_НЕ_БЛИЖЕ = 0.8f;

    /// <summary>Рассыпаться: облачко снега и хруст на месте — и исчезнуть.</summary>
    private void Рассыпаться()
    {
        _рассыпался = true;
        var где = GlobalPosition;
        var родитель = GetParent<Node3D>();
        if (GetViewport().GetCamera3D() is { } глаз && глаз.GlobalPosition.DistanceTo(где) < БРЫЗГИ_НЕ_БЛИЖЕ)
        {
            Хруст(родитель, где);
            QueueFree();
            return;
        }
        var брызги = new CpuParticles3D
        {
            Name = "брызги_снега",
            OneShot = true,
            Emitting = false,
            Amount = 14,
            Lifetime = 0.7,
            Explosiveness = 1f,
            Direction = Vector3.Up,
            Spread = 180,
            InitialVelocityMin = 0.8f,
            InitialVelocityMax = 2.2f,
            Gravity = new Vector3(0, -7f, 0),
            ScaleAmountMin = 0.5f,
            ScaleAmountMax = 1.2f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Mesh = new QuadMesh
            {
                Size = new Vector2(0.07f, 0.07f),
                Material = new StandardMaterial3D
                {
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
                    AlbedoColor = new Color(0.92f, 0.94f, 0.96f),
                    AlbedoTexture = Мир.Пятно(),
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                },
            },
        };
        родитель.AddChild(брызги);
        брызги.GlobalPosition = где;
        брызги.Restart();
        var дерево = GetTree();
        дерево.CreateTimer(1.5).Timeout += () =>
        {
            if (IsInstanceValid(брызги))
                брызги.QueueFree();
        };
        Хруст(родитель, где);
        QueueFree();
    }

    private static void Хруст(Node3D родитель, Vector3 где)
    {
        var звук = Звуки.Точка(родитель, "шаги_снег_1", где, громкость: -4f, размер: 1.5f, дальше_не: 15f);
        if (звук.Stream is { } поток)
            Звуки.Пустить(звук, поток, -4f, 0f);
        else
            звук.QueueFree();
    }
}
