// PROTOTYPE, throwaway. Soft contact blob (style.stage.contact): ink at opacity, soft edge.
// Colour pre-compensated for the window server's premultiplied-sRGB compositing (see catcher.gdshader).
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

uniform vec3 color = vec3(0.252, 0.231, 0.259);
uniform float opacity = 0.55;
uniform float soft = 0.6;

vec3 to_srgb(vec3 c) { return mix(c * 12.92, 1.055 * pow(c, vec3(1.0 / 2.4)) - 0.055, step(0.0031308, c)); }
vec3 to_lin(vec3 c) { return mix(c / 12.92, pow((c + 0.055) / 1.055, vec3(2.4)), step(0.04045, c)); }

void fragment() {
	float r = length((UV - 0.5) * 2.0);
	float a = opacity * (1.0 - smoothstep(1.0 - soft, 1.0, r));
	ALBEDO = a > 0.001 ? to_lin(to_srgb(color) * a) / a : vec3(0.0);
	ALPHA = a;
}
