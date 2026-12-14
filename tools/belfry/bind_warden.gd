extends SceneTree
# Dialoid / dialoid-rsi. Run from repo root with a pre-imported spike-3d project:
# godot --headless --path spike-3d --script "$PWD/tools/belfry/bind_warden.gd"
# Baku supplies the Warden geometry in scene rest coordinates. Only skin, rig and
# clips come from the local Mixamo-derived rogach.glb (see assets/LICENSES.md).
const FINISHES := {
	"steel": ["414953", .55, .57],
	"brass": ["be884b", .58, .53],
	"bone": ["d4b68a", .06, .69],
	"cloth": ["71252b", .02, .87],
	"fire": ["ffb030", .01, .49],
}

class Batch:
	var points := PackedVector3Array()
	var normals := PackedVector3Array()
	var joints := PackedInt32Array()
	var weights := PackedFloat32Array()
	var indices := PackedInt32Array()

var occupancy := {}
var noise := FastNoiseLite.new()

func _initialize():
	call_deferred("bake")

func abort_bake(message: String):
	push_error(message)
	quit(1)

func load_actor(path: String) -> Node3D:
	var doc := GLTFDocument.new()
	var state := GLTFState.new()
	if doc.append_from_file(path, state) != OK:
		return null
	var actor := doc.generate_scene(state)
	root.add_child(actor)
	return actor

func bone_for(skeleton: Skeleton3D, skin: Skin, bind: int) -> int:
	var bone := skeleton.find_bone(skin.get_bind_name(bind))
	return bone if bone >= 0 else skin.get_bind_bone(bind)

func bake():
	var folder := ProjectSettings.globalize_path("res://../assets/rogachi/")
	var stem := "bind-test/sample" if "--sample" in OS.get_cmdline_user_args() else "warden"
	var source := folder.path_join(stem + "-parts.json")
	var filename := folder.path_join(stem + ".glb")
	var parts = JSON.parse_string(FileAccess.get_file_as_string(source))
	if not parts is Array or parts.is_empty():
		abort_bake("Expected an array of parts in " + source)
		return
	var actor := load_actor(folder.path_join("rogach.glb"))
	if actor == null:
		abort_bake("Missing rogach.glb")
		return
	var sk: Skeleton3D = actor.find_child("Skeleton3D", true, false)
	var player: AnimationPlayer = actor.find_child("AnimationPlayer", true, false)
	var mesh: MeshInstance3D = actor.find_children("*","MeshInstance3D",true,false)[0]
	var bindings := {}
	for i in mesh.skin.get_bind_count():
		var bone := bone_for(sk,mesh.skin,i)
		bindings[sk.get_bone_name(bone).trim_prefix("mixamorig_")] = i
	var batches := {}
	for key in FINISHES:
		batches[key] = Batch.new()
	for part in parts:
		if not bindings.has(part.bone) or not batches.has(part.material):
			abort_bake("Unknown bone or finish: %s / %s" % [part.bone,part.material])
			return
		if not append_part(batches[part.material],part,bindings[part.bone]):
			abort_bake("Invalid mesh in %s / %s" % [part.bone,part.material])
			return
	var model := ArrayMesh.new()
	model.resource_name = "Warden"
	noise.seed = 6347
	noise.frequency = 14
	for key in batches:
		if batches[key].indices.is_empty():
			abort_bake("Missing Warden finish: " + key)
			return
		add_batch(model, batches[key], key, mesh.skin, sk)
	actor.name = "Warden"
	mesh.name = "BellKeeper"
	mesh.mesh = model
	mesh.material_override = null
	for s in model.get_surface_count():
		mesh.set_surface_override_material(s, null)
	var soles := contacts(mesh,sk)
	if soles.is_empty():
		abort_bake("No foot vertices")
		return
	# AssetLibrary raises the entire model to make its rest bounds start at
	# zero. Keep the animated sole at that same rest level before scaling.
	sk.reset_bone_poses()
	sk.force_update_all_bone_transforms()
	var floor_y := sole_height(sk,soles)
	for clip in player.get_animation_list():
		if clip != "hero_run":
			place_feet(sk,player,clip,soles,floor_y)
	player.stop()
	sk.reset_bone_poses()
	var doc := GLTFDocument.new()
	var state := GLTFState.new()
	if doc.append_from_scene(actor, state) != OK:
		abort_bake("Cannot export the rig")
		return
	var bytes := doc.generate_buffer(state)
	actor.free()
	if bytes.is_empty() or not verify(bytes):
		abort_bake("Invalid Warden export")
		return
	var output := FileAccess.open(filename, FileAccess.WRITE)
	if not output:
		abort_bake("Cannot write " + filename)
		return
	output.store_buffer(bytes)
	output.close()
	print("Saved ",filename," (",bytes.size()," bytes)")
	quit(0)

