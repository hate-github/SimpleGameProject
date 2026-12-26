// Лезут в окно ночью (26.12.2026, docs/ПЛАН_НАЛЁТЫ.md, Э5; ведёт `ДомУзел.Окном.cs`).
//
// С крыши вниз — верёвка мимо окна комнаты; по ней спускается один, руками над головой, ногами к стене.
// Не сняли — бьёт стекло и спрыгивает с подоконника. Сняли выстрелом — срывается в снег (дальше тело под окном —
// `Мир.Тело.cs`); в стекле — дырка от пули, она там и до конца жизни.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    private Node3D? _верёвка_с_крыши, _дырка_в_стекле, _упал_под_окно;

    /// <summary>Верёвка: насколько она от стекла и откуда, выше окна, начинают спуск.</summary>
    private const float ВЕРЁВКА_ОТ = 0.42f, СПУСК_С = 2.6f;

    /// <summary>Окно комнаты: где висит против него, откуда шагает с подоконника, куда спрыгнул, середина стекла.</summary>
    public (Vector3 висит, Vector3 подоконник, Vector3 ступил, Vector3 стекло)? Вход_в_окно
    {
        get
        {
            if (_окно_комнаты is not Vector3 о)
                return null;
            var внутрь = Окно_комнаты_внутрь;
            float пол = о.Y - 1.5f;
            return (о with { Y = пол + ПОДОКОННИК - 0.25f } - внутрь * ВЕРЁВКА_ОТ, о with { Y = пол + ПОДОКОННИК } - внутрь * 0.1f,
                    о with { Y = пол } + внутрь * 0.75f, о with { Y = пол + (ПОДОКОННИК + ПЕРЕМЫЧКА) / 2 });
        }
    }

    /// <summary>Где проснуться: на ногах, у стены против окна — откуда его видно. За решёткой видно хуже: ближе.</summary>
    public (Vector3 где, float рыск)? Против_окна(bool решётка = false)
    {
        if (Вход_в_окно is not var (_, _, _, стекло) || _навигация is null)
            return null;
        var внутрь = Окно_комнаты_внутрь;
        var вбок = внутрь.Cross(Vector3.Up);
        float пол = _окно_комнаты!.Value.Y - 1.5f;
        foreach (float даль in решётка ? new[] { 1.7f, 1.5f, 1.9f, 2.2f, 2.5f } : new[] { 2.9f, 2.5f, 2.1f, 1.7f })
            foreach (float сбоку in new[] { 0f, 0.4f, -0.4f, 0.8f, -0.8f })
            {
                var где = (_окно_комнаты.Value + внутрь * даль + вбок * сбоку) with { Y = пол };
                if (_навигация.Путь(где, где + внутрь * 0.05f) is not { Length: > 0 } путь || В_плане(путь[0], где) > 0.12f
                    || !Лицо_видно(где + Vector3.Up * 1.6f, стекло + внутрь * 0.2f))
                    continue;
                return (где, Mathf.Atan2(внутрь.X, внутрь.Z));
            }
        return null;
    }

    /// <summary>Верёвка с крыши мимо окна.</summary>
    public void Верёвка_с_крыши(bool да)
    {
        if (_верёвка_с_крыши is not null && IsInstanceValid(_верёвка_с_крыши))
            _верёвка_с_крыши.QueueFree();
        _верёвка_с_крыши = null;
        _иней?.SetShaderParameter("frost", _иней_сила);
        Стекло_чистое(false);
        if (!да || Вход_в_окно is not var (висит, _, _, _))
            return;
        const float ДЛИНА = 9f;
        AddChild(_верёвка_с_крыши = new Node3D { Name = "roof_rope", Position = висит + Vector3.Up * 1.0f });
        _верёвка_с_крыши.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.014f, BottomRadius = 0.014f, Height = ДЛИНА, RadialSegments = 6 },
            MaterialOverride = Материал(new Color("#8d7a58"), 1f),
            Position = Vector3.Up * (ДЛИНА / 2 - 2.2f),
            Layers = 1u | СЛОЙ_ВЕРЁВКИ,
        });
        // с крыши ему светят фонарём: без света за стеклом ночью не видно никого
        var фонарь = new SpotLight3D
        {
            LightColor = new Color("#f4ecd0"), LightEnergy = 9f, SpotRange = 14f, SpotAngle = 24f, SpotAttenuation = 0.5f,
            ShadowEnabled = false, LightCullMask = СЛОЙ_ВЕРЁВКИ,
            Position = Vector3.Up * 4.6f + Окно_комнаты_внутрь * 1.1f,
        };
        _верёвка_с_крыши.AddChild(фонарь);
        фонарь.LookAt(висит + Vector3.Up * 0.8f, Окно_комнаты_внутрь);
        // и свет из комнаты — ему в грудь: тёмная куртка на тёмном дворе
        _верёвка_с_крыши.AddChild(new OmniLight3D
        {
            LightColor = new Color("#ffd9a0"), LightEnergy = 3.2f, OmniRange = 5f, OmniAttenuation = 0.7f, ShadowEnabled = false,
            LightCullMask = СЛОЙ_ВЕРЁВКИ, Position = Окно_комнаты_внутрь * 1.9f + Vector3.Up * 0.5f,
        });
        // узора на стекле нет: иначе за ним пятно, а не человек
        Иней_вещество().SetShaderParameter("frost", 0f);
        Стекло_чистое(true);
    }

    private const uint СЛОЙ_ВЕРЁВКИ = 1u << 18;

    /// <summary>Мутное стекло рамы — прозрачным, пока за ним человек; и обратно.</summary>
    private void Стекло_чистое(bool да)
    {
        foreach (var с in _стёкла_комнаты)
            if (IsInstanceValid(с))
                с.MaterialOverride = !да ? null : new StandardMaterial3D
                {
                    AlbedoColor = new Color(0.72f, 0.78f, 0.84f, 0.03f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.35f,
                };
    }

    /// <summary>Фигура на верёвке: появляется над окном. Дальше её ведёт <see cref="Висит_у_окна"/>.</summary>
    public Сосед3D? Повис(string id, string имя)
    {
        if (Вход_в_окно is not var (висит, _, _, _))
            return null;
        _соседи ??= Узел("соседи");
        _бегут.Add(id);
        Из_гостей_вон(id);
        if (!_люди.TryGetValue(id, out var ф) || !IsInstanceValid(ф))
        {
            ф = Фигура(id, имя);
            _соседи.AddChild(ф);
            _люди[id] = ф;
        }
        ф.Держать(Руки.ПУСТЫ, new Движение(Анимация.Sit));
        var внутрь = Окно_комнаты_внутрь;
        var где = висит + Vector3.Up * СПУСК_С;
        ф.Position = где;
        ф.Встать(где, Mathf.RadToDeg(Mathf.Atan2(-внутрь.X, -внутрь.Z)), $"сосед_{id}_ворвался", твёрдый: false);
        foreach (var м in ф.FindChildren("*", nameof(VisualInstance3D), true, false).OfType<VisualInstance3D>())
            м.Layers |= СЛОЙ_ВЕРЁВКИ;
        Висит_у_окна(ф, 0, 0);
        return ф;
    }

    /// <summary>Доля спуска: 0 — над окном, 1 — против стекла. <paramref name="прильнул"/> — упёрся в раму, лицо у стекла.</summary>
    public void Висит_у_окна(Сосед3D ф, double доля, double t, double прильнул = 0)
    {
        if (Вход_в_окно is not var (висит, _, _, _) || !IsInstanceValid(ф))
            return;
        var вдоль = Окно_комнаты_внутрь.Cross(Vector3.Up);
        ф.Position = висит + Vector3.Up * СПУСК_С * (float)(1 - доля) + вдоль * 0.05f * Mathf.Sin((float)t * 2.1f)
                     + Окно_комнаты_внутрь * Mathf.Lerp(-0.28f, -0.14f, (float)прильнул);
        // перехватывает: руки по очереди выше головы, на верёвке
        var верёвка = висит with { Y = ф.Position.Y };
        float ход = 0.11f * Mathf.Sin((float)t * 5.2f);
        ф.Висит_за = (верёвка + Vector3.Up * (1.78f + ход) + вдоль * 0.03f, верёвка + Vector3.Up * (1.66f - ход) - вдоль * 0.03f);
    }

    /// <summary>Решётка окна комнаты вздрогнула: ногами в раму.</summary>
    public void Решётка_дрогнула()
    {
        if (_окно_комнаты is not Vector3 о)
            return;
        foreach (var (что, id) in _свои_укрепления)
        {
            if (id != "решётка" || !IsInstanceValid(что) || !что.IsVisibleInTree() || что.GetChildOrNull<Node3D>(0) is not { } прут
                || прут.GlobalPosition.DistanceTo(о) > 2.5f)
                continue;
            var где = что.Position;
            var вдоль = Окно_комнаты_внутрь;
            var ход = что.CreateTween();
            foreach (float на in new[] { 0.022f, -0.012f, 0.007f, -0.003f })
                ход.TweenProperty(что, "position", где + вдоль * на, 0.045);
            ход.TweenProperty(что, "position", где, 0.05);
        }
    }

    /// <summary>Выбил окно: стекла нет, доски и плёнка — в сторону; осколки в комнату. Как стало, скажет дом (`Ковёр_дома`).</summary>
    public void Окно_вышибить()
    {
        if (Вход_в_окно is not var (_, _, _, стекло))
            return;
        foreach (var с in _стёкла_комнаты)
            if (IsInstanceValid(с))
                с.Visible = false;
        // в комнате светит комната, а не их фонарь
        if (_верёвка_с_крыши is not null && IsInstanceValid(_верёвка_с_крыши))
            foreach (var л in _верёвка_с_крыши.GetChildren().OfType<Light3D>())
                л.Visible = false;
        foreach (var (что, _) in _построено)
            if (IsInstanceValid(что) && что.Visible && В_окне(что, стекло))
                что.Visible = false;
        if (_ковёр_окно is not null && IsInstanceValid(_ковёр_окно))
            _ковёр_окно.Visible = false;
        var внутрь = Окно_комнаты_внутрь;
        Осколки(стекло + внутрь * 0.1f, внутрь + Vector3.Up * 0.15f, 46, new Vector3(0.07f, 0.09f, 0.006f), new Color("#b9cbd6"), 3.4f);
        Осколки(стекло + внутрь * 0.05f, внутрь * 0.6f + Vector3.Down * 0.2f, 30, new Vector3(0.03f, 0.04f, 0.005f), new Color("#dbe6ec"), 2.0f);
    }

    /// <summary>Дырка от пули там, где взгляд <paramref name="глаза"/> → <paramref name="в_кого"/> проходит стекло.</summary>
    public void Дырка_в_стекле(Vector3 глаза, Vector3 в_кого)
    {
        Дырку_убрать();
        if (Вход_в_окно is not var (_, _, _, стекло) || _стёкла_комнаты.FirstOrDefault(с => IsInstanceValid(с)) is not { } лист)
            return;
        var внутрь = Окно_комнаты_внутрь;
        float к = (стекло - глаза).Dot(внутрь) / Mathf.Min(-0.05f, (в_кого - глаза).Dot(внутрь));
        var где = глаза + (в_кого - глаза) * к;
        // не выше и не ниже самого стекла
        где.Y = Mathf.Clamp(где.Y, стекло.Y - (ПЕРЕМЫЧКА - ПОДОКОННИК) / 2 + 0.2f, стекло.Y + (ПЕРЕМЫЧКА - ПОДОКОННИК) / 2 - 0.2f);
        _дырка_в_стекле = new Node3D { Name = "bullet_hole", TopLevel = true };
        лист.AddChild(_дырка_в_стекле);             // видна, пока видно стекло
        _дырка_в_стекле.GlobalTransform = new Transform3D(Basis.LookingAt(-внутрь, Vector3.Up), где + внутрь * 0.04f);
        var край = Материал(new Color("#e9f1f5"), 0.5f);
        var р = new System.Random(_своя * 31 + 7);
        _дырка_в_стекле.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.016f, BottomRadius = 0.016f, Height = 0.004f, RadialSegments = 10 },
            MaterialOverride = Материал(new Color("#0b0d12"), 1f), RotationDegrees = new Vector3(90, 0, 0),
        });
        for (int i = 0; i < 11; i++)
        {
            float угол = Mathf.Tau * (i + 0.7f * (float)р.NextDouble()) / 11, длина = 0.07f + 0.2f * (float)р.NextDouble();
            var луч = new Vector3(Mathf.Cos(угол), Mathf.Sin(угол), 0);
            _дырка_в_стекле.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(длина, 0.0035f, 0.002f) }, MaterialOverride = край,
                Position = луч * (0.018f + длина / 2), Rotation = new Vector3(0, 0, угол),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
    }

    private void Дырку_убрать()
    {
        if (_дырка_в_стекле is not null && IsInstanceValid(_дырка_в_стекле))
            _дырка_в_стекле.QueueFree();
        _дырка_в_стекле = null;
    }

    /// <summary>Сорвался с верёвки: вниз, на спину, в снег.</summary>
    public void Сорвался(string id, System.Action<Vector3> упал)
    {
        if (!_люди.Remove(id, out var ф) || !IsInstanceValid(ф))
            return;
        _бегут.Remove(id);
        Сорвавшегося_убрать();
        _упал_под_окно = ф;
        ф.Name = "body_in_snow";
        ф.CollisionLayer = 0u;
        ф.Висит_за = null;
        ф.SetProcess(false);
        var висел = ф.Transform;
        var наружу = -Окно_комнаты_внутрь;
        var земля = (висел.Origin + наружу * 0.9f) with { Y = Земля_под(висел.Origin + наружу * 0.9f) + 0.06f };
        var лежит = new Transform3D(висел.Basis * new Basis(Vector3.Up, 0.5f) * new Basis(Vector3.Right, Mathf.Pi / 2 - 0.03f), земля);
        float за = Mathf.Sqrt(2f * Mathf.Max(0.5f, висел.Origin.Y - земля.Y) / 9.8f);
        var ход = ф.CreateTween();
        ход.TweenMethod(Callable.From((float t) => ф.Transform = new Transform3D(
            висел.Basis.Orthonormalized().Slerp(лежит.Basis.Orthonormalized(), t), висел.Origin.Lerp(земля, t) with { Y = Mathf.Lerp(висел.Origin.Y, земля.Y, t * t) })),
            0f, 1f, за);
        ход.TweenCallback(Callable.From(() =>
        {
            упал(земля);
            Осколки(земля + Vector3.Up * 0.1f, Vector3.Up, 22, new Vector3(0.05f, 0.05f, 0.05f), new Color("#e8eef4"), 2.2f);
        }));
    }

    /// <summary>Сцена кончилась: тело под окном кладёт уже `Мир.Тело.cs` — двух там не лежит.</summary>
    public void Сорвавшегося_убрать()
    {
        if (_упал_под_окно is not null && IsInstanceValid(_упал_под_окно))
            _упал_под_окно.QueueFree();
        _упал_под_окно = null;
    }

    /// <summary>Новая жизнь, другой дом: ни верёвки, ни дырки, ни тела.</summary>
    public void Окном_сначала()
    {
        Верёвка_с_крыши(false);
        Дырку_убрать();
        Сорвавшегося_убрать();
    }
}
