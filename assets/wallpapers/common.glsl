
uniform vec4 a,b,c,pointer;
#define t position.z
vec2 uv(){return (gl_FragCoord.xy*view.xy+position.xy)/view.zw;}
vec2 point(){return (uv()-.5)*vec2(view.z/view.w,1.);}
float hash(vec2 p){
    vec3 z=fract(vec3(p.xyx)*vec3(.1031,.1030,.0973));
    z+=dot(z,z.yzx+33.33);
    return fract((z.x+z.y)*z.z);
}
float field(vec2 p){ vec2 f=fract(p);return texture2D(noiseMap,(floor(p)+f*f*(3.-2.*f)+.5)/256.).r; }
void finish(vec3 color){gl_FragColor=vec4(color*sky.a,1.);}
