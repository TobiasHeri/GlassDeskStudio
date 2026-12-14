
// Trace a continuous height field. Footprint filtering merges distant grid cells.
float hills(vec2 p){
    float n=field(p*.28)+.52*field(p*.57+vec2(.1,t*.025))+.18*field(p*1.26);
    return (.28+1.95*a.x+pointer.z*.4)*n*n*smoothstep(.4,6.,abs(p.x+sin(.29*p.y)*1.28));
}
void main(){
    vec2 p=point();
    vec3 rd=normalize(vec3(p.x+.15*pointer.x,p.y-.067+.05*pointer.y,.88));
    vec3 ro=vec3(.25*sin(.17*t),.79+1.98*a.y+.075*cos(.27*t),t*1.12);
    // Above the global height bound an ascending ray cannot hit terrain.
    float ceiling=2.891*(.28+1.95*a.x+pointer.z*.4)+.02;
    float d=.04;
    for(int i=0;i<38;i++){
        vec3 v=ro+rd*d;
        if(d>=30. || (rd.y>=0. && v.y>ceiling)){d=32.;break;}
        float delta=v.y-hills(v.xz);
        if(delta<.0006*d)break;
        d+=max(.003,min(.72+ .033*d,delta*.57));
    }
    vec3 v=ro+rd*d;
    float vis=1.-smoothstep(15.,30.,d);
    vec2 g=v.xz*(1.+a.z*3.);
    vec2 fw=clamp(fwidth(g),.001,1.);
    vec2 q=abs(fract(g-.5)-.5)/fw;
    float line=min(q.x,q.y);
    float pulse=pow(max(0.,cos(d*.52-t*1.25)),22.)*(.09+pointer.w);
    float haze=exp(-abs(p.y-.062)*7.)*a.w*(.48+.42*field(p*4.+t*.035));
    vec3 color=sky.rgb+shade.rgb*haze;
    vec2 f=(p+vec2(0.,-.012*t))*21.;
    float spark=hash(floor(f));
    color+=shade.rgb*step(.91,spark)*exp(-180.*dot(fract(f)-.5,fract(f)-.5))*abs(sin(t+spark*90.));
    float edge=exp(-line*line*1.55)+c.x*exp(-line*.39);
    color=mix(color,sky.rgb+shade.rgb*(.08+.24*haze)+mix(shade.rgb,light.rgb,.17)*edge*(pulse+.52+max(0.,v.y)*.12),vis);
    finish(color*(1.-.34*length(p)));
}
