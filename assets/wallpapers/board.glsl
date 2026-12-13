
// One cached texel stores copper coverage, pulse phase, group and substrate detail.
void main(){
    vec2 p=point()*(1.5+a.x*2.2);
    vec2 id=floor(p+.5);
    float seed=hash(id+a.y);
    vec2 f=p-id;
    vec2 q=abs(f);
    if(dot(id,id)<.1) seed=.99;
    else if(seed<.53) {
        if(seed<.28) q=q.yx;
        q.y=abs(q.y-.078);
    }
    if(q.y>q.x) q=q.yx;
    float size=.065+.165*seed;
    float edge=q.x-size;
    float pitch=.022;
    float w=max(.0015,fwidth(p.x)*.8);
    float substrate=.11+.16*hash(floor(p*13.))+.06*hash(floor(p*231.));
    float group=seed;
    float phase=length(f);
    float copper=0.;
    if(edge<0.){
        substrate+=.18+.28*step(edge,-.011)+.16*step(-.004,edge);
        copper=.53*exp(-abs(edge+.028)*177.)+.16*step(q.x,size*.42);
        substrate+=.21*step(q.x,size*.42)+.065*step(fract(f.y*146.),.5);
    }else {
        float lane=floor(q.y/pitch);
        group=hash(vec2(lane,seed));
        float jog=clamp(edge-.055-.09*seed,0.,.078);
        float route=q.y-jog;
        lane=floor(route/pitch);
        group=hash(vec2(lane,seed));
        float len=.08+.39*group;
        float d=abs((fract(route/pitch)-.5)*pitch);
        float pad=length(vec2(d,edge-len));
        if(route>0. && route<size && edge<len+.009) {
            copper=1.-smoothstep(.001,.002+w,d);
            copper=max(copper,1.-smoothstep(.005,.006+w,pad));
            if(edge<.021) substrate+=.53*step(d,.005);
            if(group>.68 && abs(edge-len*.72)<.028){
                float branch=abs(abs(edge-len*.72)-d);
                copper=max(copper,1.-smoothstep(.001,.002+w,branch));
            }
            phase=edge+.15*group;
        }else{
            vec2 pin=abs(fract(p*27.)-.5);
            substrate+=.25*step(max(pin.x,pin.y),.21);
        }
    }
    gl_FragColor=vec4(copper,phase,group,substrate);
}
