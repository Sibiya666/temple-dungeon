// Run after warden.js. Preserve the editable rest scene, and give the motion
// study a separate file. Keys come from the same clips that drive combat.
const clips=JSON.parse(fs.read('warden-poses.json'));
const scene=C.scene;
const drivers={};
function link(name, data) {
    const obj=D.objects.new(name,data);
    scene.collection.objects.link(obj);
    return obj;
}
for(const p of JSON.parse(fs.read('warden-parts.json'))){
    const ob=D.objects.get(p.bone+'_'+p.material);
    if(!drivers[p.bone]){
        const pivot=link('Pivot_'+p.bone,null);
        pivot.empty_display_size=.05;
        pivot.rotation_mode='QUATERNION';
        drivers[p.bone]=pivot;
    }
    ob.parent=drivers[p.bone];
    for(const face of ob.data.polygons) face.use_smooth=true;
}
scene.render.fps=40;
const sections=[];
let first=1;
for(const name of ['zombie_idle','zombie_walk','zombie_attack','hero_cast','hit_react','belfry_fall']){
    const clip=clips[name];
    const duration=clip.Hips.length-1;
    const stretch=name==='zombie_attack'?1.5:name==='hero_cast'?1.45/.70:1;
    sections.push([name,first]);
    scene.timeline_markers.new(name,{frame:first});
    for(const joint of Object.keys(drivers)){
        const obj=drivers[joint];
        let last=null;
        for(let i=0;i<=duration;i++){
            const row=clip[joint][i];
            const frame=first+Math.round(i*stretch);
            let q=row.slice(3);
            if(last && q[0]*last[0]+q[1]*last[1]+q[2]*last[2]+q[3]*last[3]<0)
                q=q.map(v=>-v);
            last=q;
            obj.location=row.slice(0,3);
            obj.rotation_quaternion=q;
            obj.keyframe_insert('location',{frame:frame});
            obj.keyframe_insert('rotation_quaternion',{frame:frame});
        }
    }
    first+=Math.round(duration*stretch)+1;
}
scene.frame_end=first-1;
scene.frame_set(39);
const cam=link('Portrait',D.cameras.new('Portrait'));
cam.location=[3.5,-6,3.55];
cam.data.type='ORTHO';
cam.data.ortho_scale=3.12;
cam.rotation_euler=Vector([0,-.08,1.18]).sub(cam.location).to_track_quat('-Z','Y').to_euler();
scene.camera=cam;
scene.world=D.worlds.new('Slate');
scene.world.color=[.009,.013,.024];
function light(name,position,tint,power,size){
    const data=D.lights.new(name,'AREA');
    const obj=link(name,data);
    obj.location=position;
    obj.rotation_euler=Vector([0,0,1.2]).sub(obj.location).to_track_quat('-Z','Y').to_euler();
    data.energy=power;
    data.color=tint;
    data.shape='DISK';
    data.size=size;
}
light('Skylight',[-3,-3,5],[.68,.82,1],450,3);
light('Embers',[3,-1.7,1.4],[1,.49,.21],150,2);
light('Rim',[1,2.4,4],[.53,.81,1],740,2);
const furnace=D.materials.get('fire');
furnace.use_nodes=true;
const principal=furnace.node_tree.nodes.get('Principled BSDF');
principal.inputs.get('Emission Color').default_value=[1,.085,.003,1];
principal.inputs.get('Emission Strength').default_value=4.5;
scene.render.engine='CYCLES';
scene.cycles.samples=6;
scene.cycles.device='CPU';
scene.render.resolution_x=850;
scene.render.resolution_y=850;
await ba.session.save({path:params.out+'/warden-motion.blend'});
return {sections,frames:scene.frame_end};
