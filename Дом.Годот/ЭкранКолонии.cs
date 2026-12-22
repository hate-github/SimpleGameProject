// Экраны колонии (23.12.2026): над каждой капсулой — то, где сейчас её человек.
// Очередь, которая не кончается; дом, который не гаснет; пустой класс; наш двор
// в метель. Рисует один шейдер по номеру картины: старый кинескоп — строки,
// рябь, бегущая полоса, — и дальше силуэтами, чтобы узнать, а не разглядывать.
// На посту — зал с чашами и сам глаз: его рисует его же шейдер (`Зал3D`).

using Godot;

namespace Дом.Годот;

public static class ЭкранКолонии
{
    /// <summary>Номер картины — ветка `picture` в шейдере.</summary>
    public static readonly IReadOnlyDictionary<string, int> КАРТИНЫ = new Dictionary<string, int>(System.StringComparer.Ordinal)
    {
        ["помехи"] = 0, ["очередь"] = 1, ["пожар"] = 2, ["класс"] = 3, ["лестница"] = 4, ["дорога"] = 5, ["пусто"] = 6,
        ["лифт"] = 7, ["телефон"] = 8, ["поле"] = 9, ["метель"] = 10, ["кухня"] = 11, ["зал"] = 12,
    };

    private static Shader? _шейдер;

    public static ShaderMaterial Краска(string картина, float сдвиг = 0f)
    {
        var м = new ShaderMaterial { Shader = _шейдер ??= new Shader { Code = ШЕЙДЕР } };
        м.SetShaderParameter("what", КАРТИНЫ[картина]);
        м.SetShaderParameter("shift", сдвиг);
        return м;
    }

    public static void Картина(ShaderMaterial м, string картина) => м.SetShaderParameter("what", КАРТИНЫ[картина]);

    /// <summary>Сколько экран светит вокруг — примерно то, что на нём.</summary>
    public static Color Свет(string картина) => картина switch
    {
        "пожар" => new Color("#e0a070"),
        "зал" => new Color("#e0905a"),
        _ => new Color("#9fc8c4"),
    };

