using System;
using System.Drawing;

namespace GlassDesk
{
    internal sealed partial class RainRenderer
    {
        Effect optics;
        Size cachedWorld, cachedBuffer;
        Rectangle cachedArea;
        // Two disk intersections packed side-by-side in RGB8. Cache the light paths,
        // including the viewport origin so a moving preview never reuses a stale map.
        void BindOptics(Rectangle area,Size world,int w,int h) {
            glBindTexture(3553,3);
            if(cachedWorld==world && cachedArea==area && cachedBuffer==new Size(w,h)) return;
            if(optics==null) optics=new Effect(Header+Orbit+Geometry);
            Texture(3,2*w,h,IntPtr.Zero);
            glTexParameteri(3553,10241,9728); glTexParameteri(3553,10240,9728);
            glDisable(0x0BD0); // dithering would corrupt the packed coordinates
            use(optics.Id);
            vector(optics.View,area.Width/(float)w,area.Height/(float)h,world.Width,world.Height);
            for(int layer=0;layer<2;layer++) {
                vector(optics.Position,area.Left,world.Height-area.Bottom,layer,0);
                Quad();
                glCopyTexSubImage2D(3553,0,w*layer,0,0,0,w,h);
            }
            glEnable(0x0BD0);
            cachedArea=area; cachedBuffer=new Size(w,h); cachedWorld=world;
        }

        // Adapted from sayed1145/glsl-black-hole (MIT, see LICENSE).
        const string Orbit=@"
vec2 diskPoint(){
    vec2 p=(gl_FragCoord.xy*view.xy+position.xy-.5*view.zw)/min(view.w,view.z*1.35);
    float c=cos(.155),s=sin(.155);
    return mat2(c,-s,s,c)*p*15.0;
}
";
        const string Geometry=@"
vec3 acceleration(vec3 p,float h2){
    float r2=dot(p,p);
    return -1.5*h2*p/(r2*r2*sqrt(r2));
}
void main(){
    vec2 p=diskPoint();
    float b=length(p);
    float w=smoothstep(.3,1.5,-p.y)*(1.-smoothstep(5.,7.,b));
    if(b>2.598) p*=(2.598+(b-2.598)*(1.+.30*w))/b;
    vec3 origin=80.*vec3(0.,sin(.092),cos(.092));
    vec3 v=-normalize(origin);
    vec3 pos=origin+vec3(p.x,0.,0.)+p.y*normalize(cross(vec3(1.,0.,0.),v));
    vec3 angular=cross(pos,v);
    float h2=dot(angular,angular);
    int hits=0;
    gl_FragColor=vec4(0.);
    for(int i=0;i<360;i++){
        float r=length(pos);
        if(r<1.015 || (r>85. && dot(pos,v)>0.)) break;
        float dt=clamp(r*.052,.012,3.);
        vec3 halfv=v+acceleration(pos,h2)*dt*.5;
        vec3 next=pos+halfv*dt;
        v=halfv+acceleration(next,h2)*dt*.5;
        if(pos.y*next.y<0.){
            vec3 hit=mix(pos,next,pos.y/(pos.y-next.y));
            float rr=length(hit.xz);
            if(rr>2.4 && rr<24.){
                if(hits==int(position.z)){
                    float packedRadius=rr*2048.;
                    gl_FragColor=vec4(floor(packedRadius/256.)/255.,mod(floor(packedRadius),256.)/255.,
                        .5+atan(hit.z,hit.x)/6.2831853,1.);
                    break;
                }
                hits++;
            }
        }
        pos=next;
    }
}";
        const string BlackHole=Orbit+@"
float hash21(vec2 p){
    vec3 q=fract(vec3(p.xyx)*vec3(.1031,.1030,.0973));
    q+=dot(q,q.yzx+33.33);
    return fract((q.x+q.y)*q.z);
}
float noiseP(vec2 p,float period){
    vec2 i=floor(p),f=fract(p);
    f=f*f*(3.-2.*f);
    vec2 a=vec2(i.x,mod(i.y,period)),b=vec2(i.x,mod(i.y+1.,period));
    return mix(mix(hash21(a),hash21(a+vec2(1,0)),f.x),mix(hash21(b),hash21(b+vec2(1,0)),f.x),f.y);
}
vec3 plasma(vec3 hit){
    float r=dot(hit.rg,vec2(256.,1.))*255./2048.;
    if(r<.1) return vec3(0.);
    float a=hit.b-.5;
    float t=position.z*.125;
    float swirl=noiseP(vec2(r*1.7,a*12.-t*7.),12.);
    float rw=r+(swirl-.5)*.32;
    float filament=.54*noiseP(vec2(rw*6.,a*18.-t*12.+rw*.18),18.);
    filament+=.29*noiseP(vec2(rw*16.,a*27.-t*20.),27.);
    filament+=.17*noiseP(vec2(rw*36.,a*38.-t*31.),38.);
    float density=pow(.12+1.65*filament,2.25);
    float intensity=smoothstep(2.4,3.65,r)*exp(-max(0.,r-4.)*.23);
    intensity*=1.-smoothstep(13.,23.,r);
    intensity*=1.+.36*cos(6.2831853*a);
    vec3 gas=mix(shade.rgb,light.rgb,smoothstep(.25,1.65,intensity*density));
    return gas*intensity*(.24+1.3*density);
}
void main(){
    vec2 uv=gl_TexCoord[0].xy;
    vec3 a=texture2D(noiseMap,uv*vec2(.5,1.)).rgb;
    vec3 b=texture2D(noiseMap,uv*vec2(.5,1.)+vec2(.5,0.)).rgb;
    vec2 q=diskPoint();
    float radius=length(q),d=abs(radius-2.598);
    float px=15.*view.y/min(view.w,view.z*1.35);
    float ring=1.2*exp(-d/max(.017,px))+.22*exp(-d*5.);
    vec3 col=plasma(a)+.77*plasma(b);
    col*=max(smoothstep(2.61,2.68,radius),1.-smoothstep(.42,.85,abs(q.y)));
    vec2 star=q*16.;
    float sparkle=step(.993,hash21(floor(star)))*exp(-40.*dot(fract(star)-.5,fract(star)-.5));
    vec3 back=sky.rgb+vec3(sparkle*.55);
    col+=back*smoothstep(2.58,2.75,radius);
    col+=shade.rgb*(.2*exp(-d*1.3)+.12*exp(-abs(q.y)*1.3)*smoothstep(2.,4.,radius));
    col+=ring*light.rgb;
    gl_FragColor=vec4(1.-exp(-col*sky.w*1.4),1.);
}";
    }
}
