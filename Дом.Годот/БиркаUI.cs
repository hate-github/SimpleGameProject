// Клавиша на клочке бумаги — рядом со словом кнопки (26.12.2026, замечание автора № 48).

using Godot;

namespace Дом.Годот;

public partial class БиркаUI : Control
{
    private readonly string _клавиша;
    private readonly int _кегль;

    public БиркаUI() : this("E", 20) { }

    public БиркаUI(string клавиша, int кегль)
    {
        (_клавиша, _кегль) = (клавиша, кегль);
        MouseFilter = MouseFilterEnum.Ignore;
        Size = new Vector2(Ширина(клавиша, кегль), кегль * 1.24f);
    }

    /// <summary>Сколько места бирке: у «Space» клочок длиннее, чем у «E».</summary>
    public static float Ширина(string клавиша, int кегль)
        => Mathf.Max(кегль * 1.2f, Стиль.Буквы.GetStringSize(клавиша, HorizontalAlignment.Left, -1, (int)(кегль * 0.86f)).X + кегль * 0.7f);

    public override void _Draw()
    {
        float ш = Size.X, в = Size.Y;
        DrawColoredPolygon(new[] { new Vector2(1, 3), new Vector2(ш * 0.55f, 1), new Vector2(ш, 0), new Vector2(ш - 2, в * 0.6f), new Vector2(ш - 1, в - 1), new Vector2(ш * 0.4f, в), new Vector2(0, в - 3) },
                           Стиль.БУМАГА);
        int кегль = (int)(_кегль * 0.86f);
        var ф = Стиль.Буквы;
        DrawString(ф, new Vector2(0, (в + ф.GetAscent(кегль) - ф.GetDescent(кегль)) / 2), _клавиша, HorizontalAlignment.Center, ш, кегль, Стиль.ЧЕРНИЛА);
    }
}
