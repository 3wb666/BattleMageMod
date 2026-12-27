shader_type canvas_item;
render_mode blend_mix;

// [R7 #VIS-12] 《变身贝亚娜》特效：暖金描边 + 呼吸光晕（参数定稿 JSON）
// - glow:   颜色 #ffb84d，描边半径 14px，强度 0.72
// - pulse:  颜色 #ffd696，频率 1.2Hz，强度 0.16
// 描边采样半径不得超过图集页 16px 的透明安全边距，防止采样到相邻帧串色。

uniform vec4 glow_color : source_color = vec4(1.0, 0.722, 0.302, 1.0);
uniform float glow_strength : hint_range(0.0, 1.0) = 0.0;
uniform float glow_radius : hint_range(0.0, 16.0) = 14.0;

uniform vec4 pulse_color : source_color = vec4(1.0, 0.839, 0.588, 1.0);
uniform float pulse_frequency : hint_range(0.0, 8.0) = 1.2;
uniform float pulse_strength : hint_range(0.0, 1.0) = 0.16;

const int SAMPLE_DIRECTIONS = 8;

void fragment() {
	vec4 base = texture(TEXTURE, UV);
	vec2 texel = 1.0 / vec2(textureSize(TEXTURE, 0));

	// 描边：沿 8 个方向在半径内取邻域 alpha 最大值
	float outline = 0.0;
	for (int i = 0; i < SAMPLE_DIRECTIONS; i++) {
		float angle = TAU * float(i) / float(SAMPLE_DIRECTIONS);
		vec2 dir = vec2(cos(angle), sin(angle));
		outline = max(outline, texture(TEXTURE, UV + dir * glow_radius * texel).a);
	}

	float edge = clamp(outline - base.a, 0.0, 1.0) * glow_strength;

	// 呼吸光晕：整体色相向 pulse_color 偏移
	float pulse = 0.5 + 0.5 * sin(TIME * pulse_frequency * TAU);
	vec3 tinted = mix(base.rgb, base.rgb * pulse_color.rgb, pulse_strength * pulse);

	vec3 rgb = mix(tinted, glow_color.rgb, edge);
	float alpha = max(base.a, edge);
	COLOR = vec4(rgb * COLOR.rgb, alpha * COLOR.a);
}
