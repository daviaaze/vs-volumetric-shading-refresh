#version 330 core


in vec2 texCoord;
in vec3 viewRay;

uniform sampler2D sceneColor;
uniform sampler2D sceneDepth;
uniform sampler2D sceneNormal;

uniform float ssrIntensity;
uniform int ssrSteps;
uniform float ssrStepSize;
uniform float ssrThickness;
uniform float maxRayDistance;
uniform vec2 screenSize;
uniform vec3 cameraPosition;

out vec4 fragColor;

vec3 reconstructWorldPos(vec2 uv, float depth) {
    float linearDepth = depth * 100.0;
    return cameraPosition + viewRay * linearDepth;
}

vec3 worldToScreen(vec3 worldPos) {
    vec3 relativePos = worldPos - cameraPosition;
    float dist = length(relativePos);
    
    if (dist < 0.01) return vec3(-1.0);
    
    vec2 screenXY = relativePos.xy / (relativePos.z + 1.0) * 0.5 + 0.5;
    float screenZ = clamp(dist / 200.0, 0.0, 1.0);
    
    return vec3(screenXY, screenZ);
}

vec3 screenSpaceRaycast(vec3 rayOrigin, vec3 rayDir) {
    vec3 currentPos = rayOrigin;
    vec3 stepDir = rayDir * ssrStepSize;
    
    for (int i = 0; i < ssrSteps; i++) {
        currentPos += stepDir;
        
        vec3 screenPos = worldToScreen(currentPos);
        
        if (screenPos.x < 0.0 || screenPos.x > 1.0 || 
            screenPos.y < 0.0 || screenPos.y > 1.0 ||
            screenPos.z < 0.0 || screenPos.z > 1.0) {
            break;
        }
        
        float sampledDepth = texture(sceneDepth, screenPos.xy).r;
        
        if (screenPos.z > sampledDepth) {
            float depthDiff = screenPos.z - sampledDepth;
            
            if (depthDiff < ssrThickness) {
                vec3 refinedPos = currentPos - stepDir * 0.5;
                for (int j = 0; j < 4; j++) {
                    vec3 testScreen = worldToScreen(refinedPos);
                    float testDepth = texture(sceneDepth, testScreen.xy).r;
                    
                    if (testScreen.z > testDepth) {
                        refinedPos -= stepDir * 0.25;
                    } else {
                        refinedPos += stepDir * 0.25;
                    }
                    stepDir *= 0.5;
                }
                
                vec3 finalScreen = worldToScreen(refinedPos);
                return texture(sceneColor, finalScreen.xy).rgb;
            }
        }
        
        if (distance(currentPos, rayOrigin) > maxRayDistance) {
            break;
        }
    }
    
    return vec3(0.0); // No reflection found
}

float calculateFresnel(vec3 viewDir, vec3 normal, float fresnelPower) {
    float cosTheta = max(0.0, dot(-viewDir, normal));
    return pow(1.0 - cosTheta, fresnelPower);
}

void main() {
    vec3 sceneColorSample = texture(sceneColor, texCoord).rgb;
    float depth = texture(sceneDepth, texCoord).r;
    vec3 normal = normalize(texture(sceneNormal, texCoord).rgb * 2.0 - 1.0);
    
    if (depth >= 0.9999) {
        fragColor = vec4(sceneColorSample, 1.0);
        return;
    }
    
    vec3 worldPos = reconstructWorldPos(texCoord, depth);
    vec3 viewDir = normalize(worldPos - cameraPosition);
    
    vec3 reflectionRay = reflect(viewDir, normal);
    
    float roughness = 0.2;
    if (roughness > 0.8) {
        fragColor = vec4(sceneColorSample, 1.0);
        return;
    }
    
    vec3 reflectionColor = screenSpaceRaycast(worldPos, reflectionRay);
    
    float fresnel = calculateFresnel(viewDir, normal, 5.0);
    float reflectionStrength = fresnel * ssrIntensity * (1.0 - roughness);
    
    float rayDistance = distance(worldPos, cameraPosition);
    float distanceFalloff = 1.0 - smoothstep(50.0, maxRayDistance, rayDistance);
    reflectionStrength *= distanceFalloff;
    
    vec3 finalColor = mix(sceneColorSample, reflectionColor, reflectionStrength);
    
    fragColor = vec4(finalColor, 1.0);
}