    private const string ШЕЙДЕР = @"
shader_type spatial;
render_mode unshaded, shadows_disabled, fog_disabled;
uniform int what = 0;
uniform float shift = 0.0;
uniform float burst = 0.0;
float h1(float n) { return fract(sin(n * 78.233 + 1.7) * 43758.5453); }
float h2(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float ns(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(h2(i), h2(i + vec2(1, 0)), f.x), mix(h2(i + vec2(0, 1)), h2(i + vec2(1, 1)), f.x), f.y); }
float on(float d) { return smoothstep(0.012, -0.012, d); }
float bx(vec2 p, vec2 c, vec2 s) { vec2 q = abs(p - c) - s; return max(q.x, q.y); }
float ln(vec2 p, vec2 a, vec2 b, float w) { vec2 u = p - a, v = b - a; return length(u - v * clamp(dot(u, v) / dot(v, v), 0.0, 1.0)) - w; }
// человек ростом в единицу, ноги в нуле; step - шаг, arm - куда рука
float man(vec2 p, float step_x, vec2 arm) {
	float d = length(p - vec2(0.0, 0.88)) - 0.085;
	d = min(d, ln(p, vec2(0.0, 0.70), vec2(0.0, 0.46), 0.105));
	d = min(d, ln(p, vec2(-0.03, 0.42), vec2(-0.05 - step_x, 0.03), 0.045));
	d = min(d, ln(p, vec2(0.03, 0.42), vec2(0.05 + step_x, 0.03), 0.045));
	return min(d, ln(p, vec2(0.0, 0.70), arm, 0.036));
}
float flakes(vec2 p, float t, float size, vec2 wind) {
	float s = 0.0;
	for (int k = 0; k < 3; k++) {
		float z = size * (1.0 + float(k) * 0.6);
		vec2 q = p * z + wind * t * (1.0 + float(k) * 0.35) + float(k) * 13.7;
		vec2 c = floor(q);
		vec2 o = vec2(h2(c), h2(c + 7.0)) * 0.7 + 0.15;
		s += smoothstep(0.16, 0.05, length(fract(q) - o)) * step(0.55, h2(c + 3.0)) * (0.9 - 0.25 * float(k));
	}
	return min(s, 1.0);
}
vec3 picture(vec2 p, float t) {
	vec3 cold = vec3(0.60, 0.86, 0.84);
	float v = 0.05;
	if (what == 0) {
		v = h2(floor(p * 70.0) + floor(t * 24.0)) * 0.55 + 0.25 * ns(vec2(p.y * 3.0, t * 5.0));
	} else if (what == 1) {
		// очередь: все подвигаются - и никто не ближе
		v = 0.20 + 0.10 * p.y;
		v = mix(v, 0.10, on(p.y + 0.62));
		v = mix(v, 0.13, on(bx(p, vec2(1.18, 0.0), vec2(0.30, 0.75))));
		v = mix(v, 0.95, on(bx(p, vec2(1.10, 0.10), vec2(0.13, 0.17))));
		float move = fract(t * 0.16);
		move = smoothstep(0.72, 1.0, move);
		for (int i = -1; i < 9; i++) {
			float x = -1.45 + (float(i) + move) * 0.31;
			float tall = 0.78 + 0.10 * h1(float(i) - floor(t * 0.16) + 40.0);
			vec2 q = (p - vec2(x, -0.66)) / tall;
			if (x < 0.92) { v = mix(v, 0.035, on(man(q, 0.03 + 0.05 * sin(move * 9.0), vec2(0.03, 0.42)))); }
		}
		vec2 me = (p - vec2(-0.21, -0.72)) / 0.92;
		v = mix(v, 0.62, on(man(me, 0.02, vec2(-0.05, 0.42))));
	} else if (what == 2) {
		float r = 0.0;
		v = 0.06 + 0.10 * max(0.0, 0.4 - p.y);
		float roof = max(bx(p, vec2(0.28, 0.22), vec2(0.72, 0.36)), abs(p.x - 0.28) * 0.62 + p.y - 0.46);
		float house = min(bx(p, vec2(0.28, -0.32), vec2(0.62, 0.38)), roof);
		float f = ns(vec2(p.x * 4.0, p.y * 2.6 - t * 2.4)) * 0.65 + ns(vec2(p.x * 9.0, p.y * 6.0 - t * 4.2)) * 0.35;
		float up = smoothstep(1.05, -0.2, p.y - 0.15 + abs(p.x - 0.28) * 0.55);
		r = smoothstep(0.46, 0.80, f * 0.7 + up * 0.55) * step(-0.70, p.y);
		v = mix(v + r * 0.75, 0.05 + r * 0.32, on(house));
		for (int i = 0; i < 2; i++) { v = mix(v, 0.75 + 0.25 * f, on(bx(p, vec2(0.0 + 0.55 * float(i), -0.25), vec2(0.12, 0.16)))); }
		float sw = sin(t * 2.2);
		vec2 hand = vec2(0.24, 0.55 + 0.16 * sw);
		vec2 q = (p - vec2(-0.86, -0.90)) / 0.86;
		float w = min(man(q, 0.04, hand), max(q.y - 0.42, max(0.10 - q.y, abs(q.x) - 0.20 + q.y * 0.22)));
		v = mix(v, 0.02, on(min(w, bx(q, hand + vec2(0.05, -0.05), vec2(0.07, 0.06)))));
		// вода не долетает
		vec2 a = p - vec2(-0.60, -0.36); a.y += a.x * a.x * 1.5 - a.x * 0.8;
		v = mix(v, 0.8, on(abs(a.y) - 0.02) * step(0.0, a.x) * step(a.x, 0.42) * smoothstep(0.2, 0.9, sw));
		return mix(cold * v, vec3(1.0, 0.55, 0.22) * v * 1.25, clamp(r + step(0.6, v), 0.0, 1.0));
	} else if (what == 3) {
		v = 0.24;
		v = mix(v, 0.11, on(bx(p, vec2(-0.15, 0.32), vec2(0.82, 0.32))));
		v = mix(v, 0.55, on(length(p - vec2(1.0, 0.66)) - 0.15));
		float a = -floor(mod(t, 2.0)) * 0.10;
		v = mix(v, 0.05, on(ln(p, vec2(1.0, 0.66), vec2(1.0, 0.66) + 0.12 * vec2(sin(a), cos(a)), 0.010)));
		v = mix(v, 0.05, on(ln(p, vec2(1.0, 0.66), vec2(1.07, 0.70), 0.014)));
		v = mix(v, 0.16, on(p.y + 0.18));
		for (int j = 0; j < 3; j++) {
			float k = 1.0 + float(j) * 0.55;
			float y = -0.30 - float(j) * 0.24;
			for (int i = -1; i <= 1; i++) {
				vec2 c = vec2(float(i) * 0.62 * k, y);
				if (j == 1 && i == 0) {
					vec2 q = (p - vec2(c.x, y - 0.30)) / 0.95;
					v = mix(v, 0.72, on(min(length(q - vec2(0.0, 0.80)) - 0.095, ln(q, vec2(0.0, 0.60), vec2(0.0, 0.30), 0.13))));
				}
				v = mix(v, 0.36, on(bx(p, c, vec2(0.21 * k, 0.030 * k))));
				v = mix(v, 0.07, on(bx(p, c - vec2(0.0, 0.10 * k), vec2(0.18 * k, 0.07 * k))));
			}
		}
	} else if (what == 4) {
		// марш едет вверх, человек идёт вниз - и стоит на месте
		vec2 q = p + vec2(-1.0, 0.62) * fract(t * 0.55) * 0.34;
		float s = floor((q.x) / 0.34);
		v = 0.22 - 0.06 * p.y;
		float y = -s * 0.2108 - 0.42;
		v = mix(v, 0.09, step(q.y, y));
		v = mix(v, 0.50, step(abs(q.y - y + 0.012), 0.016));
		v = mix(v, 0.40, on(abs(p.y + p.x * 0.62 - 0.42) - 0.018));
		float bar = abs(fract(q.x / 0.17) - 0.5) - 0.45;
		v = mix(v, 0.30, step(0.0, bar) * step(p.y, 0.42 - p.x * 0.62) * step(y, q.y));
		vec2 m = (p - vec2(-0.05, -0.36 + 0.03 * abs(sin(t * 1.73)))) / 0.88;
		v = mix(v, 0.80, on(man(m, 0.10 * sin(t * 3.45), vec2(0.17, 0.55))));
	} else if (what == 5) {
		float hz = 0.12;
		v = p.y > hz ? 0.10 + 0.12 * exp(-(p.y - hz) * 3.0) : 0.30;
		float d = hz - p.y;
		if (d > 0.0) {
			float z = 0.22 / d;
			float x = p.x / (d * 1.7 + 0.02);
			v = mix(v, 0.11, smoothstep(1.02, 0.98, abs(x)));
			v = mix(v, 0.62, step(abs(x), 0.05) * step(0.5, fract(z * 1.3 + t * 1.6)));
		}
		for (int i = 0; i < 5; i++) {
			float k = fract(float(i) / 5.0 + t * 0.32);
			float s = pow(k, 3.0) * 2.6 + 0.02;
			vec2 c = vec2(0.10 + s * 0.95, hz - s * 0.18);
			v = mix(v, 0.03, on(bx(p, c + vec2(0.0, s * 0.55), vec2(s * 0.022 + 0.004, s * 0.62))));
			v = mix(v, 0.03, on(bx(p, c + vec2(0.0, s * 1.02), vec2(s * 0.13, s * 0.022 + 0.003))));
		}
		v += flakes(p, t, 5.0, vec2(-p.x * 2.0, 2.4 - p.y)) * 0.35;
		float wheel = abs(length((p - vec2(-0.45, -1.18)) * vec2(1.0, 1.15)) - 0.52) - 0.04;
		v = mix(v, 0.02, on(min(wheel, bx(p, vec2(0.0, -1.0), vec2(2.0, 0.17)))));
	} else if (what == 6) {
		// настроечная таблица: показывать некого
		float c = floor((p.x + 1.34) / 0.335);
		v = 0.12 + 0.085 * c;
		if (p.y < -0.35) { v = 0.75 - 0.085 * c; }
		v = mix(v, 0.10, on(abs(length(p) - 0.78) - 0.012));
		v = mix(v, 0.10, on(min(abs(p.x), abs(p.y)) - 0.006) * step(length(p), 0.78));
		v = mix(v, 0.55, on(length(p) - 0.20));
		v = mix(v, 0.10, on(abs(length(p) - 0.20) - 0.012));
	} else if (what == 7) {
		p.x += 0.010 * sin(t * 31.0) * step(0.86, fract(t * 0.21));
		v = 0.05;
		v = mix(v, 0.26, on(bx(p, vec2(0.0, 0.0), vec2(0.72, 0.92))));
		v = mix(v, 0.16, on(bx(p, vec2(0.0, -0.06), vec2(0.60, 0.84))));
		v = mix(v, 0.04, on(abs(p.x) - 0.010) * step(abs(p.y + 0.06), 0.84));
		float lamp = 0.55 + 0.45 * step(0.12, h1(floor(t * 9.0)));
		v = mix(v, 0.95 * lamp, on(bx(p, vec2(0.0, 0.86), vec2(0.34, 0.035))));
		for (int i = 0; i < 5; i++) {
			float lit = step(0.6, h1(floor(t * 1.6) + float(i)));
			v = mix(v, 0.35 + 0.5 * lit, on(length(p - vec2(0.50, 0.34 - 0.12 * float(i))) - 0.034));
		}
		float press = 0.5 + 0.5 * sin(t * 6.5);
		vec2 q = (p - vec2(0.05, -0.90)) / 1.22;
		v = mix(v, 0.68 * lamp, on(man(q, 0.02, vec2(0.24 + 0.09 * press, 0.80))));
	} else if (what == 8) {
		v = 0.20 - 0.05 * p.x;
		v = mix(v, 0.30, on(p.y + 0.70));
		v = mix(v, 0.06, on(bx(p, vec2(0.52, 0.24), vec2(0.17, 0.24))));
		v = mix(v, 0.45, on(length(p - vec2(0.52, 0.18)) - 0.10));
		v = mix(v, 0.06, on(length(p - vec2(0.52, 0.18)) - 0.045));
		vec2 q = (p - vec2(-0.16, -0.92)) / 1.18;
		v = mix(v, 0.70, on(man(q, 0.01, vec2(0.16, 0.86))));
		v = mix(v, 0.03, on(ln(q, vec2(0.115, 0.80), vec2(0.115, 0.95), 0.040)));
		v = mix(v, 0.05, on(abs(length(p - vec2(0.24, 0.24)) - 0.26) - 0.010) * step(p.y, 0.16));
		float ring = step(fract(t * 0.22), 0.28);
		for (int i = 1; i < 4; i++) {
			float r = 0.10 * float(i) + 0.12;
			v = mix(v, 0.75, on(abs(length(p - vec2(-0.02, 0.18)) - r) - 0.010) * ring * step(abs(p.y - 0.18), (p.x + 0.02) * 0.8));
		}
	} else if (what == 9) {
		v = mix(0.30, 0.14, step(-0.42, p.y)) + 0.10 * p.y;
		float grow = fract(t * 0.045);
		float heap = p.y + 0.42 - 0.34 * grow * exp(-pow((p.x - 0.42) * 3.0, 2.0));
		v = mix(v, 0.46, step(heap, 0.0));
		float dig = sin(t * 2.0);
		vec2 q = (p - vec2(-0.15, -0.62)) / 0.98;
		q.x += (q.y - 0.4) * 0.16 * (0.5 + 0.5 * dig) * step(0.4, q.y);
		vec2 hd = vec2(0.24, 0.40 + 0.12 * dig);
		v = mix(v, 0.04, on(min(man(q, 0.06, hd), ln(q, hd - vec2(0.10, -0.14), hd + vec2(0.20, -0.26), 0.020))));
		v = mix(v, 0.04, on(bx(q, hd + vec2(0.23, -0.31), vec2(0.075, 0.06))));
		v += flakes(p, t, 4.4, vec2(1.5, 2.6)) * 0.55;
	} else if (what == 10) {
		// наш дом, наш двор
		v = 0.15 + 0.06 * p.y;
		float wall = bx(p, vec2(0.05, 0.16), vec2(1.05, 0.62));
		v = mix(v, 0.09, on(wall));
		vec2 g = vec2((p.x + 1.0) / 0.21, (p.y + 0.42) / 0.235);
		vec2 c = floor(g);
		float win = bx(fract(g), vec2(0.5, 0.52), vec2(0.27, 0.30));
		float in_wall = step(0.0, c.x) * step(c.x, 9.0) * step(0.0, c.y) * step(c.y, 4.0);
		float lit = step(0.72, h2(c + 5.0)) * (0.85 + 0.15 * sin(t * 1.3 + c.x * 7.0 + c.y * 3.0));
		if (c.x == 4.0) { lit = 0.0; }
		v = mix(v, max(0.17, lit * 0.92), smoothstep(0.05, -0.05, win) * in_wall);
		v = mix(v, 0.03, on(bx(p, vec2(-0.05, -0.34), vec2(0.085, 0.13))));
		v = mix(v, 0.36, on(p.y + 0.46 + 0.035 * sin(p.x * 5.0) + 0.02 * sin(p.x * 13.0)));
		vec2 q = (p - vec2(-0.52, -0.80)) / 0.52;
		v = mix(v, 0.03, on(man(q, 0.05 * sin(t * 2.2), vec2(0.05, 0.42))));
		v += flakes(p, t, 4.0, vec2(4.6, 1.7)) * 0.55 + 0.10 * ns(vec2(p.x * 2.0 + t * 2.4, p.y * 4.0));
	} else if (what == 11) {
		float sw = 0.06 * sin(t * 1.1);
		vec2 lamp = vec2(0.10 + sw, 0.52);
		v = 0.17 + 0.42 * exp(-length(p - lamp) * 1.9);
		v = mix(v, 0.05, on(ln(p, vec2(0.10, 1.1), lamp, 0.008)));
		v = mix(v, 1.0, on(max(length(p - lamp) - 0.16, -(p.y - lamp.y + 0.03))));
		v = mix(v, 0.10, on(bx(p, vec2(-0.72, 0.20), vec2(0.34, 0.42))));
		v += flakes(p, t, 6.0, vec2(3.0, 2.0)) * 0.5 * on(bx(p, vec2(-0.72, 0.20), vec2(0.32, 0.40)));
		v = mix(v, 0.40, on(min(bx(p, vec2(-0.72, 0.20), vec2(0.014, 0.42)), bx(p, vec2(-0.72, 0.30), vec2(0.34, 0.012)))));
		v = mix(v, 0.52, on(bx(p, vec2(0.92, -0.45), vec2(0.30, 0.36))));
		v = mix(v, 0.10, on(bx(p, vec2(0.92, -0.52), vec2(0.21, 0.18))));
		v = mix(v, 0.05, on(min(length((p - vec2(0.92, 0.04)) * vec2(0.85, 1.0)) - 0.12, ln(p, vec2(0.80, 0.06), vec2(0.70, 0.13), 0.020))));
		v += 0.35 * smoothstep(0.55, 0.8, ns(vec2(p.x * 7.0, p.y * 4.0 - t * 1.4))) * smoothstep(0.22, 0.02, abs(p.x - 0.68 - 0.1 * p.y)) * step(0.14, p.y) * step(p.y, 0.75);
		v = mix(v, 0.07, on(min(bx(p, vec2(-0.10, -0.38), vec2(0.46, 0.028)), min(bx(p, vec2(-0.50, -0.68), vec2(0.022, 0.30)), bx(p, vec2(0.30, -0.68), vec2(0.022, 0.30))))));
	} else if (what == 12) {
		// зал: остров, четыре чаши, костёр - и никого
		v = 0.015 + 0.03 * ns(p * 3.0 + vec2(0.0, t * 0.1));
		vec3 c = vec3(v * 1.6, v * 0.8, v * 0.7);
		float isle = length((p - vec2(0.0, -0.42)) * vec2(0.86, 2.6)) - 0.98;
		isle = min(isle, max(abs(p.x) * 0.9 + (-0.42 - p.y) * 0.85 - 0.95 + 0.10 * ns(vec2(p.x * 6.0, 3.0)), p.y + 0.42));
		c = mix(c, vec3(0.07, 0.05, 0.05) * (1.0 + 2.6 * exp(-length((p - vec2(0.0, -0.42)) * vec2(1.0, 2.0)) * 2.2)), on(isle));
		for (int i = 0; i < 5; i++) {
			vec2 b = i == 4 ? vec2(0.0, -0.42) : vec2((float(i) - 1.5) * 0.50, -0.20 - 0.10 * step(1.0, abs(float(i) - 1.5)));
			float s = i == 4 ? 0.8 : 1.0;
			if (i < 4) { c = mix(c, vec3(0.03, 0.022, 0.02), on(min(bx(p, b + vec2(0.0, -0.06), vec2(0.10, 0.035)), bx(p, b + vec2(0.0, -0.15), vec2(0.025, 0.09))))); }
			vec2 f = (p - b) / s;
			float flame = f.y + abs(f.x) * 2.6 - 0.26 - 0.10 * ns(vec2(f.x * 9.0 + float(i) * 5.0, f.y * 5.0 - t * 3.0));
			flame = max(flame, -f.y - 0.03);
			c += vec3(1.0, 0.48, 0.14) * smoothstep(0.05, -0.12, flame);
			c += vec3(0.42, 0.14, 0.04) * exp(-length(f) * 5.0);
		}
		return c;
	}
	return cold * v;
}
void fragment() {
	float t = TIME + shift;
	vec2 uv = UV - 0.5;
	uv *= 1.0 + 0.10 * dot(uv, uv);          // выпуклое стекло
	vec2 p = vec2(uv.x * 2.666, -uv.y * 2.0);
	float tear = step(0.965, h1(floor(t * 7.0))) + burst;
	p.x += tear * (h1(floor(p.y * 22.0) + floor(t * 30.0)) - 0.5) * 0.22;
	vec3 c = picture(p, t);
	float snow = h2(floor(p * 90.0) + floor(t * 25.0));
	c = mix(c, vec3(snow), 0.045 + 0.55 * burst);
	float bar = fract(p.y * 0.4 + t * 0.13);
	c *= 0.90 + 0.16 * smoothstep(0.0, 0.12, bar) * smoothstep(0.30, 0.12, bar);
	c *= 0.80 + 0.20 * sin(UV.y * 3.14159 * 2.0 * 88.0);
	vec2 e = abs(UV - 0.5) * 2.0;
	c *= smoothstep(1.04, 0.86, max(e.x, e.y)) * (1.0 - 0.45 * dot(uv, uv) * 2.0);
	ALBEDO = c * 1.05 + vec3(0.010, 0.016, 0.016);
}";
}
