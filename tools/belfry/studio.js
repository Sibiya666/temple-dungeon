// Cycles inspection lighting and high frequency surface wear. These shaders
// belong to the authoring scene. The game's shader uses the room's stone maps.
const finishes={
    steel:[[.006,.009,.014,1],[.093,.138,.152,1],.78,.41],
    brass:[[.039,.014,.006,1],[.68,.31,.073,1],.87,.35],
    cloth:[[.018,.001,.004,1],[.21,.007,.008,1],0,.88],
    bone:[[.106,.054,.023,1],[.77,.622,.387,1],.07,.59],
    fire:[[.34,.011,.002,1],[1,.23,.015,1],.02,.37]
};
for(const name of Object.keys(finishes)){
    const mat=D.materials.get(name);
    mat.use_nodes=true;
    const tree=mat.node_tree;
    const surface=tree.nodes.get('Principled BSDF');
    const spec=finishes[name];
    surface.inputs.get('Metallic').default_value=spec[2];
    surface.inputs.get('Roughness').default_value=spec[3];
    function node(type,x,y){
        const n=tree.nodes.new(type);
        n.location=[x,y];
        return n;
    }
    function wire(a,output,b,input){
        tree.links.new(a.outputs.get(output),b.inputs.get(input));
    }
    const coords=node('ShaderNodeTexCoord',-1220,140);
    const wear=node('ShaderNodeTexNoise',-955,220);
    wear.inputs.get('Scale').default_value=11;
    wear.inputs.get('Detail').default_value=6;
    wear.inputs.get('Roughness').default_value=.67;
    wire(coords,'Object',wear,'Vector');
    const color=node('ShaderNodeValToRGB',-630,232);
    color.color_ramp.elements[0].position=.32;
    color.color_ramp.elements[0].color=spec[0];
    color.color_ramp.elements[1].position=.69;
    color.color_ramp.elements[1].color=spec[1];
    wire(wear,'Fac',color,'Fac');
    wire(color,'Color',surface,'Base Color');
    const grain=node('ShaderNodeTexNoise',-941,-184);
    grain.inputs.get('Scale').default_value=name==='cloth'?245:108;
    grain.inputs.get('Detail').default_value=3;
    wire(coords,'Object',grain,'Vector');
    const bump=node('ShaderNodeBump',-378,-145);
    bump.inputs.get('Strength').default_value=.31;
    bump.inputs.get('Distance').default_value=.005;
    wire(grain,'Fac',bump,'Height');
    wire(bump,'Normal',surface,'Normal');
}
const scene=C.scene;
scene.world.use_nodes=true;
scene.world.node_tree.nodes.get('Background').inputs.get('Color').default_value=[.012,.02,.031,1];
scene.cycles.samples=18;
scene.render.resolution_x=1024;
scene.render.resolution_y=1024;
scene.camera.data.ortho_scale=3.48;
scene.camera.rotation_euler=Vector([0,-.38,1.14]).sub(scene.camera.location).to_track_quat('-Z','Y').to_euler();
scene.frame_set(39);
await ba.session.save({path:params.out+'/warden-motion.blend'});
return {pose:scene.frame_current};
