// Новое жильё героя в мире (`Дом.Ядро.Жильё`): две комнаты вдали от двора — пустая квартира
// на Садовой и кабинет в школе. Стены коробками, вещи моделями, лежанка, печка, полка с запасом,
// дверь на улицу; мебель, что идёт на дрова, убывает на глазах. За окном ничего не видно: иней.
//
// Кто где стоит — таблицы `КВАРТИРА` и `КЛАСС`; прочее правило — в ядре, здесь только вид.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    /// <summary>Комната, где герой живёт: что в ней под прицелом и куда он в ней встаёт.</summary>
    public sealed class Комната
    {
        public required Предмет постель, печь, запас, дверь;
        public required Vector3 вход, у_постели, окно;
        public required Aabb внутри;
        public readonly List<Node3D> дрова = new();        // в том порядке, в каком жгут
        public OmniLight3D жар = null!;
        public readonly List<StandardMaterial3D> стёкла = new();
        public Node3D? огонь;
    }

    private readonly Dictionary<string, Комната> _углы_жилья = new(StringComparer.Ordinal);

    public Комната? Комната_жилья(string вид) => _углы_жилья.GetValueOrDefault(вид);

    public bool ВЖилье(Vector3 где) => _углы_жилья.Values.Any(к => к.внутри.HasPoint(где));

    private const string КАБИНЕТЫ = "res://модели/кабинеты/", САДОВАЯ_ВЕЩИ = "res://модели/садовая/";
    private const float ЖИЛ_В = 2.68f;

    // файл, папка, где стоит (от середины пола; +Z — к двери), рыск, номер на дрова (0 — не жгут)
    private static readonly (string файл, string? папка, float x, float y, float z, float рыск, int дрова)[] КВАРТИРА =
    {
        ("bed", null, -2.15f, 0, -1.0f, 0, 0), ("closet", null, -2.33f, 0, 1.2f, 0, 0), ("stove", null, 2.2f, 0, -1.6f, -90, 0),
        ("table", null, 2.12f, 0, 0.3f, 0, 0), ("rug", null, -0.2f, 0.002f, -0.1f, 90, 0),
        ("stool", null, 1.3f, 0, -0.9f, 25, 1), ("chair", null, 1.35f, 0, 0.35f, -80, 2), ("TvSet", САДОВАЯ_ВЕЩИ, -0.95f, 0, -1.84f, 0, 3),
        ("nightstand", null, 0.35f, 0, -1.76f, 90, 4), ("SofaA", САДОВАЯ_ВЕЩИ, -0.55f, 0, 1.66f, 180, 5),
    };

    private static readonly (string файл, string? папка, float x, float y, float z, float рыск, int дрова)[] КЛАСС =
    {
        ("Mats", КАБИНЕТЫ, -2.35f, 0, 2.0f, 0, 0), ("BookRack", КАБИНЕТЫ, 3.2f, 0, 0.75f, -90, 0), ("stove", null, 3.1f, 0, -2.1f, -90, 0),
        ("Blackboard", КАБИНЕТЫ, -3.31f, 0.85f, -0.4f, 90, 0), ("Radiator", КАБИНЕТЫ, -1.7f, 0.08f, -2.6f, 0, 0), ("Radiator", КАБИНЕТЫ, 1.2f, 0.08f, -2.6f, 0, 0),
        ("BookPile", КАБИНЕТЫ, 2.1f, 0, 2.2f, 20, 0),
        ("SchoolChair", КАБИНЕТЫ, -0.6f, 0, -0.25f, 170, 1), ("SchoolChair", КАБИНЕТЫ, 1.15f, 0, -0.2f, 200, 2), ("SchoolChair", КАБИНЕТЫ, 0.2f, 0, 1.75f, 60, 3),
        ("Desk", КАБИНЕТЫ, -0.6f, 0, -1.0f, 180, 4), ("Desk", КАБИНЕТЫ, 1.15f, 0, -1.0f, 180, 5), ("Desk", КАБИНЕТЫ, -0.6f, 0, 0.7f, 180, 6),
        ("Desk", КАБИНЕТЫ, 1.15f, 0, 0.75f, 186, 7), ("DeskStacked", КАБИНЕТЫ, -2.5f, 0, -1.9f, 90, 8), ("DeskStacked", КАБИНЕТЫ, -0.75f, 0, 2.15f, 0, 9),
    };

    private void Жильё_построить()
    {
        string отделка = "res://модели/дом/отделка/";
        _углы_жилья["квартира"] = Комнату("квартира", new Vector3(0, -60, 420), 5.2f, 4.2f, дверь_x: 1.6f, окна: new[] { 0.35f }, ("window", null, new Vector3(1.3f, 1.4f, 0.1f)),
            стены: Триплан(отделка + "oboi_torn.jpg", 1.4f), низ: null, пол: Триплан(отделка + "room_linoleum.jpg", 1.6f, 0.8f), КВАРТИРА);
        _углы_жилья["класс"] = Комнату("класс", new Vector3(40, -60, 420), 7.0f, 5.4f, дверь_x: 1.4f, окна: new[] { -1.7f, 1.2f }, ("Sash", КАБИНЕТЫ, new Vector3(1.6f, 1.6f, 0.2f)),
            стены: Триплан("res://модели/дом/дом_ceiling.jpg", 1.6f), низ: Триплан(отделка + "oil_teal.jpg", 1.6f, 0.6f), пол: Триплан("res://модели/дом/дом_boards.jpg", 1.2f, 0.8f), КЛАСС);
    }

    private Комната Комнату(string вид, Vector3 середина, float ш, float г, float дверь_x, float[] окна, (string файл, string? папка, Vector3 размер) рама,
                            StandardMaterial3D стены, StandardMaterial3D? низ, StandardMaterial3D пол,
                            (string файл, string? папка, float x, float y, float z, float рыск, int дрова)[] вещи)
    {
        Vector3 О(float x, float y, float z) => середина + new Vector3(x, y, z);
        const float Т = 0.2f, ДВ_Ш = 0.9f, ДВ_В = 2.02f, НИЗ = 1.5f;
        float х = ш / 2, з = г / 2;
        Коробка(пол, new Vector3(ш + 0.4f, 0.2f, г + 0.4f), О(0, -0.1f, 0));
        Коробка(Триплан("res://модели/дом/дом_ceiling.jpg", 1.6f), new Vector3(ш + 0.4f, 0.2f, г + 0.4f), О(0, ЖИЛ_В + 0.1f, 0));
        // стена кусками от низа до верха; понизу — масляная краска, где она есть
        void Стена(Vector3 размер, Vector3 где)
        {
            Коробка(стены, размер, О(где.X, где.Y, где.Z));
            float от = где.Y - размер.Y / 2, до = MathF.Min(НИЗ, где.Y + размер.Y / 2);
            if (низ is not null && до > от + 0.05f)
                Меш(низ, new Vector3(размер.X + 0.012f, до - от, размер.Z + 0.012f), О(где.X, (от + до) / 2, где.Z));
        }
        Стена(new(Т, ЖИЛ_В, г + 0.4f), new(-х - Т / 2, ЖИЛ_В / 2, 0));
        Стена(new(Т, ЖИЛ_В, г + 0.4f), new(х + Т / 2, ЖИЛ_В / 2, 0));
        Стена(new(х + дверь_x - ДВ_Ш / 2, ЖИЛ_В, Т), new((-х + дверь_x - ДВ_Ш / 2) / 2, ЖИЛ_В / 2, з + Т / 2));
        Стена(new(х - дверь_x - ДВ_Ш / 2, ЖИЛ_В, Т), new((х + дверь_x + ДВ_Ш / 2) / 2, ЖИЛ_В / 2, з + Т / 2));
        Стена(new(ДВ_Ш, ЖИЛ_В - ДВ_В, Т), new(дверь_x, (ЖИЛ_В + ДВ_В) / 2, з + Т / 2));
        // дальняя стена — с проёмами окон
        var р = рама.размер;
        const float ПОДОК = 0.85f;
        float край = -х;
        foreach (float ox in окна)
        {
            Стена(new(ox - р.X / 2 - край, ЖИЛ_В, Т), new((край + ox - р.X / 2) / 2, ЖИЛ_В / 2, -з - Т / 2));
            Стена(new(р.X, ПОДОК, Т), new(ox, ПОДОК / 2, -з - Т / 2));
            Стена(new(р.X, ЖИЛ_В - ПОДОК - р.Y, Т), new(ox, (ЖИЛ_В + ПОДОК + р.Y) / 2, -з - Т / 2));
            край = ox + р.X / 2;
        }
        Стена(new(х - край, ЖИЛ_В, Т), new((край + х) / 2, ЖИЛ_В / 2, -з - Т / 2));

        var дерево = Триплан("res://модели/дом/дом_painted_wood.jpg", 1.0f, 0.7f);
        дерево.AlbedoColor = new Color("#7d6a55");
        foreach (float бок in new[] { -1f, 1f })
            Меш(дерево, new Vector3(0.09f, ДВ_В + 0.09f, 0.03f), О(дверь_x + бок * (ДВ_Ш / 2 + 0.045f), (ДВ_В + 0.09f) / 2, з - 0.01f));
        Меш(дерево, new Vector3(ДВ_Ш + 0.18f, 0.09f, 0.03f), О(дверь_x, ДВ_В + 0.045f, з - 0.01f));
        var полотно = Коробка(дерево, new Vector3(ДВ_Ш, ДВ_В, 0.06f), О(дверь_x, ДВ_В / 2, з + 0.05f));
        Меш(Материал(new Color("#3a3a3a"), 0.5f), new Vector3(0.12f, 0.03f, 0.05f), О(дверь_x - 0.33f, 1.02f, з));
        полотно.Name = "дверь_жилья_" + вид;

        var к = new Комната
        {
            внутри = new Aabb(О(-х - 0.3f, -0.6f, -з - 0.3f), new Vector3(ш + 0.6f, ЖИЛ_В + 0.8f, г + 0.6f)),
            вход = О(дверь_x, 0.05f, з - 0.7f),
            окно = О(окна[0], ПОДОК + р.Y / 2, -з),
            дверь = Предмет.Вокруг(this, new Aabb(О(дверь_x - ДВ_Ш / 2, 0, з - 0.05f), new Vector3(ДВ_Ш, ДВ_В, 0.12f)), 0.05f, "дверь_жилья"),
            постель = null!, печь = null!, запас = null!,
            у_постели = О(вещи[0].x + (вещи[0].файл == "bed" ? 1.0f : 0.0f), 0.05f, вещи[0].z - (вещи[0].файл == "bed" ? 0.0f : 1.15f)),
        };
        foreach (float ox in окна)
        {
            var стекло = new StandardMaterial3D
            {
                AlbedoColor = new Color("#c9d6de"), Roughness = 0.9f, EmissionEnabled = true, Emission = new Color("#a9c0d2"), EmissionEnergyMultiplier = 0.5f,
            };
            к.стёкла.Add(стекло);
            Меш(стекло, new Vector3(р.X, р.Y, 0.02f), О(ox, ПОДОК + р.Y / 2, -з - 0.12f));
            Мебель_в_мир(рама.файл, null, О(ox, ПОДОК, -з - 0.05f), 0, вписать: р, твёрдо: false, папка: рама.папка);
        }
        foreach (var в in вещи.OrderBy(в => в.дрова))
        {
            if (Мебель_в_мир(в.файл, null, О(в.x, в.y, в.z), в.рыск, папка: в.папка) is not { } а || _последняя_мебель is not { } где)
                continue;
            var рамка = new Aabb(где.Position + new Vector3(-а.Size.X / 2, 0, -а.Size.Z / 2), а.Size);
            if (в.рыск is 90 or -90)
                рамка = new Aabb(где.Position + new Vector3(-а.Size.Z / 2, 0, -а.Size.X / 2), new Vector3(а.Size.Z, а.Size.Y, а.Size.X));
            Предмет Область(string имя) => Предмет.Вокруг(this, рамка with { Size = рамка.Size with { Y = MathF.Min(рамка.Size.Y, 1.9f) } }, 0.08f, имя);
            switch (в.файл)
            {
                case "bed" or "Mats":
                    к.постель = Область("постель_жилья");
                    break;
                case "closet" or "BookRack":
                    к.запас = Область("запас_жилья");
                    break;
                case "stove":
                    к.печь = Область("печь_жилья");
                    к.огонь = где.FindChildren("*", "MeshInstance3D", true, false).OfType<Node3D>().FirstOrDefault(н => н.Name.ToString().Contains("fire"));
                    к.жар = new OmniLight3D { Position = где.Position + new Vector3(-0.6f, 0.5f, 0), LightColor = new Color("#ff9a4a"), LightEnergy = 0, OmniRange = 5.5f };
                    AddChild(к.жар);
                    break;
            }
            if (в.дрова > 0)
                к.дрова.Add(где);
        }
        // свеча: ночью в комнате не тьма, а угол света
        var огарок = вид == "квартира" ? О(2.12f, 0.77f, 0.7f) : О(2.95f, 1.24f, 0.4f);
        Меш(Материал(new Color("#e8dfc4"), 0.6f), new Vector3(0.04f, 0.09f, 0.04f), огарок + new Vector3(0, 0.045f, 0));
        var пламя = Материал(new Color("#ffd080"), 0.4f);
        (пламя.EmissionEnabled, пламя.Emission, пламя.EmissionEnergyMultiplier) = (true, new Color("#ffb050"), 3f);
        Меш(пламя, new Vector3(0.014f, 0.035f, 0.014f), огарок + new Vector3(0, 0.11f, 0));
        AddChild(new OmniLight3D { Position = огарок + new Vector3(-0.12f, 0.3f, 0), LightColor = new Color("#ffc98a"), LightEnergy = 0.75f, OmniRange = MathF.Max(ш, г) });
        AddChild(new OmniLight3D { Name = "день_" + вид, Position = к.окно + new Vector3(0, 0.1f, 0.9f), LightColor = new Color("#c3d3e2"), LightEnergy = 0.5f, OmniRange = MathF.Max(ш, г) });
        // чтобы углы не проваливались в чёрное: слабый холодный свет от снега за окном
        AddChild(new OmniLight3D { Position = О(-0.4f, 1.9f, 0.6f), LightColor = new Color("#8fa3c0"), LightEnergy = 0.45f, OmniRange = MathF.Max(ш, г) * 1.3f, OmniAttenuation = 0.6f });
        return к;
    }

    /// <summary>Как сейчас в комнате: топится ли, сколько мебели ещё цело, сколько света за окном (0…1).</summary>
    public void Жильё_вид(string вид, bool топится, int мебели, double день)
    {
        if (Комната_жилья(вид) is not { } к)
            return;
        for (int i = 0; i < к.дрова.Count; i++)
        {
            bool цела = к.дрова.Count - i <= мебели;
            к.дрова[i].Visible = цела;
            foreach (var т in к.дрова[i].FindChildren("*", "CollisionShape3D", true, false).OfType<CollisionShape3D>())
                т.Disabled = !цела;
        }
        к.жар.LightEnergy = топится ? 1.6f : 0f;
        if (к.огонь is not null)
            к.огонь.Visible = топится;
        foreach (var с in к.стёкла)
        {
            // ночью иней сам темнеет: белый прямоугольник в тёмной стене — это день
            с.EmissionEnergyMultiplier = 0.04f + 0.6f * (float)день;
            с.AlbedoColor = new Color("#2c3542").Lerp(new Color("#c9d6de"), (float)день);
        }
        if (GetNodeOrNull<OmniLight3D>("день_" + вид) is { } свет)
            свет.LightEnergy = 0.6f * (float)день;
    }
}
