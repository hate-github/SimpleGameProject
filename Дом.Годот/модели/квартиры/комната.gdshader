// Room behind a lit window (interior mapping). The plane sits just in front
// of the glass; every fragment casts the view ray into an imaginary box behind
// it and paints what the ray hits: back wall, side walls, floor, ceiling,
// a wardrobe, a lamp, curtains at the edges. Numbers come from
// Dom.Ekran/Komnaty.cs (rule) through Mir.Komnaty.cs (node).
// Local axes of the plane: x - along the facade, y - up, z - out of the house;
// the room is at z < 0. No Cyrillic here: Godot shaders do not accept it.
shader_type spatial;
render_mode unshaded, cull_back, shadows_disabled;

uniform vec2 pane = vec2(1.6, 1.25);          // glass width, height (m)
uniform float sill = 0.85;                    // floor to glass bottom
uniform float ceil_h = 2.55;                  // floor to ceiling
uniform float depth = 3.4;                    // glass to back wall
uniform float side = 0.75;                    // glass edge to side wall
uniform int wall_kind = 0;                    // 0 flowers 1 rhombus 2 stripes 3 beige 4 torn 5 plaster
uniform int floor_kind = 0;                   // 0 linoleum 1 parquet 2 boards 3 concrete
uniform int lamp_kind = 0;                    // 0 lampshade 1 ceiling plate 2 bare bulb
uniform int decor = 0;                        // 0 none 1 carpet 2 drawings 3 picture 4 calendar 5 tiles
uniform int kitchen = 0;
uniform float wardrobe = 1.0;                 // +1 right wall, -1 left wall, 0 none
uniform float soot = 0.0;
uniform vec3 light_col : source_color = vec3(1.0, 0.79, 0.54);
uniform float shown = 0.0;                    // 0..1 how bright the room is (glass glow)
uniform float veil = 0.0;                     // 0..1 milky film or frost on the glass
uniform float drawn = 0.0;                    // 0..1 curtains drawn for the night
uniform float seed = 0.0;

varying vec3 lp;
varying vec3 lc;

void vertex() {
	lp = VERTEX;
	lc = (inverse(MODEL_MATRIX) * vec4(INV_VIEW_MATRIX[3].xyz, 1.0)).xyz;
}

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7)) + seed * 17.0) * 43758.5453);
}

vec3 wall_base() {
	if (wall_kind == 0) return vec3(0.78, 0.70, 0.55);
	if (wall_kind == 1) return vec3(0.62, 0.70, 0.66);
	if (wall_kind == 2) return vec3(0.72, 0.64, 0.70);
	if (wall_kind == 3) return vec3(0.80, 0.74, 0.62);
	if (wall_kind == 4) return vec3(0.66, 0.60, 0.50);
	return vec3(0.62, 0.61, 0.58);
}

vec3 wallpaper(vec2 uv) {
	vec3 b = wall_base();
	if (wall_kind == 0) {
		vec2 g = fract(uv * 5.0) - 0.5;
		return mix(b, b * vec3(0.75, 0.62, 0.6), smoothstep(0.2, 0.12, length(g)));
	}
	if (wall_kind == 1) {
		vec2 g = abs(fract(uv * vec2(4.0, 3.0)) - 0.5);
		float r = g.x + g.y;
		return mix(b, b * 0.78, step(0.42, r) * step(r, 0.5));
	}
	if (wall_kind == 2) return mix(b, b * 0.82, step(0.5, fract(uv.x * 6.0)));
	if (wall_kind == 4) return mix(b, vec3(0.52, 0.5, 0.47), step(0.72, hash(floor(uv * 3.0))));
	if (wall_kind == 5) return b * (0.9 + 0.1 * hash(floor(uv * 20.0)));
	return b;
}

vec3 floor_pat(vec2 uv) {
	if (floor_kind == 0) return vec3(0.52, 0.40, 0.30) * (0.94 + 0.06 * step(0.5, fract(uv.x * 2.0 + floor(uv.y * 2.0) * 0.5)));
	if (floor_kind == 1) {
		vec2 c = floor(uv * vec2(4.0, 12.0));
		return vec3(0.50, 0.33, 0.19) * (0.85 + 0.15 * hash(c));
	}
	if (floor_kind == 2) return vec3(0.42, 0.30, 0.20) * (0.8 + 0.2 * step(0.06, fract(uv.x * 6.0)));
	return vec3(0.45, 0.45, 0.44) * (0.9 + 0.1 * hash(floor(uv * 10.0)));
}

