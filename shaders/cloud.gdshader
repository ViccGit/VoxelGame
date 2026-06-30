shader_type spatial;

render_mode depth_draw_always, unshaded, cull_back;
void fragment() {
    ALPHA = 0.001; 
}