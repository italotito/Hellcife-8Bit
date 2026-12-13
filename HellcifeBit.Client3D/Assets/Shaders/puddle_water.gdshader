shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back;

// Poças d'água e óleo reflexivo 32-bit com UV snapping e ondulação pixelada
uniform vec4 deep_color : source_color = vec4(0.035, 0.055, 0.11, 1.0);
uniform vec4 sheen_cyan : source_color = vec4(0.08, 0.55, 0.65, 1.0);
uniform vec4 oil_purple : source_color = vec4(0.36, 0.14, 0.52, 1.0);
uniform float pixel_grid : hint_range(16.0, 128.0) = 40.0;
uniform float ripple_speed : hint_range(0.1, 4.0) = 1.35;
uniform float water_roughness : hint_range(0.02, 0.4) = 0.09;
uniform float water_metallic : hint_range(0.0, 0.8) = 0.28;
uniform float puddle_opacity : hint_range(0.1, 1.0) = 0.82;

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
	// UV snapping em grade pixelada
	vec2 px_uv = floor(UV * pixel_grid) / pixel_grid;

	// Forma orgânica de poça no asfalto
	vec2 centered = (px_uv - vec2(0.5)) * 2.0;
	float edge_noise = noise(px_uv * 6.0) * 0.28;
	float dist = length(centered) + edge_noise;
	if (dist > 0.98) {
		discard;
	}

	// Ondulações discretas (pixel-art water ripples)
	float t = floor(TIME * ripple_speed * 6.0) / 6.0;
	float wave1 = sin((px_uv.x * 22.0 + px_uv.y * 10.0) + t * 2.2);
	float wave2 = cos((px_uv.y * 26.0 - px_uv.x * 12.0) - t * 1.7);
	float ripple = (wave1 + wave2) * 0.5;
	float ripple_step = floor((ripple * 0.5 + 0.5) * 4.0) / 4.0;

	// Brilho de óleo/reflexo ciano-roxo sobre o asfalto molhado
	float oil_band = smoothstep(0.35, 0.82, noise(px_uv * 8.0 + vec2(t * 0.2, -t * 0.15)));
	vec3 sheen = mix(oil_purple.rgb, sheen_cyan.rgb, oil_band);
	vec3 base_col = mix(deep_color.rgb, sheen, 0.28 + ripple_step * 0.26);

	// Highlight especular pixelado nas cristas das ondas
	float glint = step(0.84, ripple_step);
	ALBEDO = base_col + glint * vec3(0.14, 0.28, 0.34);
	EMISSION = sheen * (0.06 + glint * 0.16);
	ROUGHNESS = clamp(water_roughness - glint * 0.04, 0.03, 0.35);
	METALLIC = water_metallic;
	SPECULAR = 0.85;

	// Perturbação sutil da normal para refletir luzes dinâmicas da Borracharia
	NORMAL = normalize(NORMAL + vec3(wave1 * 0.045, 0.0, wave2 * 0.045));

	float border_fade = 1.0 - smoothstep(0.76, 0.98, dist);
	ALPHA = puddle_opacity * border_fade;
}
