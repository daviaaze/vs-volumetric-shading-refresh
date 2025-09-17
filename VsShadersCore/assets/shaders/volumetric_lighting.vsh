#version 330 core


out vec2 texCoord;
out vec3 worldRay;

uniform mat4 projectionMatrix;
uniform mat4 modelViewMatrix;
uniform mat4 inverseProjectionMatrix;
uniform mat4 inverseModelViewMatrix;

void main() {
    float x = -1.0 + float((gl_VertexID & 1) << 2);
    float y = -1.0 + float((gl_VertexID & 2) << 1);
    
    gl_Position = vec4(x, y, 0.0, 1.0);
    texCoord = vec2((x + 1.0) * 0.5, (y + 1.0) * 0.5);
    
    vec4 clipPos = vec4(x, y, 1.0, 1.0);
    vec4 viewPos = inverseProjectionMatrix * clipPos;
    viewPos.xyz /= viewPos.w;
    vec4 worldPos = inverseModelViewMatrix * vec4(viewPos.xyz, 0.0);
    worldRay = normalize(worldPos.xyz);
}
