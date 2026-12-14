shader_type spatial;
uniform sampler2D flagstone : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D relief : hint_normal, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D grain : repeat_enable, filter_linear_mipmap;
uniform sampler2D rubble : source_color, repeat_enable, filter_linear_mipmap;
uniform float origin;
uniform int gallery;
varying vec2 ground;

void vertex() {
    ground = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
}

float hash(vec2 p) {
    vec3 n = fract(p.xyx * vec3(.1031, .1030, .0973));
    n += dot(n, n.yzx + 33.33);
    return fract((n.x+n.y)*n.z);
}

float noise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f*f*(3.0-2.0*f);
    return mix(mix(hash(i),hash(i+vec2(1,0)),f.x), mix(hash(i+vec2(0,1)),hash(i+vec2(1)),f.x),f.y);
}

// A worn brass orrery. All angles close on whole periods to keep the polar seam invisible.
float stroke(float d, float half_width) {
    return 1.0 - smoothstep(half_width-.01, half_width+.01, abs(d));
}

float orrery(vec2 p, float r, float a) {
    float rings = max(stroke(r-3.98,.039), stroke(r-3.33,.034));
    rings += stroke(r-3.88,.013) + stroke(r-3.44,.012) + stroke(r-2.98,.017);
    float phi = mod(a + PI/12.,TAU/12.) - PI/12.;
    vec2 q = vec2(r*cos(phi)-3.66, r*sin(phi));
    float braid = stroke(abs(r-3.66)-.145*cos(a*24.), .022);
    braid += stroke(abs(r-3.66)+.145*cos(a*24.), .022);
    float dial = stroke(length(q)-.205,.023) + stroke(length(q)-.15,.011);
    dial += stroke(abs(q.x)+abs(q.y)-.09,.028);
    float ticks = stroke(sin(72.*a)*.043,.014)*stroke(r-3.17,.071);
    float spoke = stroke(abs(q.y) - .136*(1.+q.x/2.5),.016)*step(-2.5,q.x)*step(q.x,-.69);
    return clamp(rings + ticks + mix(braid,dial,step(length(q),.24)) + spoke,0.,1.);
}

void fragment() {
    vec2 p = ground - vec2(origin,0.);
    vec2 uv = ground*.293;
    vec3 grit = texture(rubble,uv*1.77).rgb;
    float g = texture(grain,uv).g;
    float cloud = noise(ground*.63)*.48 + noise(ground*1.9)*.3 + noise(ground*6.2)*.22;
    float chip = noise(ground*19.);
    vec2 worn = p + .018*vec2(chip, g) + .032*vec2(cloud, noise(p*3.1));
    float r = length(worn);
    float a = atan(worn.y,worn.x);
    vec2 blocks = worn / vec2(1.38,.92);
    blocks.x += hash(vec2(floor(blocks.y),origin));
    // Radial voussoirs around the bell pit, staggered paving elsewhere.
    if (gallery > 0 && r < 4.12 && r > .76) {
        blocks = vec2(a/TAU*(r > 2.37 ? 24. : 12.), (r-.76)/.84);
        blocks.x += floor(blocks.y)*.5;
    }
    vec2 edge = abs(fract(blocks+.5)-.5);
    float joint = min(edge.x,edge.y) - max(.0,chip-.47)*(.02+grit.r*.13);
    float slab = hash(floor(blocks));
    float bevel = smoothstep(.001,.037,joint);
    float cut = smoothstep(.003,.019,joint);
    vec3 stone = texture(flagstone,uv).rgb;
    vec3 base = mix(stone,grit,.23) * mix(vec3(.48,.52,.52),vec3(1.32,1.15,.94),slab);
    base *= (.43+.72*bevel) * (.33+.67*cut);
    float alloy = 0.;
    float cloth = 0.;
    if (gallery != 0) {
        alloy = orrery(worn,r,a);
        if (gallery == 1) {
            float cross = min(abs(worn.x),abs(worn.y));
            alloy += stroke(cross-.43,.025)*step(r,3.);
            base *= mix(vec3(1.),vec3(.39,.84,.83),stroke(cross,.41)*step(r,3.));
        }
    } else {
        float hem = abs(worn.y);
        float fray = noise(p*vec2(15.,1.))*.23 + chip*.11 + noise(p*1.6)*.45 - .15;
        cloth = smoothstep(hem,hem+.04,1.6-fray)*smoothstep(.24,.38,cloud+.21*chip);
        vec3 weave = vec3(.23,.021,.012) * (.32+grit.r+.35*chip);
        base = mix(base,weave,cloth);
        float vine = stroke(abs(hem-1.) - .09*sin(p.x*11.),.019);
        alloy = cloth*(vine + stroke(hem-1.17,.023)+stroke(hem-.8,.015));
    }
    float border = abs(p.y);
    alloy += stroke(border-5.31,.026) + stroke(border-5.42,.012);
    alloy = clamp(alloy,0.,1.)*smoothstep(.17,.61,cloud+.23*chip-.08*g)*mix(cut,1.,cloth);
    float tarnish = smoothstep(.29,.64,cloud);
    base = mix(base, mix(vec3(.046,.124,.114),vec3(.65,.39,.15),tarnish),alloy);

    // Damp patches and dirt break up the pattern across the individual slabs.
    float wet = smoothstep(.53,.71,cloud + (g-.6)*.2)*(1.-cloth)*cut;
    float margin = max(abs(p.y),abs(p.x));
    float soot = smoothstep(4.3,7.2,margin+.9*cloud);
    base *= mix(.64,1.18,cloud)*(1.-soot*.6)*(1.-.4*wet);
    vec2 bumps = texture(relief,uv).rg*2.-1.;
    float depth = mix(.013*bevel,0.,cloth) + .003*alloy + .005*grit.r;
    vec3 surface = vec3(p.x,depth,p.y);
    vec3 face = normalize(cross(dFdy(surface),dFdx(surface)));
    if (face.y < 0.) face = -face;
    vec3 n = normalize(face + vec3(bumps.x,0.,bumps.y)*mix(.65,.16,wet));
    NORMAL = normalize((VIEW_MATRIX*vec4(n,0.)).xyz);

    // The lancets cast narrow pools across the floor, broken up by the leadwork.
    float shaft = p.x + .26*p.y - .38;
    float beam = exp(-.57*shaft*shaft) + .44*exp(-1.16*pow(abs(shaft+3.8),2.));
    float bars = .35+.65*smoothstep(.04,.21,abs(sin(shaft*3.6)));
    float light = beam*bars*smoothstep(-6.,-1.,p.y)*(1.-smoothstep(1.,5.,p.y));
    ALBEDO = base*(.71+.97*light);
    EMISSION = vec3(.023,.055,.094) * light * (.13+wet) * cut;
    ROUGHNESS = clamp(.55+.35*g-.42*wet-.12*alloy,.32,1.);
    METALLIC = alloy*.53;
    SPECULAR = (.21+.24*wet)*bevel;
}
