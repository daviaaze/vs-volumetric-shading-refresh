#version 330 core


in vec2 texCoord;
in vec3 worldRay;

uniform float time;
uniform float sunStrength;
uniform float moonStrength;
uniform float atmosphericDensity;
uniform float volumetricIntensity;
uniform float scatteringCoeff;
uniform float extinctionCoeff;
uniform float phaseG;
uniform vec3 lightDirection;

uniform sampler2D sceneColor;
uniform sampler2D sceneDepth;
uniform sampler2D shadowMap;

out vec4 fragColor;

float phaseFunction(float cosTheta, float g) {
    float g2 = g * g;
    float denom = 1.0 + g2 - 2.0 * g * cosTheta;
    return (1.0 - g2) / (4.0 * 3.14159265 * pow(denom, 1.5));
}

float noise3D(vec3 p) {
    return fract(sin(dot(p, vec3(12.9898, 78.233, 45.5432))) * 43758.5453);
}

vec3 calculateVolumetricLighting(vec3 rayOrigin, vec3 rayDirection, float maxDistance) {
    const int NUM_STEPS = 32; // High quality sampling
    const float STEP_SIZE = maxDistance / float(NUM_STEPS);
    
    vec3 currentPos = rayOrigin;
    vec3 step = rayDirection * STEP_SIZE;
    
    vec3 totalLighting = vec3(0.0);
    float totalTransmittance = 1.0;
    
    float timeOffset = time * 0.1;
    
    for (int i = 0; i < NUM_STEPS; i++) {
        float density = atmosphericDensity;
        density *= 0.8 + 0.4 * noise3D(currentPos * 0.01 + vec3(timeOffset));
        
        float cosTheta = dot(normalize(lightDirection), rayDirection);
        float phase = phaseFunction(cosTheta, phaseG);
        
        float extinction = exp(-extinctionCoeff * density * STEP_SIZE);
        
        vec3 lightColor = vec3(1.0, 0.9, 0.7) * sunStrength;
        lightColor += vec3(0.2, 0.4, 0.8) * moonStrength * 0.3;
        
        vec3 scatteredLight = lightColor * scatteringCoeff * density * phase;
        scatteredLight *= totalTransmittance * (1.0 - extinction);
        
        totalLighting += scatteredLight;
        totalTransmittance *= extinction;
        
        currentPos += step;
        
        if (totalTransmittance < 0.01) break;
    }
    
    return totalLighting * volumetricIntensity;
}

vec3 reconstructWorldPos(vec2 uv, float depth) {
    // This is a simplified version - in practice, we'd use proper camera matrices
    vec3 viewRay = worldRay;
    float linearDepth = depth * 1000.0; // Convert to world units
    return viewRay * linearDepth;
}

void main() {
    vec3 sceneColorSample = texture(sceneColor, texCoord).rgb;
    float sceneDepthSample = texture(sceneDepth, texCoord).r;
    
    // Reconstruct world position
    vec3 worldPos = reconstructWorldPos(texCoord, sceneDepthSample);
    float rayDistance = length(worldPos);
    
    if (rayDistance < 5.0) {
        fragColor = vec4(sceneColorSample, 1.0);
        return;
    }
    
    vec3 rayOrigin = vec3(0.0); // Camera position (simplified)
    vec3 rayDir = normalize(worldRay);
    
    vec3 volumetricLight = calculateVolumetricLighting(rayOrigin, rayDir, rayDistance);
    
    // Blend with scene
    vec3 finalColor = sceneColorSample + volumetricLight;
    
    // Tone mapping and exposure
    finalColor = finalColor / (finalColor + vec3(1.0));
    finalColor = pow(finalColor, vec3(1.0 / 2.2)); // Gamma correction
    
    fragColor = vec4(finalColor, 1.0);
}
