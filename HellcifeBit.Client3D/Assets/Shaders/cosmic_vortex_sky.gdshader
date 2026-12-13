shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_opaque;

// Céu & Horizonte do Mangue Invertido — espiral cósmica em pixel art com Bayer 4x4 dithering
uniform vec4 color_abyss   : source_color = vec4(0.1412, 0.0000, 0.2745, 1.0); // #240046
uniform vec4 color_magenta : source_color = vec4(0.6157, 0.3059, 0.8667, 1.0); // #9D4EDD
uniform vec4 color_cyan    : source_color = vec4(0.0000, 0.9608, 0.8314, 1.0); // #00F5D4
uniform vec2 vortex_center = vec2(0.5, 0.36);
uniform float pixel_resolution : hint_range(48.0, 320.0) = 144.0;
uniform float swirl_speed : hint_range(0.05, 2.0) = 0.28;
uniform float swirl_arms : hint_range(2.0, 10.0) = 5.0;
uniform float color_bands : hint_range(3.0, 10.0) = 6.0;
uniform float dither_strength : hint_range(0.0, 0.25) = 0.085;
uniform float lightning_enabled : hint_range(0.0, 1.0) = 0.0;
uniform float lightning_speed : hint_range(0.2, 4.0) = 0.85;
uniform float lightning_strength : hint_range(0.0, 2.0) = 0.85;

float bayer4x4(vec2 pixel_pos) {
	ivec2 p = ivec2(mod(pixel_pos, 4.0));
	int idx = p.y * 4 + p.x;
	const float m[16] = float[16](
		 0.0,  8.0,  2.0, 10.0,
		12.0,  4.0, 14.0,  6.0,
		 3.0, 11.0,  1.0,  9.0,
		15.0,  7.0, 13.0,  5.0
	);
	return (m[idx] / 16.0) - 0.5;
}

float hash21(vec2 p) {
	p = fract(p * vec2(127.1, 311.7));
	p += dot(p, p + 34.5);
	return fract(p.x * p.y);
}

void fragment() {
	vec2 px_coord = floor(UV * pixel_resolution);
	vec2 px_uv = px_coord / pixel_resolution;

	vec2 d = px_uv - vortex_center;
	d.x *= 1.65; // Aspecto panorâmico do plano de horizonte
	float radius = length(d);
	float angle = atan(d.y, d.x);

	// Espiral logarítmica animada em passos discretos
	float t = TIME * swirl_speed;
	float spiral = sin(angle * swirl_arms + radius * 11.5 - t * 3.2) * 0.5 + 0.5;
	float rings  = cos(radius * 18.0 - t * 2.1 + sin(angle * 3.0) * 0.6) * 0.5 + 0.5;
	float core_glow = exp(-radius * 3.1);

	// Gradiente do horizonte (mais escuro próximo ao solo para destacar silhuetas)
	float horizon_grad = smoothstep(1.0, 0.25, px_uv.y);
	float energy = clamp((spiral * 0.52 + rings * 0.28 + core_glow * 0.72) * horizon_grad, 0.0, 1.0);

	// Dithering Bayer 4x4 + quantização de bandas 32-bit
	float bayer = bayer4x4(px_coord);
	float quantized = clamp(floor((energy + bayer * dither_strength) * color_bands) / color_bands, 0.0, 1.0);

	vec3 col = mix(color_abyss.rgb * 0.45, color_abyss.rgb, smoothstep(0.0, 0.28, quantized));
	col = mix(col, color_magenta.rgb, smoothstep(0.26, 0.70, quantized));
	col = mix(col, color_cyan.rgb, smoothstep(0.66, 0.96, quantized));

	// Estrelas pixeladas cintilantes no céu profundo
	float star_seed = hash21(floor(px_coord * 0.5));
	float twinkle = step(0.992, star_seed) * (0.55 + 0.45 * sin(TIME * 3.5 + star_seed * 40.0));
	col += vec3(0.75, 0.95, 1.0) * twinkle * smoothstep(0.15, 0.55, radius) * horizon_grad;

	// Relâmpagos periódicos parametrizáveis (Ibura / Cais Estelita)
	if (lightning_enabled > 0.01) {
		float cycle = fract(TIME * lightning_speed * 0.18);
		float flash1 = exp(-pow((cycle - 0.18) * 32.0, 2.0));
		float flash2 = exp(-pow((cycle - 0.23) * 44.0, 2.0)) * 0.75;
		float flash = (flash1 + flash2) * lightning_enabled * lightning_strength;

		// Raio vertical zigue-zague pixelado
		float bolt_x = 0.25 + 0.5 * hash21(vec2(floor(TIME * lightning_speed * 0.18), 3.0));
		float zig = sin(px_uv.y * 28.0) * 0.018 + sin(px_uv.y * 64.0) * 0.008;
		float bolt = smoothstep(0.014, 0.002, abs(px_uv.x - (bolt_x + zig))) * smoothstep(0.92, 0.25, px_uv.y);

		col += vec3(0.68, 0.85, 1.0) * flash * (0.28 + bolt * 1.45);
	}

	ALBEDO = col;
	ALPHA = 1.0;
}
