// Налёт на героя в мире (26.12.2026, docs/ПЛАН_НАЛЁТЫ.md): своя дверь трескается под ударами, слетает с петель
// и лежит в прихожей; тот, кто ворвался, бежит к герою по квартире; убитый падает, где стоял.
// Когда что — `ДомУзел.Осада.cs` и `ДомУзел.Прорыв.cs`, правила — `Дом.Ядро/Петля/Осада.cs`, `Дом.Экран/Трещины.cs`.

using Godot;
using Дом.Экран;
using Дом.Ядро;

namespace Дом.Годот;

public partial class Мир
{
    private bool _выбита;                       // полотно лежит в прихожей
    private readonly List<(MeshInstance3D м, double с_доли)> _трещины = new();
    private Tween? _дверь_падает;
    private readonly List<Сосед3D> _упали = new();
    private float _побита;

    private const float ДВЕРЬ_ПАДАЕТ = 0.34f, ПОБИТАЯ_ВИСИТ = 2.6f;      // секунд; градусов, на сколько её отжали к концу

    /// <summary>Своя дверь выломана — для проб и колеса.</summary>
    public bool Дверь_выбита => _выбита;

    /// <summary>Насколько своя дверь побита: 0 — цела, 1 — сейчас вылетит.</summary>
    public void Дверь_побита(double доля)
    {
        if (_своя_створка is not { } створка || !IsInstanceValid(створка) || _выбита)
            return;
        if (_трещины.Count == 0 || !IsInstanceValid(_трещины[0].м) || _трещины[0].м.GetParent() != створка)
        {
            if (доля <= 0)
                return;
            Трещины_положить(створка);
        }
        foreach (var (м, с) in _трещины)
            м.Visible = доля >= с;
        _побита = (float)(доля * доля);
        Своя_поставить();
    }

    private MultiMeshInstance3D? _вмятины_двери;

