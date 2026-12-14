
vec3 sampleEarth(vec2 u,float i){
    return texture2D(noiseMap,vec2(u.x,(clamp(u.y,.001,.999)+i)/3.)).rgb;
}
void main(){
    float aspect=view.z/view.w;
    vec2 p=(uv()-vec2(.12+.76*b.y,.12+.76*b.z))*vec2(aspect,1.);
    float radius=(.13+.39*b.x)*min(1.,aspect)/( .8+b.w*.5);
    p/=radius;
    float r=length(p);
    float rot=.045+t*.003+pointer.x;
    float az=c.x>0.?(a.w-rot)*6.283185:(a.w-.5)*4.9;
    float el=c.x>0.?c.y:.38;
    vec3 sun=vec3(sin(az)*cos(el),sin(el),cos(az)*cos(el));
    vec3 n=vec3(p,sqrt(max(0.,1.-r*r)));
    float nd=dot(n,sun);
    vec3 blue=vec3(.09,.44,1.);
    vec3 col=vec3(.001,.003,.009);
    if(r>=1.){
        vec2 g=point()*93.;
        float star=hash(floor(g));
        if(star>=1.-.082*a.z){
        vec2 d=fract(g)-.22-.56*vec2(hash(floor(g)+43.),hash(floor(g)+27.));
        col+=exp(-55.*dot(d,d))*.57;
        }
        col+=blue*a.y*exp(-44.*(r-1.))*(.17+.74*max(0.,nd));
    }else{
        float cs=cos(pointer.y),sn=sin(pointer.y);
        vec2 yz=mat2(cs,sn,-sn,cs)*n.yz;
        vec2 map=vec2(.5+rot+atan(n.x,yz.y)/6.283185,.5-asin(clamp(yz.x,-1.,1.))/3.141593);
        vec3 day=sampleEarth(map,0.);
        vec3 night=sampleEarth(map,1.);
        float cloud=a.x==0.?0.:sampleEarth(map+vec2(t*.00037,0.),2.).r*a.x;
        float water=smoothstep(.016,.12,day.b-day.r);
        float glint=pow(max(0.,dot(n,normalize(sun+vec3(0.,0.,1.)))),75.)*water;
        float edge=pow(1.-n.z,3.);
        vec3 land=mix(day*1.13+.64*glint*vec3(1.,.89,.71),vec3(1.16),cloud);
        float noon=smoothstep(-.16,.17,nd);
        col=land*(.12+sqrt(max(0.,nd)))*noon+(night*1.23+.012*blue+cloud*.035)*(1.-noon);
        col+=blue*a.y*(.78*edge+.28*pow(1.-n.z,1.6))*(.35+noon);
        col+=vec3(1.,.36,.12)*exp(-abs(nd)*16.)*(.09+.4*edge);
    }
    finish(col);
}
