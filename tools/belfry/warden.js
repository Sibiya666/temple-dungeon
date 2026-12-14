// The Keeper of the Toll. Author in metres, Y up, looking along +Z.
// Each disconnected casting follows one joint. Loft frames are right-handed.
const tau = Math.PI*2;
const parts = [];
let bone = 'Hips';
const add = (a,b) => [a[0]+b[0], a[1]+b[1], a[2]+b[2]];
const mul = (a,s) => [a[0]*s,a[1]*s,a[2]*s];
const sub = (a,b) => add(a,mul(b,-1));
const unit = a => mul(a,1/Math.sqrt(a[0]*a[0]+a[1]*a[1]+a[2]*a[2]));
const cross = (a,b) => [a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
const brass='brass', iron='steel', boneWhite='bone', silk='cloth', ember='fire';

function group(material) {
    for (const p of parts) if (p.bone===bone && p.material===material) return p;
    const g = {bone,material,vertices:[],faces:[]};
    parts.push(g);
    return g;
}

// Consecutive contour rings form a closed shell, with optional fluting.
function loft(material, rings, sides, flutes=0, amplitude=0) {
    const g=group(material);
    const start=g.vertices.length;
    let u;
    for(let i=0;i<rings.length;i++) {
        const c = rings[i][0];
        const w = unit(sub(rings[Math.min(i+1,rings.length-1)][0],rings[Math.max(i-1,0)][0]));
        if(i===0) u=Math.abs(w[0])<.9 ? [1,0,0] : [0,1,0];
        const v=unit(cross(w,u));
        u=cross(v,w);
        for(let j=0;j<sides;j++){
            const t=tau*j/sides;
            const r=1+amplitude*Math.cos(t*flutes);
            const x=r*Math.cos(t)*rings[i][1];
            const y=r*Math.sin(t)*(rings[i][2] || rings[i][1]);
            g.vertices.push(add(c,add(mul(u,x),mul(v,y))));
            const k=start+i*sides+j;
            const next=start+i*sides+(j+1)%sides;
            if(i>0) g.faces.push([k-sides,next-sides,next,k]);
        }
    }
    const end=start+(rings.length-1)*sides;
    for(let j=1;j<sides-1;j++){
        g.faces.push([start,start+j+1,start+j]);
        g.faces.push([end,end+j,end+j+1]);
    }
}
function turn(m,x,z,profile,n=16,f=0,k=0){
    loft(m,profile.map(p=>[[x,p[0],z],p[1],p[2]]),n,f,k);
}
function tube(m,a,b,r,s,n=9) { loft(m,[[a,r],[b,s||r]],n); }
function gem(m,c,x,y,z,n=10){
    turn(m,c[0],c[2],[[c[1]-y,.08*x,.08*z],[c[1]-.5*y,.84*x,.84*z],
        [c[1]+.3*y,x,z],[c[1]+y,.09*x,.09*z]],n);
}
function arc(m,p,q,r,d,e,n=6){
    const path=[];
    for(let i=0;i<=n;i++){
        const t=i/n;
        path.push([add(add(mul(p,(1-t)*(1-t)),mul(q,2*t*(1-t))),mul(r,t*t)),d+(e-d)*t]);
    }
    loft(m,path,7);
}
function band(m,x,y,z,r,h,d) {
    turn(m,x,z,[[y-h,r*.93,d*.93],[y-h*.56,r,d],[y+h*.56,r,d],[y+h,r*.93,d*.93]],20);
}

// A pleated, split cassock beneath the bronze waist.
turn(iron,0,0,[[.88,.21,.17],[1.04,.27,.19],[1.2,.19,.16]],16);
band(brass,0,1.08,0,.303,.065,.222);
band(iron,0,1.08,0,.307,.034,.23);
gem(brass,[0,1.07,.251],.098,.114,.046);
gem(ember,[0,1.08,.283],.038,.067,.017);
for(let s of [-1,1]){
    arc(brass,[.014*s,1.068,.26],[.18*s,.75,.429],[.296*s,.869,.226],.011,.013);
    for(let j=0;j<7;j++){
        const x=s*(.038+j*.035);
        gem(brass,[x,.871+.17*Math.pow((j-5)/5,2),.283-.033*j/6],
            .014,.03,.016,6);
    }
}
for(let s of [-1,1]){
    for(let j=0;j<5;j++){
        const a=.31+j*.63;
        const x=s*Math.sin(a),z=Math.cos(a);
        const h=.55+.19*Math.sin(a)+.045*(j%2);
        loft(silk,[[[x*.38,h,z*.32],.114,.061],[[x*.375,.82,z*.29],.121,.076],
            [[x*.24,1.05,z*.16],.086,.072]],10,5,.11);
        tube(brass,[x*.38,h,z*.32],[x*.38,h+.028,z*.32],.114,.11,8);
    }
}
bone='Spine';
turn(iron,0,.01,[[1.04,.214,.17],[1.25,.236,.19],[1.37,.265,.203]],16);
for(let i=0;i<3;i++) band(brass,0,1.155+i*.064,.01,.238+i*.009,.019,.19+i*.01);
bone='Spine1';
turn(iron,0,0,[[1.23,.24,.195],[1.42,.346,.221],[1.53,.32,.225]],18);
bone='Spine2';
turn(iron,0,-.035,[[1.35,.27,.175],[1.55,.424,.24],[1.67,.33,.198],[1.715,.194,.151]],20,10,.05);
band(brass,0,1.67,0,.356,.037,.24);
gem(ember,[0,1.478,.209],.127,.193,.085,14);
for(let s of [-1,1]){
    for(let i=0;i<4;i++){
        const y=1.285+i*.083;
        arc(brass,[s*.034,y,.26],[s*.175,y+.104,.33],[s*(.28+i*.025),y+.096,.02],.026,.041);
    }
    arc(iron,[s*.018,1.312,.29],[s*.143,1.504,.314],[s*.07,1.655,.22],.017,.026);
    // Long, tapering shoulder towers with ribbed domes and open bronze crowns.
    const x=.391*s;
    turn(iron,x,-.041,[[1.364,.165],[1.454,.262],[1.54,.244],[1.697,.195],[1.76,.112],[1.785,.045]],24,8,.083);
    for(let i=0;i<3;i++){
        band(brass,x,1.425+i*.075,-.041,.272-i*.014,.024,.268-i*.014);
    }
    for(let i=0;i<8;i++){
        const dx=Math.cos(i*tau/8), dz=Math.sin(i*tau/8);
        arc(brass,[x+.245*dx,1.57,-.041+.245*dz],[x+.178*dx,1.77,-.041+.178*dz],
            [x+.05*dx,1.805,-.041+.05*dz],.017,.009,4);
        gem(boneWhite,[x+.26*dx,1.49,-.041+.26*dz],.023,.033,.024,6);
    }
    // Ivory scrolls flare backwards, outside the shoulders.
    arc(boneWhite,[x,1.74,-.08],[s*.81,1.86,-.25],[s*.695,2.185,-.197],.093,.004,10);
    arc(brass,[x,1.753,-.078],[s*.626,1.825,-.159],[s*.643,1.921,-.182],.104,.059,5);
    arc(iron,[x,1.625,-.165],[s*.43,1.91,-.529],[s*.31,2.164,-.418],.079,.004);
}

// The mask is suspended inside a flared cathedral bell, with a bright slit
// between its paired faceplates and a ribbed crown.
bone='Neck';
turn(silk,0,.053,[[1.605,.205],[1.73,.218],[1.84,.113]],16);
bone='Head';
turn(iron,0,.13,[[1.68,.22,.187],[1.72,.229,.189],[1.85,.161,.164],
    [2.019,.156,.143],[2.114,.113,.11],[2.168,.041,.046]],24,12,.052);
band(brass,0,1.714,.13,.238,.024,.195);
band(brass,0,1.967,.13,.177,.026,.172);
gem(ember,[0,1.871,.296],.091,.191,.043,12);
for(let s of [-1,1]){
    arc(brass,[.014*s,1.674,.361],[.185*s,1.802,.32],[.125*s,1.975,.238],.023,.046);
    loft(boneWhite,[[[s*.028,1.704,.321],.021,.031],[[s*.063,1.846,.313],.052,.051],
        [[s*.131,1.972,.238],.058,.061]],8);
    arc(brass,[0,1.908,.351],[s*.085,1.986,.35],[s*.205,2.025,.168],.029,.017);
    arc(ember,[s*.027,1.889,.359],[s*.069,1.931,.37],[s*.105,1.945,.332],.013,.008);
}
for(let j=0;j<10;j++){
    const t=j*tau/10;
    const dx=Math.sin(t),dz=Math.cos(t);
    arc(brass,[.165*dx,1.974,.13+.16*dz],[.174*dx,2.101,.13+.165*dz],
        [.193*dx,2.192+.061*Math.cos(t*2),.13+.18*dz],.034,.003);
    gem(ember,[.159*dx,2.039,.13+.15*dz],.012,.05,.012,6);
}
gem(brass,[0,2.034,.304],.043,.093,.027);
gem(ember,[0,2.03,.333],.021,.047,.014);
for(let s of [-1,1]){
    const side=s===1?'Left':'Right';
    bone=side+'UpLeg';
    tube(iron,[s*.144,1.057,.011],[s*.216,.628,.115],.144,.125,12);
    bone=side+'Leg';
    loft(iron,[[[s*.214,.648,.112],.145],[[s*.214,.521,.076],.161],
        [[s*.214,.269,-.058],.102],[[s*.214,.197,-.049],.126]],12,6,.053);
    gem(brass,[s*.22,.612,.244],.107,.143,.066);
    gem(iron,[s*.22,.595,.292],.063,.093,.051);
    band(brass,s*.214,.296,-.036,.138,.027,.137);
    bone=side+'Foot';
    turn(iron,s*.233,.047,[[.016,.112,.188],[.103,.125,.186],[.167,.096,.155],
        [.269,.089,.092]],12);
    band(brass,s*.233,.061,.059,.13,.017,.19);
    for(let k=0;k<3;k++){
        const d=(k-1)*.059;
        arc(iron,[s*.233+d,.149,.113],[s*.233+d,.132,.276],[s*.233+d,.036,.284],.043,.008,4);
    }
    bone=side+'Arm';
    gem(silk,[s*.311,1.448,-.049],.165,.169,.168);
    tube(iron,[s*.31,1.488,-.056],[s*.471,1.236,-.09],.162,.125,12);
    tube(brass,[s*.424,1.32,-.085],[s*.459,1.27,-.089],.163,.165,14);
    bone=side+'ForeArm';
    const elbow=[s*.465,1.26,-.09],wrist=[s*.619,1.009,.068];
    const along=t=>add(elbow,mul(sub(wrist,elbow),t));
    gem(iron,elbow,.151,.166,.152);
    for(let j=0;j<6;j++){
        const a=tau*j/6;
        const axis=unit(sub(wrist,elbow)), u=unit(cross(axis,[0,0,1])), v=cross(axis,u);
        const radial=add(mul(u,Math.cos(a)),mul(v,Math.sin(a)));
        arc(brass,add(along(.24),mul(radial,.214)),add(along(.56),mul(radial,.222)),
            add(along(.86),mul(radial,.152)),.013,.009,4);
    }
    loft(iron,[[along(.11),.152],[along(.24),.214],[along(.77),.162],[along(1.05),.128]],16,8,.083);
    for(let i=0;i<3;i++) {
        const t=.21+.31*i;
        const r=.229-.023*i;
        tube(brass,along(t),along(t+.089),r,r-.007,16);
    }
    bone=side+'Hand';
    gem(iron,[s*.64,.941,.137],.153,.17,.159,12);
    for(let j=0;j<4;j++){
        const x=s*(.535+j*.069);
        const y=.819+.017*Math.abs(j-1);
        gem(brass,[x,.927,.246],.041,.051,.056,7);
        loft(iron,[[[x,.932,.24],.042],[[x,y,.226],.044],[[x,y-.034,.114],.031]],8);
    }
    gem(brass,[s*.51,.906,.098],.056,.111,.063,8);
}

// Bake the joint groups as editable, separate objects in the Baku Blender scene.
// The game reads the final Blender coordinates, transformed back to Y-up.
await ba.session.reset({width:1024,height:1024,fps:30});
const palette = {
    brass:[.61,.326,.089,1], steel:[.05,.094,.116,1], cloth:[.22,.012,.02,1],
    bone:[.7,.565,.35,1], fire:[1,.11,.016,1]
};
for (const name of Object.keys(palette)) {
    const mat=D.materials.new(name);
    mat.diffuse_color=palette[name];
    mat.metallic=name==='steel'||name==='brass' ? .61 : .03;
    mat.roughness=name==='cloth' ? .86 : .43;
}
let count=0;
for(const p of parts){
    const name=p.bone+'_'+p.material;
    const mesh=D.meshes.new(name);
    mesh.from_pydata(p.vertices.map(v=>[v[0],-v[2],v[1]]),[],p.faces);
    mesh.update();
    mesh.materials.append(D.materials.get(p.material));
    const obj=D.objects.new(name,mesh);
    C.scene.collection.objects.link(obj);
    const data=new Float32Array(p.vertices.length*3);
    mesh.vertices.foreach_get('co', data);
    for(let i=0;i<p.vertices.length;i++)
        p.vertices[i]=[data[i*3], data[i*3+2], -data[i*3+1]];
    count+=p.vertices.length;
}
const path=params.out+'/warden.blend';
await ba.session.save({path:path});
fs.write('warden-parts.json',JSON.stringify(parts));
return {objects:parts.length,vertices:count,path:path};
