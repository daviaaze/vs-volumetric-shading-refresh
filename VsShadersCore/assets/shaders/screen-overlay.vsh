#version 330 core

in vec3 vertex;
in vec2 uv;

out vec2 fragUv;

void main() {
    fragUv = uv;
    gl_Position = vec4(vertex, 1.0);
}
