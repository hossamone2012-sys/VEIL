shader_type canvas_item;

uniform vec4 flash_color : source_color = vec4(0.65, 0.95, 1.0, 1.0);
uniform float flash_amount : hint_range(0.0, 1.0) = 0.0;

void fragment() {
    vec4 base = texture(TEXTURE, UV);
    vec3 lit = mix(base.rgb, flash_color.rgb, flash_amount * base.a);
    COLOR = vec4(lit, base.a);
}
