shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

uniform vec4 base_color : source_color = vec4(0.12, 0.13, 0.15, 1.0);
uniform vec4 moss_color : source_color = vec4(0.06, 0.11, 0.08, 1.0);
uniform float roughness_val : hint_range(0.0, 1.0) = 0.85;
uniform float normal_scale : hint_range(0.0, 3.0) = 1.2;
uniform sampler2D texture_albedo : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D texture_normal : hint_normal, filter_linear_mipmap, repeat_enable;
uniform sampler2D texture_roughness : hint_roughness_r, filter_linear_mipmap, repeat_enable;

// Simple procedural noise for gothic wear and moisture in crevices
float rand(vec2 co) {
    return fract(sin(dot(co.xy, vec2(12.9898, 78.233))) * 43758.5453);
}

float noise(vec2 st) {
    vec2 i = floor(st);
    vec2 f = fract(st);
    float a = rand(i);
    float b = rand(i + vec2(1.0, 0.0));
    float c = rand(i + vec2(0.0, 1.0));
    float d = rand(i + vec2(1.0, 1.0));
    vec2 u = f * f * (3.0 - 2.0 * f);
    return mix(a, b, u.x) + (c - a) * u.y * (1.0 - u.x) + (d - b) * u.x * u.y;
}

void fragment() {
    // Triplanar-like UV approximation or standard UV scaling
    vec2 uv = UV * 3.0;
    float n = noise(uv * 4.0);
    float n_large = noise(uv * 0.8);
    
    vec4 tex_col = texture(texture_albedo, uv);
    vec3 col = mix(base_color.rgb * 0.8, base_color.rgb * 1.3, n_large);
    col = mix(col, tex_col.rgb * base_color.rgb * 2.0, 0.5);
    
    // Moisture / moss in crevices (where noise is lower or higher)
    float crack_moss = smoothstep(0.3, 0.5, n);
    col = mix(moss_color.rgb * 0.7, col, crack_moss);
    
    ALBEDO = col;
    ROUGHNESS = clamp(roughness_val + (1.0 - crack_moss) * 0.2 - n * 0.1, 0.1, 1.0);
    
    vec4 norm_tex = texture(texture_normal, uv);
    NORMAL_MAP = norm_tex.rgb;
    NORMAL_MAP_DEPTH = normal_scale;
}