func voxel(point: Vector3) -> Vector3i:
	return Vector3i((point*32).floor())

func append_part(batch: Batch, part: Dictionary, joint: int) -> bool:
	var start := batch.points.size()
	for coordinates in part.vertices:
		var p := Vector3(coordinates[0], coordinates[1], coordinates[2])
		if not p.is_finite():
			return false
		batch.points.append(p)
		occupancy[voxel(p)] = true
		batch.normals.append(Vector3.ZERO)
		batch.joints.append_array(PackedInt32Array([joint,0,0,0]))
		batch.weights.append_array(PackedFloat32Array([1.,0.,0.,0.]))
	# Blender polygons are counter-clockwise; Godot renders clockwise triangles.
	# Compute angle-weighted normals before winding reversal, in world rest space.
	for face in part.faces:
		for index in face:
			if index < 0 or index >= part.vertices.size():
				return false
		for i in range(1,face.size()-1):
			var tri := [start+int(face[0]), start+int(face[i]), start+int(face[i+1])]
			var a := batch.points[tri[0]]
			var b := batch.points[tri[1]]
			var c := batch.points[tri[2]]
			var normal := (b-a).cross(c-a)
			if normal.length_squared() < 1e-18:
				continue
			normal = normal.normalized()
			for j in 3:
				var p := batch.points[tri[j]]
				var u := batch.points[tri[(j+1)%3]]-p
				var v := batch.points[tri[(j+2)%3]]-p
				batch.normals[tri[j]] += normal*u.angle_to(v)
			batch.indices.append_array(PackedInt32Array([tri[0],tri[2],tri[1]]))
	return true

# Local vertex occlusion, sampled in a hemisphere around each rest normal.
# It travels with the metalwork; no screen-space texture or runtime ray casts.
func tone(p: Vector3, n: Vector3) -> Color:
	var u := n.cross(Vector3.UP if absf(n.y) < .9 else Vector3.RIGHT).normalized()
	var v := n.cross(u)
	var shadow := 0.
	for ray in [n, n+u, n-u, n+v, n-v]:
		if occupancy.has(voxel(p+ray*.035)):
			shadow += .072
		elif occupancy.has(voxel(p+ray*.064)):
			shadow += .033
	var gain := clampf(.92+.20*noise.get_noise_3dv(p)-shadow,.45,1.)
	return Color(gain,gain,gain)

func add_batch(model: ArrayMesh, batch: Batch, key: String, skin: Skin, sk: Skeleton3D):
	var to_local: Array[Transform3D] = []
	for i in skin.get_bind_count():
		var bone := bone_for(sk,skin,i)
		to_local.append((sk.global_transform*sk.get_bone_global_rest(bone)*skin.get_bind_pose(i)).affine_inverse())
	var colors := PackedColorArray()
	var uv := PackedVector2Array()
	var uv2 := PackedVector2Array()
	for i in batch.points.size():
		var local := to_local[batch.joints[4*i]]
		var p := batch.points[i]
		var n := batch.normals[i].normalized()
		if n.is_zero_approx():
			n = Vector3.UP
		colors.append(tone(p,n))
		# The two projections stay anchored in the bind pose, even for rigid pieces
		# rotating with the wrist. Offset into positive UV space for GLB compression.
		uv.append(Vector2(p.x+1,p.y))
		uv2.append(Vector2(p.z+1,p.y))
		batch.points[i] = local*p
		batch.normals[i] = (local.basis.inverse().transposed()*n).normalized()
	var arrays := []
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX] = batch.points
	arrays[Mesh.ARRAY_NORMAL] = batch.normals
	arrays[Mesh.ARRAY_COLOR] = colors
	arrays[Mesh.ARRAY_TEX_UV] = uv
	arrays[Mesh.ARRAY_TEX_UV2] = uv2
	arrays[Mesh.ARRAY_BONES] = batch.joints
	arrays[Mesh.ARRAY_WEIGHTS] = batch.weights
	arrays[Mesh.ARRAY_INDEX] = batch.indices
	model.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
	var mat := StandardMaterial3D.new()
	mat.resource_name = key
	mat.vertex_color_use_as_albedo = true
	mat.albedo_color = Color(FINISHES[key][0])
	mat.metallic = FINISHES[key][1]
	mat.roughness = FINISHES[key][2]
	if key == "cloth":
		mat.cull_mode = BaseMaterial3D.CULL_DISABLED
	if key == "fire":
		mat.emission_enabled = true
		mat.emission = Color("ff3905")
		mat.emission_energy_multiplier = 3.2
	model.surface_set_material(model.get_surface_count()-1,mat)

