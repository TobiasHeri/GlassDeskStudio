
// Adapted from Pavel Dobryakov, WebGL-Fluid-Simulation (MIT, see LICENSE).
// R,G = velocity, B = dye, A = curl then pressure. Divergence is invariant
// during the Jacobi iterations, recomputed from adjacent packed velocities.
uniform vec4 a,b,pointer;
void main(){
    vec2 u=gl_TexCoord[0].xy;
    vec2 dx=vec2(view.x,0.),dy=vec2(0.,view.y);
    vec4 m=texture2D(noiseMap,u);
    if(position.x==0.){
        float dt=view.z;
        // Trace through the midpoint to avoid stair steps on fast curved fronts.
        vec2 mid=texture2D(noiseMap,u-m.xy*(.5*dt)).xy;
        vec4 adv=texture2D(noiseMap,u-mid*dt);
        vec2 v=adv.xy*exp(-dt*(.13+1.3*a.y));
        float dye=adv.z*exp(-dt*.38);
        for(int i=0;i<5;i++){
            if(i==4 && pointer.z==0.)break;
            float j=float(i);
            vec2 center=.5+vec2(.38,.235)*sin(view.w*vec2(.22+.031*j,.41)+j*vec2(3.97,1.73));
            vec2 dir=vec2(cos(j*3.2+view.w*.7),sin(j+view.w*.62));
            float strength=a.z+b.x;
            if(i==4){center=pointer.xy;strength=pointer.z*3.;}
            vec2 p=(u-center)*vec2(b.y,1.);
            float d2=dot(p,p);
            if(d2>.06 || strength==0.)continue;
            float f=exp(-d2*315.)*strength;
            v+=dt*f*(dir*.92+vec2(-p.y,p.x)*(5.+13.*a.x));
            dye+=dt*f*1.95*(.7+.30*cos(6.*view.w+j));
        }
        if(a.w>.5 && a.z>0.){
            vec2 p=u-.5;
            float k=sin(17.*p.x+4.*cos(p.y*11.)+sin(p.x*27.));
            dye+=exp(-12.*dot(p,p))*(.53+.44*k);
            v+=.075*vec2(cos(21.*p.y),sin(21.*p.x));
        }
        gl_FragColor=vec4(clamp(v,-.62,.62),min(3.,dye),0.);
        return;
    }
    vec4 L=texture2D(noiseMap,u-dx),R=texture2D(noiseMap,u+dx);
    vec4 T=texture2D(noiseMap,u+dy),B=texture2D(noiseMap,u-dy);
    if(position.x==1.) m.w=.5*(R.y-L.y-T.x+B.x);
    if(position.x==2.){
        vec2 force=.5*vec2(abs(T.w)-abs(B.w),abs(L.w)-abs(R.w));
        m.xy+=force/(length(force)+.0001)*a.x*m.w*view.z*10.;
        m.w=0.;
    }
    if(position.x==3.) m.w=(L.w+R.w+B.w+T.w-.5*(R.x-L.x+T.y-B.y))*.25;
    if(position.x==4.) {
        m.xyz+=min(.105,view.z*2.7)*(L.xyz+R.xyz+T.xyz+B.xyz-4.*m.xyz);
        m.xy-=vec2(R.w-L.w,T.w-B.w);
    }
    gl_FragColor=m;
}
