#version 330 core

uniform float time;
uniform vec2 resolution;

in vec2 fragUv;
out vec4 outColor;

void main() {
    vec2 screenPos = fragUv;
    
    // Subtle realistic vignette (much more subtle than before)
    float dist = distance(screenPos, vec2(0.5));
    float vignette = smoothstep(1.2, 0.0, dist);
    
    // Very subtle contrast enhancement instead of rainbow colors
    vec3 enhancement = vec3(1.02, 1.01, 1.0); // Tiny warm bias
    
    // Make it extremely subtle - barely visible
    float intensity = 0.005; // Much lower than 0.1
    
    outColor = vec4(enhancement * vignette, intensity * vignette);
}