// ray vs axis box: entry distance or -1
float box_hit(vec3 o, vec3 d, vec3 lo, vec3 hi, out vec3 n) {
	vec3 inv = 1.0 / d;
	vec3 t0 = (lo - o) * inv;
	vec3 t1 = (hi - o) * inv;
	vec3 tmin = min(t0, t1);
	vec3 tmax = max(t0, t1);
	float tn = max(max(tmin.x, tmin.y), tmin.z);
	float tf = min(min(tmax.x, tmax.y), tmax.z);
	n = vec3(0.0);
	if (tn > tf || tf < 0.0) return -1.0;
	if (tn == tmin.x) n = vec3(-sign(d.x), 0.0, 0.0);
	else if (tn == tmin.y) n = vec3(0.0, -sign(d.y), 0.0);
	else n = vec3(0.0, 0.0, -sign(d.z));
	return tn;
}

void fragment() {
	vec3 o = lp;
	vec3 d = normalize(lp - lc);
	if (d.z > -1e-4) discard;
	float xl = -pane.x * 0.5 - side;
	float xr = pane.x * 0.5 + side;
	float yf = -pane.y * 0.5 - sill;
	float yc = yf + ceil_h;
	float big = 1e5;
	float tx = abs(d.x) < 1e-5 ? big : ((d.x > 0.0 ? xr : xl) - o.x) / d.x;
	float ty = abs(d.y) < 1e-5 ? big : ((d.y > 0.0 ? yc : yf) - o.y) / d.y;
	float tz = (-depth - o.z) / d.z;
	float t = min(tz, min(tx, ty));
	vec3 p = o + d * t;
	vec3 col;
	vec3 n;
	if (t == tz) {
		n = vec3(0.0, 0.0, 1.0);
		vec2 uv = vec2(p.x, p.y - yf);
		col = wallpaper(uv);
		// back wall: what hangs on it
		if (decor == 1) {
			vec2 c = vec2(p.x - 0.1, p.y - yf - 1.45);
			if (abs(c.x) < 0.8 && abs(c.y) < 0.6) {
				vec2 g = abs(fract(c * vec2(3.0, 3.0)) - 0.5);
				float edge = step(0.72, max(abs(c.x) / 0.8, abs(c.y) / 0.6));
				col = mix(vec3(0.55, 0.10, 0.08), vec3(0.85, 0.72, 0.40), step(0.36, g.x + g.y) * 0.6);
				col = mix(col, vec3(0.18, 0.12, 0.22), edge);
			}
		} else if (decor == 2) {
			for (int i = 0; i < 3; i++) {
				vec2 c = vec2(p.x + 0.5 - float(i) * 0.42, p.y - yf - 1.05 - 0.06 * float(i % 2));
				if (abs(c.x) < 0.15 && abs(c.y) < 0.11) {
					col = vec3(0.95, 0.94, 0.9);
					vec2 q = c / vec2(0.15, 0.11);
					if (length(q - vec2(0.3, 0.3)) < 0.3) col = vec3(0.95, 0.75, 0.15);
					if (q.y < -0.4) col = vec3(0.25, 0.6, 0.3);
					if (abs(q.x + 0.3) < 0.2 && q.y > -0.4 && q.y < 0.1) col = vec3(0.75, 0.25, 0.2);
				}
			}
		} else if (decor == 3) {
			vec2 c = vec2(p.x + 0.35, p.y - yf - 1.55);
			if (abs(c.x) < 0.32 && abs(c.y) < 0.24) {
				col = abs(c.x) > 0.27 || abs(c.y) > 0.19 ? vec3(0.45, 0.32, 0.12)
				      : mix(vec3(0.25, 0.42, 0.30), vec3(0.55, 0.65, 0.75), smoothstep(-0.1, 0.12, c.y));
			}
		} else if (decor == 4) {
			vec2 c = vec2(p.x - 0.45, p.y - yf - 1.5);
			if (abs(c.x) < 0.17 && abs(c.y) < 0.24) {
				col = vec3(0.92, 0.91, 0.86);
				if (c.y > 0.12) col = vec3(0.7, 0.15, 0.12);
				else if (step(0.5, fract(c.x * 12.0)) * step(0.5, fract(c.y * 10.0)) > 0.5) col = vec3(0.55, 0.55, 0.55);
			}
		} else if (decor == 5) {
			float tile = p.y - yf < 1.5 ? 1.0 : 0.0;
			vec2 g = fract(vec2(p.x, p.y - yf) * 6.666);
			vec3 kaf = mix(vec3(0.88, 0.9, 0.88), vec3(0.6, 0.62, 0.6), step(0.92, max(g.x, g.y)));
			col = mix(col, kaf, tile);
		}
	} else if (t == tx) {
		n = vec3(-sign(d.x), 0.0, 0.0);
		col = wallpaper(vec2(p.z, p.y - yf)) * 0.9;
	} else if (d.y > 0.0) {
		n = vec3(0.0, -1.0, 0.0);
		col = vec3(0.86, 0.85, 0.82);
	} else {
		n = vec3(0.0, 1.0, 0.0);
		col = floor_pat(vec2(p.x, p.z));
		// a rug in the middle of the room
		if (kitchen == 0 && abs(p.x) < 0.8 && p.z < -0.9 && p.z > -depth + 0.5)
			col = mix(col, vec3(0.42, 0.14, 0.12), 0.85);
	}
	// furniture: wardrobe at a side wall (room) or fridge + wall cabinet (kitchen)
	vec3 bn;
	float tb;
	if (kitchen == 1) {
		float fs = wardrobe == 0.0 ? 1.0 : wardrobe;
		vec3 lo = vec3(fs > 0.0 ? xr - 0.6 : xl, yf, -depth + 0.05);
		vec3 hi = vec3(fs > 0.0 ? xr : xl + 0.6, yf + 1.55, -depth + 0.65);
		tb = box_hit(o, d, lo, hi, bn);
		if (tb > 0.0 && tb < t) { t = tb; n = bn; col = vec3(0.9, 0.9, 0.86); p = o + d * t; }
		lo = vec3(-0.55 - fs * 0.25, yf + 1.6, -depth);
		hi = vec3(0.55 - fs * 0.25, yf + 2.2, -depth + 0.33);
		tb = box_hit(o, d, lo, hi, bn);
		if (tb > 0.0 && tb < t) { t = tb; n = bn; col = vec3(0.82, 0.78, 0.66); p = o + d * t; }
	} else if (wardrobe != 0.0) {
		vec3 lo = vec3(wardrobe > 0.0 ? xr - 0.58 : xl, yf, -depth + 0.15);
		vec3 hi = vec3(wardrobe > 0.0 ? xr : xl + 0.58, yf + 1.95, -depth + 1.35);
		tb = box_hit(o, d, lo, hi, bn);
		if (tb > 0.0 && tb < t) {
			t = tb; n = bn; p = o + d * t;
			col = vec3(0.36, 0.22, 0.12);
			if (abs(bn.x) > 0.5 && abs(fract((p.z + depth) / 0.6) - 0.5) > 0.47) col *= 0.6;
		}
	}
	// lamp under the ceiling in the middle of the room
	vec3 lamp = vec3(0.0, yc - (lamp_kind == 0 ? 0.55 : lamp_kind == 1 ? 0.08 : 0.35), -depth * 0.5);
	float lr = lamp_kind == 0 ? 0.24 : lamp_kind == 1 ? 0.2 : 0.06;
	vec3 oc = o - lamp;
	float bq = dot(oc, d);
	float cq = dot(oc, oc) - lr * lr;
	float disc = bq * bq - cq;
	bool lamp_hit = false;
	if (disc > 0.0) {
		float tl = -bq - sqrt(disc);
		if (tl > 0.0 && tl < t) {
			lamp_hit = true;
			col = lamp_kind == 0 ? vec3(1.0, 0.62, 0.25) : lamp_kind == 1 ? vec3(1.0, 0.97, 0.9) : vec3(1.0, 0.95, 0.8);
		}
	}
	if (!lamp_hit) {
		vec3 to = lamp - p;
		float dist = length(to);
		float lit = 0.2 + 1.25 * max(dot(n, to / dist), 0.0) / (1.0 + 0.6 * dist * dist);
		col *= lit * light_col * 1.1;
		col *= 1.0 - 0.7 * soot;
	} else {
		col *= mix(vec3(1.0), light_col, 0.4) * 1.4;
	}
	// curtains at the glass edges and a tulle line on top; drawn for the night
	// they meet in the middle and the fabric glows from the lamp behind it
	float u = (o.x + pane.x * 0.5) / pane.x;
	float v = (o.y + pane.y * 0.5) / pane.y;
	float cw = kitchen == 1 ? 0.1 : 0.16;
	float reach = mix(cw, 0.505, clamp(drawn, 0.0, 1.0));
	if (u < reach || u > 1.0 - reach) {
		float fold = 0.75 + 0.25 * sin(u * 120.0 + seed);
		vec3 cur = (kitchen == 1 ? vec3(0.85, 0.82, 0.7) : vec3(0.62, 0.42, 0.3)) * fold;
		col = mix(col, cur * light_col * mix(0.85, 1.15, drawn), 0.9);
	} else if (v > 0.9) {
		col = mix(col, vec3(0.9, 0.88, 0.82) * light_col * 0.8, 0.5);
	}
	// the plane is opaque: the glowing glass behind it must not shine through
	// (a half-transparent room came out washed-out white, probe snapshot)
	col *= 0.1 + 0.9 * clamp(shown, 0.0, 1.0);
	float blur = veil * (0.55 + 0.15 * v);
	col = mix(col, vec3(0.86, 0.84, 0.78) * light_col * (0.15 + 0.6 * shown), blur);
	ALBEDO = col;
}
