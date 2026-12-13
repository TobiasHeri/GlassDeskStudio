
// Local wet lens. Each lane has a different clock; a narrow film trails the bead.
float pane(vec2 p,float speed){
    float lane=floor(p.x);
    float r=hash(vec2(lane,41.));
    p.y+=t*speed*(.25+a.z*1.8)*(.32+.72*r);
    vec2 grid=vec2(p.x,p.y*.22+13.*r);
    float seed=hash(floor(grid));
    vec2 d=fract(grid)-.5;
    d.x+=.12*sin(p.y*2.+14.*seed)+.4*(r-.5);
    d.y*=4.54;
    float radius=.081+.158*seed;
    float body=max(0.,1.-dot(d,d)/(radius*radius));
    float tail=.14*exp(-abs(d.x)*47.)*smoothstep(0.,.17,d.y)*(1.-smoothstep(.18,1.96,d.y));
    return (body+tail)*smoothstep(0.,.16,a.x*1.24-seed);
}
void main(){
    vec2 p=point()*(21.-14.*a.y);
    vec2 dust=p*1.78;
    float id=hash(floor(dust));
    vec2 delta=fract(dust)-.5+.43*vec2(id-.5,hash(floor(dust)+17.)-.5);
    float bead=max(0.,1.-dot(delta,delta)*51.)*smoothstep(0.,.23,a.x-id);
    float height=pane(p,1.8)+.22*bead;
    if(a.x>.34)height+=pane(p*1.56+28.,2.7)*smoothstep(.34,.74,a.x);
    vec2 n=vec2(dFdx(height),dFdy(height))*view.w*.0028;
    vec2 lens=gl_TexCoord[0].xy+n*a.w*.106*b.zw;
    vec3 col=texture2D(noiseMap,lens).rgb;
    if(b.x>.001){
        vec2 s=b.x*.007*b.zw*(1.-smoothstep(.02,.45,height));
        col=(col+texture2D(noiseMap,lens+s).rgb+texture2D(noiseMap,lens-s).rgb+
            texture2D(noiseMap,lens+vec2(-s.x,s.y)).rgb+texture2D(noiseMap,lens+vec2(s.x,-s.y)).rgb)*.2;
    }
    col*=1.-.16*height;
    col+=vec3(.79,.9,1.)*min(.26,max(0.,dot(n,vec2(.73,-.88)))*1.44+.054*height);
    if(b.y>.5)col+=vec3(.07,.08,.11)*pow(max(0.,cos(.244*t+2.)),120.);
    gl_FragColor=vec4(col,1.);
}
