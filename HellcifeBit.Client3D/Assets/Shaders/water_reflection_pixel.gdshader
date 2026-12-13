shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back;

// Lâmina d'água e lodo reflexivo 32-bit para grandes superfícies alagadas (Av. Recife, Lagoa do Araçá, Afogados)
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest;
uniform vec4 deep_color    : source_color = vec4(0.025, 0.045, 0.10, 1.0);
uniform vec4 shallow_color : source_color = vec4(0.07, 0.34, 0.48, 1.0);
uniform vec4 sheen_color   : source_color = vec4(0.0, 0.9608, 0.8314, 1.0);
uniform vec4 foam_color    : source_color = vec4(0.74, 0.96, 1.0, 1.0);
uniform float pixel_grid : hint_range(24.0, 256.0) = 96.0;
uniform float ripple_speed : hint_range(0.1, 4.0) = 1.15;
uniform float foam_distance : hint_range(0.05, 1.5) = 0.42;
uniform float emission_intensity : hint_range(0.0, 2.0) = 0.22;
uniform float water_roughness : hint_range(0.02, 0.35) = 0.08;
uniform float water_opacity : hint_range(0.35, 1.0) = 0.90;
uniform float whirlpool_strength : hint_range(0.0, 1.0) = 0.0;

float hash21(vec2 p) {
	p = fract(p * vec2(234.34, 435.345));
	p += dot(p, p + 34.23);
	return fract(p.x * p.y);
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(
		mix(hash21(i), hash21(i + vec2(1.0, 0.0)), u.x),
		mix(hash21(i + vec2(0.0, 1.0)), hash21(i + vec2(1.0, 1.0)), u.x),
		u.y
	);
}

void fragment() {
	vec2 px_uv = floor(UV * pixel_grid) / pixel_grid;
	float t = floor(TIME * ripple_speed * 6.0) / 6.0;

	// Distorção opcional de redemoinho (Comportas Abissais / Boss Hidro-Colosso)
	vec2 sample_uv = px_uv;
	float vortex_foam = 0.0;
	if (whirlpool_strength > 0.01) {
		vec2 d = px_uv - vec2(0.58, 0.34);
		float r = length(d);
		float ang = atan(d.y, d.x) + whirlpool_strength * (2.6 / (r + 0.16) - TIME * 2.2);
		sample_uv = vec2(0.58, 0.34) + vec2(cos(ang), sin(ang)) * r;
		vortex_foam = step(0.68, sin(ang * 4.0 + r * 26.0)) * smoothstep(0.36, 0.04, r) * whirlpool_strength;
	}

	// Ondas pixeladas em duas direções
	float w1 = sin(sample_uv.x * 36.0 + sample_uv.y * 14.0 + t * 2.4);
	float w2 = cos(sample_uv.y * 32.0 - sample_uv.x * 18.0 - t * 1.9);
	float ripple = floor(((w1 + w2) * 0.25 + 0.5) * 4.0) / 4.0;

	// Gradiente de profundidade aproximado usando depth_texture (espuma ao redor de objetos/pilares)
	float scene_depth_raw = texture(depth_tex, SCREEN_UV).r;
	vec3 ndc = vec3(SCREEN_UV * 2.0 - 1.0, scene_depth_raw);
	vec4 view_pos = INV_PROJECTION_MATRIX * vec4(ndc, 1.0);
	view_pos.xyz /= view_pos.w;
	float depth_diff = clamp(VERTEX.z - view_pos.z, 0.0, 3.0);

	float edge_foam = step(0.45, (1.0 - smoothstep(0.0, foam_distance, depth_diff)) + noise(sample_uv * 28.0 + t * 0.3) * 0.35);
	float depth_t = smoothstep(0.05, 1.6, depth_diff);

	// Bolhas e manchas de brilho emissivo na superfície do lodo/água
	float bubble_n = noise(sample_uv * 22.0 + vec2(t * 0.35, -t * 0.25));
	float caustic = step(0.76, bubble_n);

	vec3 water_col = mix(shallow_color.rgb, deep_color.rgb, depth_t * 0.65);
	water_col = mix(water_col, sheen_color.rgb, 0.18 + ripple * 0.24 + caustic * 0.20);

	float total_foam = clamp(edge_foam * 0.65 + vortex_foam * 0.85, 0.0, 1.0);
	ALBEDO = mix(water_col, foam_color.rgb, total_foam);
	EMISSION = sheen_color.rgb * (emission_intensity * (0.45 + ripple * 0.55 + caustic * 0.65))
	         + foam_color.rgb * total_foam * 0.18;
	ROUGHNESS = clamp(water_roughness + total_foam * 0.45, 0.04, 0.65);
	METALLIC = 0.24;
	SPECULAR = 0.90;
	NORMAL = normalize(NORMAL + vec3(w1 * 0.05, 0.0, w2 * 0.05));
	ALPHA = clamp(water_opacity + total_foam * 0.10, 0.0, 1.0);
}
