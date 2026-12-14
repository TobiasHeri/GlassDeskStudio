
void main(){
    vec4 data=texture2D(noiseMap,gl_TexCoord[0].xy);
    if(data.r==0.){finish(sky.rgb+data.w*vec3(.114,.125,.16));return;}
    float x=data.y;
    float phase=fract(x*1.42+t*(.15+.38*data.z)+data.z*6.);
    float pulse=exp(-abs(phase-.5)*32.)*step(data.z,a.x+.38*c.z+pointer.w);
    float wave=pow(max(0.,cos(length(point())*9.-t*.82)),36.);
    float energy=.08+.18*c.w+pulse*(1.65+c.x)+wave*.37;
    vec3 board=sky.rgb+data.w*vec3(.114,.125,.16);
    finish(board+data.r*(light.rgb*.36+shade.rgb*energy));
}
