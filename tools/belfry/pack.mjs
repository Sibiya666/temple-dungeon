// Run from the repository root after --selftest --belfry-models with
// DIALOID_BELFRY_TRACKS set to the absolute path of assets/rogachi/tracks.
// Rebuild the BIN chunk from an allowlist. Do not retain orphaned source clips.
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import assert from 'node:assert/strict';

mkdirSync('assets/belfry', { recursive: true });
for (const id of ['rogach', 'shaman', 'warden']) {
    const source = readFileSync('assets/rogachi/' + id + '.glb');
    const tracks = JSON.parse(readFileSync('assets/rogachi/tracks/' + id + '.json', 'utf8'));
    assert.deepEqual(Object.keys(tracks).sort(), ['belfry_fall','hero_cast','hit_react','zombie_attack','zombie_idle','zombie_walk']);
    const end = 20 + source.readUInt32LE(12);
    const gltf = JSON.parse(source.toString('utf8', 20, end));
    const bin = source.subarray(end + 8);
    const oldViews = gltf.bufferViews, oldAccessors = gltf.accessors;
    const views = gltf.bufferViews = [], accessors = gltf.accessors = [];
    const chunks = [];
    let length = 0;
    function append(bytes, metadata = {}) {
        const index = views.push({ ...metadata, buffer: 0, byteLength: bytes.length, byteOffset: length }) - 1;
        const padding = (4 - bytes.length % 4) % 4;
        chunks.push(bytes, Buffer.alloc(padding));
        length += bytes.length + padding;
        return index;
    }
    function copyView(index) {
        const view = oldViews[index];
        assert.equal(view.buffer, 0);
        const offset = view.byteOffset ?? 0;
        return append(bin.subarray(offset, offset + view.byteLength), view);
    }
    function copyAccessor(index) {
        const a = oldAccessors[index];
        assert(!a.sparse);
        return accessors.push({ ...a, bufferView: copyView(a.bufferView) }) - 1;
    }
    for (const skin of gltf.skins) skin.inverseBindMatrices = copyAccessor(skin.inverseBindMatrices);
    for (const mesh of gltf.meshes) for (const p of mesh.primitives) {
        assert(!p.targets);
        p.indices = copyAccessor(p.indices);
        for (const key of Object.keys(p.attributes)) p.attributes[key] = copyAccessor(p.attributes[key]);
    }
    for (const image of gltf.images ?? []) image.bufferView = copyView(image.bufferView);
    function floats(values, type, count, limits = {}) {
        assert(values.every(Number.isFinite));
        const bufferView = append(Buffer.from(Float32Array.from(values).buffer));
        return accessors.push({ bufferView, componentType: 5126, count, type, ...limits }) - 1;
    }
    gltf.animations = Object.entries(tracks).map(([name, list]) => {
        const channels = [], samplers = [];
        const times = list[0].times;
        const input = floats(times, 'SCALAR', times.length, { min: [0], max: [times.at(-1)] });
        for (const { bone, path, values, times: keys } of list) {
            assert.deepEqual(keys, times);
            const node = gltf.nodes.findIndex(n => n.name === bone);
            assert(node >= 0, bone);
            const dim = path === 'rotation' ? 4 : 3;
            assert.equal(values.length, times.length * dim);
            const output = floats(values, 'VEC' + dim, times.length);
            const sampler = samplers.push({ input, output, interpolation: 'LINEAR' }) - 1;
            channels.push({ sampler, target: { node, path } });
        }
        return { name, channels, samplers };
    });
    gltf.buffers = [{ byteLength: length }];
    const json = Buffer.from(JSON.stringify(gltf));
    const jsonLength = (json.length + 3) & ~3;
    const size = 28 + jsonLength + length;
    const header = Buffer.alloc(20), binary = Buffer.alloc(8);
    [0x46546c67, 2, size, jsonLength, 0x4e4f534a].forEach((value,i) => header.writeUInt32LE(value, 4*i));
    binary.writeUInt32LE(length, 0);
    binary.writeUInt32LE(0x004e4942, 4);
    writeFileSync('assets/belfry/' + id + '.glb',
        Buffer.concat([header, json, Buffer.alloc(jsonLength-json.length, 32), binary, ...chunks]));
    console.log(id, size, 'bytes', gltf.animations.length, 'clips');
}
