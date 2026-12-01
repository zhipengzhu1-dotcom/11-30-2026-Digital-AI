// PROTOTYPE, throwaway. Shadow catcher on the Floor: invisible where lit, shadow ink where the key
// light's shadow map says shadow. light() scales ALPHA by (1 - ATTENUATION); only the key light reaches
// this layer (cull masks). (render_mode shadow_to_opacity was tried first: it caps alpha by
// length(albedo * ambient), so a dark shadow can never be opaque enough.)
// Godot blends a transparent viewport premultiplied in LINEAR space and then encodes to sRGB, but the
// window server composites premultiplied sRGB, so a tinted shadow would come out lighter than the
// desktop. The colour is pre-compensated: emit srgb_to_linear(linear_to_srgb(c) * a) / a.
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, specular_disabled, ambient_light_disabled, fog_disabled;

uniform vec3 color = vec3(0.252, 0.231, 0.259);
uniform float opacity = 0.55;
uniform float fade_radius = 1.8;   // fade the catcher out away from her (metres)

vec3 to_srgb(vec3 c) { return mix(c * 12.92, 1.055 * pow(c, vec3(1.0 / 2.4)) - 0.055, step(0.0031308, c)); }
vec3 to_lin(vec3 c) { return mix(c / 12.92, pow((c + 0.055) / 1.055, vec3(2.4)), step(0.04045, c)); }

void fragment() {
	vec3 wp = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
	vec3 centre = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
	float d = length(wp.xz - centre.xz);
	float a = opacity * (1.0 - smoothstep(fade_radius * 0.6, fade_radius, d));
	ALBEDO = vec3(0.0);
	EMISSION = a > 0.001 ? to_lin(to_srgb(color) * a) / a : vec3(0.0);
	ALPHA = a;
}

void light() {
	ALPHA *= 1.0 - ATTENUATION;   // only the key light reaches this layer (cull masks)
}