    /// <summary>Вмятины от своего же молотка — на своей створке изнутри (`Укрепления.вмятины`): метры от середины
    /// к ручке и от пола.</summary>
    public void Дверь_избита(IReadOnlyList<(float к_ручке, float высота)>? вмятины)
    {
        if (_своя_створка is not { } створка || !IsInstanceValid(створка))
            return;
        bool есть = _вмятины_двери is { } были && IsInstanceValid(были) && были.GetParent() == створка;
        int надо = вмятины?.Count ?? 0;
        if (!есть && надо == 0 || есть && _вмятины_двери!.Multimesh.InstanceCount == надо && надо < Укрепления.ВМЯТИН)
            return;
        if (!есть)
            створка.AddChild(_вмятины_двери = new MultiMeshInstance3D
            {
                MaterialOverride = new ShaderMaterial { Shader = Стол3D.СЛЕД }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new QuadMesh { Size = Vector2.One } },
            });
        var сетка = _вмятины_двери!.Multimesh;
        сетка.InstanceCount = надо;
        float низ = СвояДверь.ВЫСОТА_СЕРЕДИНЫ;
        for (int i = 0; i < надо; i++)
        {
            var (к_ручке, высота) = вмятины![i];
            float зерно = (к_ручке * 37.7f + высота * 91.3f) % 1f, ш = 0.076f * (0.85f + 0.3f * Mathf.Abs(зерно));
            // квадрат лицом в квартиру, верхом вверх
            var лицом = new Vector3(-_своя_в_дом, 0, 0);
            var где = new Vector3(-_своя_в_дом * (СвояДверь.ТОЛЩИНА / 2 + 0.002f + 0.0004f * i / Укрепления.ВМЯТИН), высота - низ, -_своя_знак * к_ручке);
            сетка.SetInstanceTransform(i, new Transform3D(new Basis(Vector3.Up.Cross(лицом) * ш, Vector3.Up * ш, лицом), где));
            сетка.SetInstanceCustomData(i, new Color(Mathf.Abs(зерно), 0f, 0.8f, 0f));
        }
    }

    private void Трещины_положить(StaticBody3D створка)
    {
        _трещины.Clear();
        // излом — светлое сырое дерево, в середине — темнота насквозь: на тёмном дерматине одна чёрная не видна
        var щепа = _щепа = new StandardMaterial3D { AlbedoColor = ЩЕПА, Roughness = 1f, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        var тьма = new StandardMaterial3D { AlbedoColor = new Color("#0d0a08"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        float лицо = Дом.Экран.СвояДверь.ТОЛЩИНА / 2 + 0.004f;
        // ручка — у края, противоположного петле
        foreach (var т in Дом.Экран.Трещины.Узор(_своя * 31 + 7, -_своя_знак))
        {
            var м = new MeshInstance3D { Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            foreach (var (ширина, над, краска) in new[] { (2.4f, 0f, щепа), (1f, 0.0015f, тьма) })
            {
                var сетка = new SurfaceTool();
                сетка.Begin(Mesh.PrimitiveType.Triangles);
                for (int i = 1; i < т.точки.Count; i++)
                {
                    var (x0, y0) = т.точки[i - 1];
                    var (x1, y1) = т.точки[i];
                    float a = ширина * т.толщина * (1f - (i - 1f) / т.точки.Count) / 2, b = ширина * т.толщина * (1f - (float)i / т.точки.Count) / 2;
                    foreach (float x in new[] { лицо + над, -лицо - над })
                    {
                        сетка.SetNormal(new Vector3(Mathf.Sign(x), 0, 0));
                        foreach (var в in new[] { (y0, x0 - a), (y0, x0 + a), (y1, x1 + b), (y0, x0 - a), (y1, x1 + b), (y1, x1 - b) })
                            сетка.AddVertex(new Vector3(x, в.Item1, в.Item2));
                    }
                }
                сетка.SetMaterial(краска);
                м.Mesh = сетка.Commit((ArrayMesh?)м.Mesh);
            }
            створка.AddChild(м);
            _трещины.Add((м, т.с_доли));
        }
        // пробоины: щепа по краю, темнота внутри — веером от середины
        foreach (var (край, с_доли) in Дом.Экран.Трещины.Пробоины(_своя * 31 + 7, -_своя_знак))
        {
            var м = new MeshInstance3D { Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            float cx = край.Average(т => т.вдоль), cy = край.Average(т => т.вверх);
            foreach (var (доля, над, краска) in new[] { (1f, 0.003f, щепа), (0.68f, 0.0045f, тьма) })
            {
                var сетка = new SurfaceTool();
                сетка.Begin(Mesh.PrimitiveType.Triangles);
                for (int i = 0; i < край.Count; i++)
                {
                    var (x0, y0) = край[i];
                    var (x1, y1) = край[(i + 1) % край.Count];
                    foreach (float x in new[] { лицо + над, -лицо - над })
                    {
                        сетка.SetNormal(new Vector3(Mathf.Sign(x), 0, 0));
                        сетка.AddVertex(new Vector3(x, cy, cx));
                        сетка.AddVertex(new Vector3(x, cy + (y0 - cy) * доля, cx + (x0 - cx) * доля));
                        сетка.AddVertex(new Vector3(x, cy + (y1 - cy) * доля, cx + (x1 - cx) * доля));
                    }
                }
                сетка.SetMaterial(краска);
                м.Mesh = сетка.Commit((ArrayMesh?)м.Mesh);
            }
            створка.AddChild(м);
            _трещины.Add((м, с_доли));
        }
    }

    /// <summary>Щепки от удара — внутрь квартиры, от замка.</summary>
    public void Щепки_двери(int сколько = 9)
    {
        if (Своя_дверь_где is not { } д)
            return;
        var (вдоль, вверх) = Дом.Экран.Трещины.Удар(-_своя_знак);
        Осколки(д.проём + new Vector3(-д.в_дом * 0.08f, вверх, вдоль), new Vector3(-д.в_дом, 0.35f, 0), сколько, new Vector3(0.07f, 0.012f, 0.018f), new Color("#6b4a2e"), 2.6f);
    }

    /// <summary>Осколки: щепа, куски штукатурки и кирпича, стекло — летят и падают.</summary>
    private void Осколки(Vector3 где, Vector3 куда, int сколько, Vector3 размер, Color цвет, float скорость)
    {
        var ч = new CpuParticles3D
        {
            OneShot = true, Emitting = false, Amount = сколько, Lifetime = 1.1, Explosiveness = 0.95f,
            Direction = куда, Spread = 38, InitialVelocityMin = скорость * 0.5f, InitialVelocityMax = скорость, Gravity = new Vector3(0, -8.5f, 0),
            AngularVelocityMin = -540, AngularVelocityMax = 540, ScaleAmountMin = 0.4f, ScaleAmountMax = 1.3f, ParticleFlagRotateY = true,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Mesh = new BoxMesh { Size = размер, Material = Материал(цвет, 0.9f) },
        };
        AddChild(ч);
        ч.GlobalPosition = где;
        ч.Restart();
        GetTree().CreateTimer(1.6).Timeout += () =>
        {
            if (IsInstanceValid(ч))
                ч.QueueFree();
        };
    }

    /// <summary>
    /// Выломана или на месте — по правилу дома. На глазах (<paramref name="сразу"/> — нет) полотно слетает
    /// и ложится; навесили — снова ходит на петле. Зовётся на каждом вопросе: то же самое — не трогает.
    /// </summary>
    public void Дверь_выбить(bool да, bool сразу)
    {
        if (_своя_створка is not { } створка || !IsInstanceValid(створка) || да == _выбита)
            return;
        _дверь_падает?.Kill();
        if (!да)
        {
            _выбита = false;
            _побита = 0f;
            foreach (var (м, _) in _трещины)
                if (IsInstanceValid(м))
                    м.Visible = false;
            _своя_открыта = 0f;
            _своя_сразу = true;
            Своя_поставить();
            return;
        }
        if (!сразу)
        {
            Дверь_побита(1.0);
            Щепки_двери(26);
        }
        var лежит = Лежачая_дверь();
        _выбита = true;
        _своя_открыта = 1f;
        _своя_рукой = _своя_силой = _своя_разговору = false;
        створка.CollisionLayer = 0u;
        if (сразу)
        {
            створка.Transform = лежит;
            return;
        }
        var стояла = створка.Transform;
        _дверь_падает = CreateTween();
        _дверь_падает.TweenMethod(Callable.From((float t) =>
        {
            if (!IsInstanceValid(створка))
                return;
            float к = t * t;                                  // срывается — и бьётся об пол
            var т = стояла.InterpolateWith(лежит, к);
            створка.Transform = т with { Origin = т.Origin + Vector3.Up * 0.35f * Mathf.Sin(Mathf.Pi * t) * (1f - t) };
        }), 0f, 1f, ДВЕРЬ_ПАДАЕТ);
    }

    /// <summary>Где лежит выломанное полотно: внутрь от проёма, где ему есть место, — в узком коридоре вдоль него.</summary>
    private Transform3D Лежачая_дверь()
    {
        float пол = _своя_проём.Y - 1.05f;
        var внутрь = new Vector3(-_своя_в_дом, 0, 0);
        var места = new List<(Vector3 где, Vector3 вдоль)>();
        foreach (float ещё in new[] { 0.2f, 0.4f })
            места.Add((_своя_проём + внутрь * (1.05f + ещё), внутрь));
        foreach (float от in new[] { 0.62f, 0.7f })
            foreach (float вбок in new[] { 0.55f, 0.85f, 1.2f })
                foreach (float знак in new[] { -_своя_знак, _своя_знак })
                    места.Add((_своя_проём + внутрь * от + Vector3.Back * знак * вбок, Vector3.Back * знак));
        var м = места[0];
        if (GetWorld3D()?.DirectSpaceState is { } простр)
            foreach (var х in места)
            {
                var коробка = new PhysicsShapeQueryParameters3D
                {
                    Shape = new BoxShape3D { Size = new Vector3(2.0f, 0.5f, 0.86f) },
                    Transform = new Transform3D(new Basis(х.вдоль, Vector3.Up, х.вдоль.Cross(Vector3.Up)), х.где with { Y = пол + 0.4f }),
                    CollisionMask = 1u | Хранилище.СЛОЙ_МЕБЕЛИ,
                    CollideWithAreas = false,
                };
                if (!простр.IntersectShape(коробка, 4).Any(с => с["collider"].As<GodotObject>() is not (Герой or Сосед3D)))
                {
                    м = х;
                    break;
                }
            }
        // наружной стороной вверх: падала внутрь
        var вверх = Vector3.Up * _своя_в_дом;
        var криво = new Basis(Vector3.Up, 0.07f);
        return new Transform3D(криво * new Basis(вверх, м.вдоль, вверх.Cross(м.вдоль)), м.где with { Y = пол + Дом.Экран.СвояДверь.ТОЛЩИНА / 2 + 0.012f });
    }

    /// <summary>Полотно, что лежит в прихожей: по нему открывают колесо.</summary>
    public StaticBody3D? Лежит_дверь => _выбита && _своя_створка is { } с && IsInstanceValid(с) ? с : null;

    // ------------------------------------------------------------ кто ворвался

    /// <summary>Порог, через который входят: дверь, с площадки.</summary>
    public Vector3? С_порога => Своя_дверь_где is { } д ? new Vector3(д.проём.X + д.в_дом * 0.85f, д.проём.Y - 1.05f, д.проём.Z) : null;

    /// <summary>
    /// Бежит к герою от <paramref name="откуда"/> и встаёт в <paramref name="не_ближе"/> метрах, лицом к нему.
    /// Пути по сетке нет — встаёт сразу перед ним, где можно встать. Лезет через дыру или окно —
    /// сперва оказывается на <paramref name="ступил"/>: спрыгнул сверху, вылез снизу, шагнул из стены.
    /// </summary>
    public Сосед3D Ворваться(string id, string имя, Дом.Экран.Руки руки, Vector3 откуда, Vector3 герой, float не_ближе, System.Action дошёл, Vector3? ступил = null)
    {
        _соседи ??= Узел("соседи");
        _бегут.Add(id);
        Из_гостей_вон(id);
        if (!_люди.TryGetValue(id, out var ф) || !IsInstanceValid(ф))
        {
            ф = Фигура(id, имя);
            _соседи.AddChild(ф);
            _люди[id] = ф;
        }
        ф.Держать(руки, new Дом.Экран.Движение(Дом.Экран.Анимация.Idle, руки.ассет));
        var порог = ступил ?? откуда;
        var путь = _навигация?.Путь(порог, герой, до_края: true);
        var @out = new List<Vector3> { порог };
        foreach (var т in путь ?? new[] { порог, герой })
        {
            if (В_плане(т, герой) < не_ближе)
            {
                var было = @out[^1];
                float длина = В_плане(было, т), осталось = В_плане(было, герой) - не_ближе;
                if (длина > 0.01f && осталось > 0.05f)
                    @out.Add(было.Lerp(т, Mathf.Clamp(осталось / длина, 0f, 1f)));
                break;
            }
            if (В_плане(@out[^1], т) > 0.05f)
                @out.Add(т);
        }
        var стал = @out[^1] with { Y = герой.Y };
        float лицом = Mathf.RadToDeg(Mathf.Atan2(-(герой.X - стал.X), -(герой.Z - стал.Z)));
        ф.Position = откуда;
        void Встал()
        {
            if (!IsInstanceValid(ф))
                return;
            ф.Встать(ф.Position, лицом, $"сосед_{id}_ворвался", твёрдый: false);
            дошёл();
        }
        void Пошёл()
        {
            if (!IsInstanceValid(ф))
                return;
            if (@out.Count > 1)
            {
                ф.Идти(@out.ToArray(), бегом: true, Встал);
                ф.Рвётся = true;
            }
            else
                Встал();
        }
        if (ступил is not Vector3 с)
        {
            Пошёл();
            return ф;
        }
        // лицом туда, куда лезет; сверху — падает, снизу — подтягивается, из стены и с подоконника — шагает
        float вниз = откуда.Y - с.Y, туда = В_плане(откуда, с) > 0.2f
            ? Mathf.RadToDeg(Mathf.Atan2(-(с.X - откуда.X), -(с.Z - откуда.Z))) : лицом;
        ф.Встать(откуда, туда, $"сосед_{id}_ворвался", твёрдый: false);
        var лезет = ф.CreateTween();
        лезет.TweenMethod(Callable.From((float t) =>
        {
            float вбок = вниз < -0.5f ? Mathf.SmoothStep(0.6f, 1f, t) : t;
            float y = вниз > 0.2f ? Mathf.Lerp(откуда.Y, с.Y, t * t) : Mathf.Lerp(откуда.Y, с.Y, Mathf.Min(1f, t / 0.75f));
            ф.Position = откуда.Lerp(с, вбок) with { Y = y };
        }), 0f, 1f, вниз < -0.5f ? 1.0f : вниз > 1.2f ? 0.5f : 0.45f);
        лезет.TweenCallback(Callable.From(Пошёл));
        return ф;
    }

    /// <summary>Падает навзничь, где стоял, и лежит, пока не разойдутся (`Упавших_убрать`): расстановка его больше не ведёт.</summary>
    public void Упасть(string id)
    {
        if (!_люди.Remove(id, out var ф) || !IsInstanceValid(ф))
            return;
        _бегут.Remove(id);
        _упали.Add(ф);
        ф.Name = "body_fell_" + _упали.Count;
        ф.CollisionLayer = 0u;
        ф.SetProcess(false);
        var стоял = ф.Transform;
        // навзничь: вокруг пяток, от героя; у самого пола — чуть отскочит
        var лежит = new Transform3D(стоял.Basis * new Basis(Vector3.Right, Mathf.Pi / 2 - 0.06f), стоял.Origin + Vector3.Up * 0.12f);
        var ход = ф.CreateTween();
        ход.TweenMethod(Callable.From((float t) => ф.Transform = стоял.InterpolateWith(лежит, t * t)), 0f, 1f, 0.55f);
        ход.TweenMethod(Callable.From((float t) => ф.Transform = лежит with { Origin = лежит.Origin + Vector3.Up * 0.05f * Mathf.Sin(Mathf.Pi * t) }), 0f, 1f, 0.16f);
    }

    public void Упавших_убрать()
    {
        foreach (var ф in _упали)
            if (IsInstanceValid(ф))
                ф.QueueFree();
        _упали.Clear();
    }
}
