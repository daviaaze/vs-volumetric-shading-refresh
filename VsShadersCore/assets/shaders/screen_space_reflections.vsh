#version 330 core


in vec3 vertex;
in vec2 uv;

out vec2 texCoord;
out vec3 viewRay;

void main() {
    gl_Position = vec4(vertex, 1.0);
    texCoord = uv;
    
    viewRay = normalize(vec3(vertex.xy, -1.0));
}
