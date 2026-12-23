// Зарубки под названием в меню: по одной за прожитую жизнь, пятая — поперёк.
// Подписи нет нарочно: сколько раз он здесь уже был, игрок считает сам.

using Godot;

namespace Дом.Годот;

public partial class Зарубки : Control
{
    /// <summary>Больше на строку не влезает.</summary>
    private const int ВЛЕЗАЕТ = 60;
    private const float ШАГ = 11f, ВЫСОТА = 30f;
    private int _сколько;

    public Зарубки()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(0, ВЫСОТА + 6);
    }

    public void Поставить(int сколько)
    {
        _сколько = Mathf.Clamp(сколько, 0, ВЛЕЗАЕТ);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var цвет = Стиль.ТИХО;
        for (int i = 0; i < _сколько; i++)
        {
            int пять = i / 5, в_пятке = i % 5;
            float x = 6 + пять * (ШАГ * 5 + 12);
            // рука не ровная, но каждый раз та же: зарубки не пляшут
            float Рука(int k) => (((i * 37 + k * 53) % 11) - 5) * 0.55f;
            var (а, б) = в_пятке < 4
                ? (new Vector2(x + в_пятке * ШАГ + Рука(1), 3 + Рука(2)), new Vector2(x + в_пятке * ШАГ + Рука(3), ВЫСОТА + Рука(4)))
                : (new Vector2(x - 7, ВЫСОТА - 5 + Рука(1)), new Vector2(x + ШАГ * 3 + 8, 8 + Рука(2)));
            DrawLine(а, б, цвет, 3.2f, true);
            DrawLine(а + new Vector2(1.5f, 2), б + new Vector2(1.5f, -4), new Color(0.03f, 0.03f, 0.03f, 0.7f), 1.2f, true);
        }
    }
}
