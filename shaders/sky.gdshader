shader_type sky;
render_mode use_half_res_pass;

uniform vec3 sky_color_top     : source_color = vec3(0.08, 0.17, 0.48);
uniform vec3 sky_color_horizon : source_color = vec3(0.18, 0.38, 0.68);
uniform vec3 fog_color         : source_color = vec3(0.18, 0.38, 0.68);
uniform float band_count : hint_range(2.0, 16.0) = 6.0;
uniform float dither_strength : hint_range(0.0, 0.1) = 0.02;

float hash(vec2 p) {
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

void sky() {
    float t = clamp(EYEDIR.y, 0.0, 1.0);
    float horizon = clamp(1.0 - abs(EYEDIR.y) * 3.0, 0.0, 1.0);

    float eased = sqrt(t);
    float dither = (hash(SCREEN_UV) - 0.5) * dither_strength;
    float banded = clamp(floor(eased * band_count) / band_count + dither, 0.0, 1.0);

    vec3 color = mix(sky_color_horizon, sky_color_top, banded);
    color = mix(color, fog_color, horizon * 0.6);

    COLOR = color;
}