shader_type spatial;
render_mode diffuse_lambert, cull_back;

uniform sampler2DArray texture_array  : source_color, filter_nearest;
uniform sampler2DArray destroy_stages : source_color, filter_nearest;
uniform float          progress       : hint_range(0.0, 1.0) = 0.0;

varying vec2  v_uv;
varying float v_layer;
varying float v_ao;

void vertex() {
    v_uv   = UV;
    v_layer = UV2.x;
    v_ao   = COLOR.r;
}

void fragment() {
    // Block texture — identical to chunk shader
    vec3 block_uv = vec3(fract(v_uv), v_layer);
    vec4 albedo   = texture(texture_array, block_uv);
    albedo.rgb   *= v_ao;

    // Crack overlay on top
    /*int  stage = int(progress * 10.0);
    vec4 crack  = texture(destroy_stages, vec3(UV, float(stage)));

    ALBEDO = mix(albedo.rgb, crack.rgb, crack.a * 0.9);*/
	ALBEDO = albedo.rgb;
}