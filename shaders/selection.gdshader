shader_type spatial;
render_mode unshaded, cull_back, depth_draw_never;

uniform vec4 line_color : source_color = vec4(0.0, 0.0, 0.0, 1.0);
uniform float thickness : hint_range(0.0, 0.1) = 0.02;

void vertex() {
    VERTEX -= NORMAL * thickness;  // push inward instead of outward
}

void fragment() {
    ALBEDO = line_color.rgb;
    ALPHA = 1.0;
}