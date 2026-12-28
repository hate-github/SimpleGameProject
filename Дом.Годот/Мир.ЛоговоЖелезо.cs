// Железо и ящики в квартире старика (29.12.2026, F2 № 30). Где что — `Дом.Экран.ЖелезоЛогова`; здесь — сетки:
// листы одной картинки — одним куском, рёбра и балки — швеллером, короб вентиляции, ящики с подписями.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    private const string ЖЕЛЕЗО_ЛОГОВА = "res://модели/логово/";
    private static readonly string[] ЛИСТЫ_ЛОГОВА = { "sheet_steel", "sheet_rust", "sheet_green" };

    private static StandardMaterial3D Лист_логова(string имя) => new()
    {
        AlbedoTexture = ResourceLoader.Exists(ЖЕЛЕЗО_ЛОГОВА + имя + ".jpg") ? GD.Load<Texture2D>(ЖЕЛЕЗО_ЛОГОВА + имя + ".jpg") : null,
        Roughness = 0.62f, Metallic = 0.15f,
    };

    private void Логово_обшить(StandardMaterial3D железо)
    {
        var куски = new SurfaceTool[ЖелезоЛогова.ВИДОВ];
        for (int i = 0; i < куски.Length; i++)
            (куски[i] = new SurfaceTool()).Begin(Mesh.PrimitiveType.Triangles);
        foreach (var л in ЖелезоЛогова.Листы())
        {
            var т = куски[л.вид];
            Vector3 Угол(float u, float v)
            {
                var ((x, z), (вx, вz)) = ЖелезоЛогова.Точка(л.стена, u);
                return new Vector3(x + вx * л.выступ, v, z + вz * л.выступ);
            }
            var (_, внутрь) = ЖелезоЛогова.Точка(л.стена, 0);
            var углы = new[] { (Угол(л.u0, л.v0), new Vector2(л.s0, л.t0)), (Угол(л.u0, л.v1), new Vector2(л.s0, л.t1)),
                               (Угол(л.u1, л.v1), new Vector2(л.s1, л.t1)), (Угол(л.u1, л.v0), new Vector2(л.s1, л.t0)) };
            foreach (int i in new[] { 0, 1, 2, 0, 2, 3 })
            {
                т.SetNormal(new Vector3(внутрь.x, 0, внутрь.z));
                т.SetUV(углы[i].Item2);
                т.AddVertex(углы[i].Item1);
            }
        }
        for (int i = 0; i < куски.Length; i++)
        {
            куски[i].GenerateTangents();
            _логово!.AddChild(new MeshInstance3D { Name = "обшивка_" + i, Mesh = куски[i].Commit(), MaterialOverride = Лист_логова(ЛИСТЫ_ЛОГОВА[i]), Position = ЛОГОВО });
        }
        // рёбра по стенам и балки под потолком: на них железо и держится
        void Брус(Vector3 размер, float x, float y, float z) => Меш(железо, размер, ЛОГОВО + new Vector3(x, y, z)).Reparent(_логово);
        float ш = Логово.Ш / 2, г = Логово.Г / 2, в = Логово.В;
        foreach (float x in new[] { -1.52f, 2.25f })
            Брус(new Vector3(0.08f, в, 0.05f), x, в / 2, -г + 0.035f);
        foreach (float x in new[] { -0.35f, 1.6f })
            Брус(new Vector3(0.08f, в, 0.05f), x, в / 2, г - 0.035f);
        foreach (float z in new[] { 0.1f, г - 0.05f })
            Брус(new Vector3(0.05f, в, 0.08f), ш - 0.035f, в / 2, z);
        Брус(new Vector3(0.05f, в, 0.08f), -ш + 0.035f, в / 2, г - 0.05f);
        foreach (float z in new[] { -1.85f, 0.2f, 1.7f })
        {
            Брус(new Vector3(Логово.Ш, 0.02f, 0.12f), 0, в - 0.10f, z);
            Брус(new Vector3(Логово.Ш, 0.10f, 0.025f), 0, в - 0.05f, z);
        }
        // короб вентиляции вдоль правой стены, на стыках — пояса
        var жесть = Лист_логова("sheet_steel");
        жесть.Uv1Triplanar = true;
        жесть.Uv1Scale = Vector3.One * 0.8f;
        Меш(жесть, new Vector3(0.34f, 0.24f, Логово.Г), ЛОГОВО + new Vector3(ш - 0.19f, в - 0.24f, 0)).Reparent(_логово);
        for (float z = -г + 0.5f; z < г; z += 1.0f)
            Брус(new Vector3(0.37f, 0.27f, 0.04f), ш - 0.19f, в - 0.24f, z);
    }

    /// <summary>Пятнадцать ящиков стопками до потолка, вразнобой, на каждом — крупно, белилами, что внутри.</summary>
    private void Логово_ящики(StandardMaterial3D железо)
    {
        foreach (var я in ЖелезоЛогова.Ящики())
        {
            var низ = ЛОГОВО + new Vector3(я.x, я.y, я.z);
            var размер = new Vector3(я.ш, я.в - 0.008f, я.г);
            if (Мебель_в_мир("Crate", null, низ, я.поворот, вписать: размер, папка: БУНКЕР_МОДЕЛИ) is not null)
                _последняя_мебель!.Reparent(_логово);
            else
                Коробка(железо, размер, низ + Vector3.Up * (размер.Y / 2)).Reparent(_логово);
            const int КЕГЛЬ = 72;
            var поворот = new Basis(Vector3.Up, Mathf.DegToRad(я.поворот));
            _логово!.AddChild(new Label3D
            {
                Name = "подпись_ящика",
                Text = я.подпись, Font = Стиль.Буквы, FontSize = КЕГЛЬ, OutlineSize = 0,
                PixelSize = ЖелезоЛогова.Буква(я.подпись, я.ш) / КЕГЛЬ * 1.35f, LineSpacing = -14,
                // без света и поверх туши: в тени стопки штрих съедал буквы
                Modulate = new Color("#d9d0b2"), Shaded = false, DoubleSided = false,
                Transform = new Transform3D(поворот * new Basis(Vector3.Back, Mathf.DegToRad(я.криво)),
                                            низ + поворот * new Vector3(0, размер.Y * 0.5f, размер.Z / 2 + 0.012f)),
            });
        }
    }
}
