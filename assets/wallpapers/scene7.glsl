
// Everything uses the same 2.4:1 art space, including the level of the rails.
float petals(vec2 p,float layer) {
    float d=0.;
    for(int i=0;i<3;i++){
        float k=layer*3.+float(i);
        vec2 g=p*(7.5-k*.62)+vec2(-b.y+k*6.3,t*(.26+.08*k));
        g.x+=.34*sin(g.y+1.5*k+t*.36);
        vec2 cell=floor(g);
        float n=hash(cell+4.*k);
        if(n>a.z*.65)continue;
        vec2 q=fract(g)-.5+vec2(n-.5,hash(cell)-.5)*.6;
        if(dot(q,q)>.00641)continue;
        float angle=t*(1.5+n)+23.*n;
        q=mat2(cos(angle),sin(angle),-sin(angle),cos(angle))*q;
        q.y*=1.45+1.3*abs(sin(t+36.*n));
        float size=.031+.049*n;
        d+=(1.-smoothstep(size*.56,size,length(q)));
    }
    return min(d,1.);
}
vec3 train(vec2 p,vec3 bg,float night){
    if(p.y<.328 || p.y>.410)return bg;
    float gap=a.y;
    float cycle=b.w;
    float progress=b.z-hash(vec2(cycle,0.))*max(0.,gap-16.);
    float x=progress*.29-p.x-.07;
    if(mod(cycle,2.)>.5)x+=2.*p.x-2.4;
    if(c.y<0.){
        float leg=clamp(b.z/max(.01,a.y),0.,1.);
        float front=mix(4.61,-3.41,leg);
        x=mod(cycle,2.)<.5?p.x-front:2.4-front-p.x;
    }
    float y=p.y-.328;
    if(x<0.||x>.96||y<0.||y>.082)return bg;
    float u=mod(x,.24);
    vec3 body=vec3(.98,.92,.81);
    if(y<.012){
        if(abs(abs(u-.12)-.074)<.023)return vec3(.075,.087,.115);
        if(y>.005&&abs(u-.12)<.045)return vec3(.11,.14,.19);
        return bg;
    }
    if(y>.068){
        if(y<.076&&abs(u-.12)<.06) return vec3(.44,.48,.56);
        return bg;
    }
    if(u<.004||u>.237)return y<.051?vec3(.105,.14,.19):bg;
    if(y>.063) body=vec3(.41,.47,.52);
    if(y<.026)body=vec3(.15,.4,.59);
    if(y<.016)body*=.56;
    float door=abs(abs(u-.12)-.067);
    if(door<.017 && y<.059)body*=.78;
    if(door<.0017 || abs(door-.017)<.0013)body*=.64;
    if(y>.033&&y<.055&&fract(u*37.5)>.116){
        body=mix(vec3(.085,.18,.26)+.16*smoothstep(.035,.055,y),vec3(1.,.72,.34),night);
        if(fract(u*66.+floor(x/.24))<.32 && y<.046)body*=.56;
    }
    if(x<.01&&y<.031)return vec3(1.,.87,.61);
    return body;
}
vec3 landscape(vec2 st){
    if(c.y>=0.)return texture2D(noiseMap,st).rgb;
    // The centre has open sky. Only the outer boundaries carry framing branches.
    float u=st.x+1.;
    float seam=clamp(floor(u+.5),1.,2.);
    float y=clamp(st.y,.002,.998);
    float x=u-seam;
    float scale=min(1.,view.z/view.w/7.2);
    float a0=seam<1.5?0.:.5;
    float a1=seam>1.5?1.:.5;
    float feather=.019+.088*(1.-smoothstep(.14,.32,y));
    float bend=feather*(1.-smoothstep(0.,.26,abs(x)));
    float left=a0+(clamp(1.-bend+x,0.,1.)-a0)*scale;
    float right=a1+(clamp(bend+x,0.,1.)-a1)*scale;
    vec3 l=texture2D(noiseMap,vec2(left,(seam-1.+y)/3.)).rgb;
    vec3 r=texture2D(noiseMap,vec2(right,(seam+y)/3.)).rgb;
    return mix(l,r,smoothstep(-feather,feather,x));
}
void main(){
    float ar=view.z/view.w;
    vec2 p=point()*min(1.,2.4/ar)*.978+vec2(1.2,.5)+pointer.xy*.016;
    if(c.y<0.)p=(uv()-.5)*vec2(6.8,.982)+vec2(1.2,.5);
    float daylight=cos((b.x-13.)*.261799);
    float dusk=a.w>2.5?1.-smoothstep(.04,.41,abs(daylight)):step(.5,a.w)*(1.-step(1.5,a.w));
    float night=a.w>2.5?1.-smoothstep(-.45,.03,daylight):step(1.5,a.w);
    vec2 st=vec2(p.x/2.4,1.-p.y);
    float river=1.-smoothstep(.16,.26,p.y);
    float breeze=a.x*sin(t*1.4+p.x*5.+p.y*11.);
    st.x+=.0024*breeze*(smoothstep(.76,.99,p.y)+1.-smoothstep(0.,.11,p.y));
    st.y+=river*.002*sin(st.x*129.+t*1.4+st.y*140.);
    vec3 col=landscape(st);
    vec2 cloud=vec2(p.x-t*.008,p.y);
    float tuft=sin(cloud.x*13.+sin(cloud.x*29.))*.009;
    col+=.045*(.5+.5*sin(cloud.x*11.))*exp(-abs(cloud.y-.85-tuft-.02*sin(cloud.x*4.))*140.)*smoothstep(.12,.34,col.b-col.r);
    col+=river*.095*pow(max(0.,sin(105.*p.x+sin(220.*p.y+t)*3.)),8.);
    col=train(p,col,night);
    vec3 gold=pow(col,vec3(1.,1.29,1.43))*vec3(1.18,.79,.73)+vec3(.22,.052,.03)*smoothstep(.37,.72,p.y);
    col=mix(col,gold,dusk);
    if(night>0.) {
    // Keep the pink petals distinct from warm windows and lanterns.
    float blossom=smoothstep(.04,.27,col.r-col.g)*smoothstep(-.14,.05,col.b-col.g);
    float skyMask=smoothstep(.02,.19,col.b-col.r)*smoothstep(.64,.82,p.y);
    vec3 after=col*vec3(.20,.19,.38)+vec3(.012,.004,.033);
    after+=blossom*vec3(.45,.11,.20);
    float lantern=smoothstep(.16,.42,col.r-col.b)*smoothstep(.56,.94,col.r);
    after+=vec3(.77,.42,.105)*lantern*smoothstep(.31,.36,p.y)*(1.-smoothstep(.48,.58,p.y));
    vec2 stars=p*85.;
    after+=step(.987,hash(floor(stars)))*exp(-55.*dot(fract(stars)-.5,fract(stars)-.5))*skyMask;
    vec2 lunar=p-vec2(1.29,.805);
    float d=length(lunar);
    after+=vec3(.39,.34,.52)*(exp(-d*8.)*.65+exp(-d*26.)*.58)*skyMask;
    after=mix(after,vec3(1.,.94,.88)-.08*smoothstep(.015,.049,d),1.-smoothstep(.048,.050,d));
    float wave=sin(p.y*458.+t*1.4)+.5*sin(77.*p.x+184.*p.y-t);
    after+=river*vec3(.44,.35,.52)*exp(-abs(lunar.x+.048*wave)*9.)*smoothstep(.44,1.48,wave);
    col=mix(col,after,night);
    }
    float flower=petals(p,0.);
    if(position.w>0.) flower+=petals(p+pointer.xy*.04,1.);
    finish(mix(col,vec3(1.,.72,.81)*(1.-night*.43),min(flower,1.)));
}
