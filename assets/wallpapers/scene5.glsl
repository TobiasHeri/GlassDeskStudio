
void main(){
    vec4 v=texture2D(noiseMap,uv());
    float dye=v.z*(.35+2.05*a.x);
    vec3 ink=mix(light.rgb,shade.rgb,smoothstep(.05,.86,dye));
    if(a.y<.5) ink=shade.rgb;
    if(a.y>1.5) ink=.55+.45*cos(vec3(0.,2.,4.)+v.z*2.+v.x*4.+(a.y>2.5?6.28*mix(hash(vec2(floor(.09*t))),hash(vec2(1.+floor(.09*t))),smoothstep(0.,1.,fract(.09*t))):0.));
    float rim=clamp(length(vec2(dFdx(dye),dFdy(dye)))*view.w*.035,0.,1.);
    finish(sky.rgb+ink*(1.-exp(-1.42*dye))*(.8+.38*rim)+pow(min(dye*.51,1.),3.)*.21*mix(ink,vec3(1.),.27));
}
