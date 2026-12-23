// Укреплённая дверь видна (план ночи 30.11.2026, блок 17; ГДД 15: уровень 2 —
// «укреплённая дверь», уровень 3 — «стальные листы на дверь»). Дом давно
// считает, сколько раз жилец укреплял дверь (`shelter["дверь"]`) и прибил ли
// на неё стальные листы (`shelter["листы"]`), а подъезд показывал все двери
// одинаковыми. Теперь с площадки видно: укреплённая — две доски, набитые
// поперёк; с листами — железо на болтах (доски под ним не видны).
// Что видно — решает экран (`ДверьСнаружи.укреплена`), здесь только доски
// и лист. Сторона площадки у створки — по `в_дом` (туда же смотрит табличка).

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private readonly Dictionary<int, (Node3D доски, Node3D лист)> _укрепления = new();
    private StandardMaterial3D? _доски_двери, _железо_двери;

    /// <summary>Доски на укреплённой створке, лист — на обитой железом.</summary>
    private void Укрепление(ДверьКвартиры д, int уровень, bool листы)
    {
        if (!GodotObject.IsInstanceValid(д.узел))
            return;
        if (!_укрепления.TryGetValue(д.квартира, out var у) || !GodotObject.IsInstanceValid(у.доски))
        {
            _доски_двери ??= Материал(new Color("#6e5638"), 0.9f);
            _железо_двери ??= new StandardMaterial3D
            {
                AlbedoColor = new Color("#5a5f63"),
                Roughness = 0.45f,
                Metallic = 0.6f,
            };
            // лицо створки со стороны площадки: полтолщины у двери своя
            // (доска — 0.07, своя дверь автора — 0.047), наружу — по в_дом
            float лицо = д.в_дом * д.лицо;
            var доски = new Node3D { Name = "доски", Visible = false };
            foreach (float высота in new[] { 0.45f, -0.4f })
                доски.AddChild(new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(0.025f, 0.13f, 1.0f) },
                    MaterialOverride = _доски_двери,
                    Position = new Vector3(лицо + д.в_дом * 0.0125f, высота, 0),
                    RotationDegrees = new Vector3(высота > 0 ? 4 : -3, 0, 0),
                });
            var лист = new Node3D { Name = "лист", Visible = false };
            лист.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.008f, 1.95f, 0.86f) },
                MaterialOverride = _железо_двери,
                Position = new Vector3(лицо + д.в_дом * 0.004f, -0.02f, 0),
            });
            // болты по краю листа
            foreach (float zz in new[] { -0.39f, 0.39f })
                foreach (float yy in new[] { -0.9f, -0.3f, 0.3f, 0.9f })
                    лист.AddChild(new MeshInstance3D
                    {
                        Mesh = new BoxMesh { Size = new Vector3(0.012f, 0.025f, 0.025f) },
                        MaterialOverride = _железо_двери,
                        Position = new Vector3(лицо + д.в_дом * 0.01f, yy, zz),
                    });
            // лист закрыл табличку — номер по нему белилами
            Табличка(лист, д.квартира, д.в_дом, д.лицо + 0.008f, Дом.Экран.НомерДвери.КРАСКА);
            д.узел.AddChild(доски);
            д.узел.AddChild(лист);
            у = (доски, лист);
            _укрепления[д.квартира] = у;
        }
        у.доски.Visible = уровень >= 1 && !листы;
        у.лист.Visible = листы;
    }

    private readonly Dictionary<int, Node3D> _заколочены = new();

    /// <summary>Заколоченная снаружи дверь (блок 7а, `Карантин.Заколотить`):
    /// две доски крест-накрест поверх створки со стороны площадки — поверх
    /// поперечных досок укрепления и листа, на свою толщину дальше.</summary>
    private void Заколочена(ДверьКвартиры д, bool да)
    {
        if (!GodotObject.IsInstanceValid(д.узел))
            return;
        if (!_заколочены.TryGetValue(д.квартира, out var крест) || !GodotObject.IsInstanceValid(крест))
        {
            if (!да)
                return;                     // не строить, пока не заколотили
            _доски_двери ??= Материал(new Color("#6e5638"), 0.9f);
            float лицо = д.в_дом * д.лицо;
            крест = new Node3D { Name = "крест" };
            // створка 0.86 × 1.95: диагональ — 66° к полу, доска короче диагонали,
            // чтобы концы легли на косяк, а не повисли в воздухе
            foreach (float наклон in new[] { 64f, -64f })
                крест.AddChild(new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(0.025f, 0.12f, 2.0f) },
                    MaterialOverride = _доски_двери,
                    Position = new Vector3(лицо + д.в_дом * (наклон > 0 ? 0.04f : 0.066f), -0.02f, 0),
                    RotationDegrees = new Vector3(наклон, 0, 0),
                });
            д.узел.AddChild(крест);
            _заколочены[д.квартира] = крест;
        }
        крест.Visible = да;
    }
}
