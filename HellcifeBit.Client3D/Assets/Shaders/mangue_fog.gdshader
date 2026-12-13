shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, unshaded;

// Névoa do Mangue Invertido — estética 32-bit com posterização de cores ciano/roxo
uniform vec4 color_cyan : source_color = vec4(0.0, 0.9608, 0.8314, 1.0);   // #00F5D4
uniform vec4 color_purple : source_color = vec4(0.4824, 0.1725, 0.7490, 1.0); // #7B2CBF
uniform float fog_opacity : hint_range(0.0, 1.0) = 0.42;
uniform float drift_speed : hint_range(0.0, 2.0) = 0.14;
uniform float pixel_density : hint_range(16.0, 256.0) = 72.0;
uniform float color_steps : hint_range(2.0, 12.0) = 5.0;
uniform float noise_scale : hint_range(1.0, 16.0) = 5.0;
uniform float emission_boost : hint_range(0.5, 2.5) = 1.15;

float hash21(vec2 p) {
	p = fract(p * vec2(123.34, 456.21));
	p += dot(p, p + 45.32);
	return fract(p.x * p.y);
}

float value_noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);

	float a = hash21(i);
	float b = hash21(i + vec2(1.0, 0.0));
	float c = hash21(i + vec2(0.0, 1.0));
	float d = hash21(i + vec2(1.0, 1.0));

	return mix(mix(a, b, u.x), mix(c, d, u.x), u.y);
}

float fbm(vec2 p) {
	float v = 0.0;
	float amp = 0.55;
	for (int i = 0; i < 3; i++) {
		v += amp * value_noise(p);
		p *= 2.02;
		amp *= 0.5;
	}
	return v;
}

void fragment() {
	// UV snapping para manter estética pixel-art 32-bit
	vec2 px_uv = floor(UV * pixel_density) / pixel_density;

	vec2 drift1 = vec2(TIME * drift_speed, TIME * drift_speed * 0.35);
	vec2 drift2 = vec2(-TIME * drift_speed * 0.65, TIME * drift_speed * 0.5);

	float n1 = fbm(px_uv * noise_scale + drift1);
	float n2 = fbm(px_uv * (noise_scale * 1.6) + drift2);
	float combined = clamp(n1 * 0.62 + n2 * 0.38, 0.0, 1.0);

	// Quantização (posterization) para bandas de cor nítidas estilo 32-bit
	float posterized = floor(combined * color_steps) / color_steps;

	// Fade suave nas bordas do plano para não mostrar recortes retos
	vec2 edge = abs(UV - vec2(0.5)) * 2.0;
	float radial_fade = 1.0 - smoothstep(0.55, 1.0, max(edge.x, edge.y));
	float mask = smoothstep(0.24, 0.78, posterized) * radial_fade;

	vec3 col = mix(color_purple.rgb, color_cyan.rgb, posterized);
	ALBEDO = col * emission_boost;
	ALPHA = mask * fog_opacity;
}
