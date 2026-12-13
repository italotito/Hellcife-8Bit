shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_disabled;

// Vegetação, mato de mangue, raízes penduradas e fitas coloridas balançando ao vento (pixel-art 32-bit)
uniform sampler2D albedo_tex : source_color, filter_nearest, repeat_disable;
uniform vec4 tint_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);
uniform float sway_strength : hint_range(0.0, 0.5) = 0.14;
uniform float sway_speed : hint_range(0.2, 6.0) = 2.1;
uniform float gust_scale : hint_range(0.1, 4.0) = 0.75;
uniform bool invert_anchor = false; // false = ancorado na base (mato/árvore), true = ancorado no topo (fitas/raízes penduradas)
uniform vec4 emission_color : source_color = vec4(0.0, 0.0, 0.0, 1.0);
uniform float emission_strength : hint_range(0.0, 3.0) = 0.0;

void vertex() {
	float anchor = invert_anchor ? UV.y : (1.0 - UV.y);
	float bend = anchor * anchor;
	float world_phase = (NODE_POSITION_WORLD.x * 0.85 + NODE_POSITION_WORLD.z * 0.65) * gust_scale;

	float gust = sin(TIME * sway_speed + world_phase) * 0.72
	           + sin(TIME * sway_speed * 2.15 + world_phase * 1.7) * 0.28;

	VERTEX.x += gust * sway_strength * bend;
	VERTEX.z += cos(TIME * sway_speed * 0.85 + world_phase) * sway_strength * 0.45 * bend;
}

void fragment() {
	vec4 tex = texture(albedo_tex, UV) * tint_color;
	if (tex.a < 0.45) {
		discard;
	}

	ALBEDO = tex.rgb;
	EMISSION = emission_color.rgb * emission_strength * tex.rgb;
	ROUGHNESS = 0.82;
	SPECULAR = 0.15;
}
