
// Cubic B-spline reconstructed with four hardware-filtered samples.
vec4 fluid(vec2 coord){
    vec2 grid=coord*a.zw-.5;
    vec2 f=fract(grid), g=1.-f;
    vec2 w0=g*g*g/6., w3=f*f*f/6.;
    vec2 left=w0+(4.-6.*f*f+3.*f*f*f)/6.;
    vec2 lo=(floor(grid)+.5-w0/left)/a.zw;
    vec2 hi=(floor(grid)+1.5+w3/(1.-left))/a.zw;
    return mix(mix(texture2D(noiseMap,hi),texture2D(noiseMap,vec2(lo.x,hi.y)),left.x),
               mix(texture2D(noiseMap,vec2(hi.x,lo.y)),texture2D(noiseMap,lo),left.x),left.y);
}
void main(){
    vec4 v=fluid(uv());
    float dye=v.z*(.35+2.05*a.x);
    vec3 ink=mix(light.rgb,shade.rgb,smoothstep(.05,.86,dye));
    if(a.y<.5) ink=shade.rgb;
    if(a.y>1.5) ink=.55+.45*cos(vec3(0.,2.,4.)+v.z*2.+v.x*4.+(a.y>2.5?6.28*mix(hash(vec2(floor(.09*t))),hash(vec2(1.+floor(.09*t))),smoothstep(0.,1.,fract(.09*t))):0.));
    vec3 paper=sky.rgb;
    float lum=dot(paper,vec3(.2126,.7152,.0722));
    vec3 contrast=vec3(step(lum,.46));
    float separation=length(ink-paper);
    ink=mix(ink,contrast,.68*(1.-smoothstep(.05,.58,separation)));
    float density=1.-exp(-1.85*dye);
    float rim=length(vec2(dFdx(dye),dFdy(dye)))*view.w*view.y;
    float edge=smoothstep(1.,40.,rim);
    vec3 pigment=mix(ink,contrast,.08*edge+.09*smoothstep(.6,1.8,dye));
    finish(mix(paper,pigment,min(1.,density*(1.+.32*edge))));
}