func contacts(mesh: MeshInstance3D, sk: Skeleton3D) -> Dictionary:
	var groups := {}
	for surface in mesh.mesh.get_surface_count():
		var arrays := mesh.mesh.surface_get_arrays(surface)
		var points: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
		var joints: PackedInt32Array = arrays[Mesh.ARRAY_BONES]
		for i in points.size():
			var joint := joints[i*4]
			var bone := bone_for(sk,mesh.skin,joint)
			var label := sk.get_bone_name(bone)
			if not ("Foot" in label or "Toe" in label):
				continue
			if not groups.has(bone):
				groups[bone] = []
			groups[bone].append(mesh.skin.get_bind_pose(joint)*points[i])
	return groups

func sole_height(sk: Skeleton3D, feet: Dictionary) -> float:
	var low := INF
	for bone in feet:
		var pose := sk.global_transform * sk.get_bone_global_pose(bone)
		for p in feet[bone]:
			low = minf(low,(pose*p).y)
	return low

func place_feet(sk: Skeleton3D, player: AnimationPlayer, clip: StringName, feet: Dictionary, floor_y: float):
	var anim := player.get_animation(clip)
	var up := sk.global_basis.inverse()*Vector3.UP
	player.play(clip)
	for t in anim.get_track_count():
		if anim.track_get_type(t) != Animation.TYPE_POSITION_3D or not str(anim.track_get_path(t)).ends_with(":mixamorig_Hips"):
			continue
		for k in anim.track_get_key_count(t):
			player.seek(anim.track_get_key_time(t,k),true)
			sk.force_update_all_bone_transforms()
			var y := sole_height(sk,feet)
			var pelvis: Vector3 = anim.track_get_key_value(t,k)
			anim.track_set_key_value(t,k,pelvis-up*(y-floor_y))

func verify(bytes: PackedByteArray) -> bool:
	var doc := GLTFDocument.new()
	var state := GLTFState.new()
	if doc.append_from_buffer(bytes,"",state) != OK or not state.images.is_empty():
		return false
	var actor := doc.generate_scene(state)
	root.add_child(actor)
	var sk: Skeleton3D = actor.find_child("Skeleton3D", true, false)
	var player: AnimationPlayer = actor.find_child("AnimationPlayer", true, false)
	var meshes := actor.find_children("*","MeshInstance3D",true,false)
	if meshes.size() != 1 or sk.get_bone_count() != 65 or player.get_animation_list().size() != 10:
		actor.free()
		return false
	var mesh: MeshInstance3D = meshes[0]
	var foot := contacts(mesh,sk)
	var triangles := 0
	var bounds := AABB()
	var first := true
	var finishes := []
	for s in mesh.mesh.get_surface_count():
		var data := mesh.mesh.surface_get_arrays(s)
		var mat: StandardMaterial3D = mesh.get_active_material(s)
		finishes.append(mat.resource_name)
		triangles += data[Mesh.ARRAY_INDEX].size()/3
		for i in data[Mesh.ARRAY_VERTEX].size():
			var joint: int = data[Mesh.ARRAY_BONES][4*i]
			var bone := bone_for(sk,mesh.skin,joint)
			var local := sk.global_transform*sk.get_bone_global_rest(bone)*mesh.skin.get_bind_pose(joint)
			var point: Vector3 = local*data[Mesh.ARRAY_VERTEX][i]
			bounds = AABB(point,Vector3.ZERO) if first else bounds.expand(point)
			first = false
	print("Warden: 65 bones, 10 clips, ",triangles," triangles, rest ",bounds," materials ",finishes)
	var peak := 0.
	for id in ["zombie_idle","zombie_walk","zombie_attack","hit_react","hero_cast"]:
		player.play(id)
		for j in 48:
			player.seek(player.get_animation(id).length*j/48.,true)
			sk.force_update_all_bone_transforms()
			peak = maxf(peak,absf(sole_height(sk,foot)-bounds.position.y))
	print("Max sole error over 240 samples, rest metres: ",peak)
	actor.free()
	return finishes == FINISHES.keys() and peak < .03
