shader_type spatial;
// Removed 'blend_mix' as blending is no longer needed for opaque geometry
render_mode diffuse_lambert, cull_back, depth_draw_always;

uniform sampler2DArray texture_array : source_color, filter_nearest;

varying vec2  v_uv;
varying flat float v_layer;
varying float v_ao;

void vertex() {
    v_uv    = UV;
    v_layer = UV2.x;
    v_ao    = COLOR.r;
}

void fragment() {
    // Wrap UVs cleanly for greedy meshing atlas sampling
    vec3 uv_coords = vec3(fract(v_uv), v_layer);
    
    // Fetch only the RGB channels, ignoring Alpha entirely
    vec3 texture_color = texture(texture_array, uv_coords).rgb;
    
    // Apply Ambient Occlusion data passed from the vertex shader
    ALBEDO = texture_color * v_ao;
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
}