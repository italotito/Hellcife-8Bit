shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_disabled, depth_prepass_alpha;

// Feedback visual HD-2D para Sprite3D: Y-Billboard, iluminação 3D (shaded), filter_nearest,
// Flash animado (hit/cura/timed hit) e contorno pixelado de 1px (seleção de alvo/turno).
uniform sampler2D albedo_tex : source_color, filter_nearest;
uniform bool flip_h = false;
uniform vec4 tint_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);
uniform float flash_amount : hint_range(0.0, 1.0) = 0.0;
uniform vec4 flash_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);
uniform bool outline_enabled = false;
uniform vec4 outline_color : source_color = vec4(0.0, 0.9608, 0.8314, 1.0);
uniform float outline_thickness : hint_range(0.5, 10.0) = 1.0;

void vertex() {
	// Y-Billboard preservando escala do nó e mantendo o sprite vertical no eixo Y
	vec3 cam_right = normalize(vec3(INV_VIEW_MATRIX[0].x, 0.0, INV_VIEW_MATRIX[0].z));
	vec3 up = vec3(0.0, 1.0, 0.0);
	vec3 cam_forward = normalize(cross(cam_right, up));

	float sx = length(MODEL_MATRIX[0].xyz);
	float sy = length(MODEL_MATRIX[1].xyz);
	float sz = length(MODEL_MATRIX[2].xyz);

	mat4 billboard_model = mat4(
		vec4(cam_right * sx, 0.0),
		vec4(up * sy, 0.0),
		vec4(cam_forward * sz, 0.0),
		MODEL_MATRIX[3]
	);

	MODELVIEW_MATRIX = VIEW_MATRIX * billboard_model;
	NORMAL = vec3(0.0, 0.0, 1.0);
}

void fragment() {
	ALPHA_SCISSOR_THRESHOLD = 0.2;
	vec2 uv = UV;
	if (flip_h) {
		uv.x = 1.0 - uv.x;
	}

	vec4 tex = texture(albedo_tex, uv);

	if (outline_enabled && tex.a < 0.25) {
		vec2 px = (vec2(1.0) / vec2(textureSize(albedo_tex, 0))) * outline_thickness;
		float a_up = texture(albedo_tex, uv + vec2(0.0, px.y)).a;
		float a_dn = texture(albedo_tex, uv - vec2(0.0, px.y)).a;
		float a_rt = texture(albedo_tex, uv + vec2(px.x, 0.0)).a;
		float a_lt = texture(albedo_tex, uv - vec2(px.x, 0.0)).a;

		if (max(max(a_up, a_dn), max(a_rt, a_lt)) > 0.35) {
			ALBEDO = outline_color.rgb;
			EMISSION = outline_color.rgb * 1.1;
			ALPHA = 1.0;
		} else {
			discard;
		}
	} else {
		if (tex.a < 0.35) {
			discard;
		}
		vec3 lit_rgb = tex.rgb * tint_color.rgb;
		ALBEDO = mix(lit_rgb, flash_color.rgb, flash_amount);
		EMISSION = flash_color.rgb * flash_amount * 1.35;
		ROUGHNESS = 0.82;
		ALPHA = tex.a * tint_color.a;
	}
}
