// Derive an articulated visor from the user's original GLB. Original file is never modified.
import fs from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const sourcePath = path.join(root, 'outhere-space-buddy/source/Salsa Dancing.glb');
const outputPath = path.join(root, 'Assets/Resources/SpaceBuddy/SpaceBuddyPrepared.glb');
const buffer = await fs.readFile(sourcePath);
if (buffer.toString('ascii', 0, 4) !== 'glTF' || buffer.readUInt32LE(4) !== 2) throw Error('Expected GLB 2');
const jsonLength = buffer.readUInt32LE(12);
const original = JSON.parse(buffer.toString('utf8', 20, 20 + jsonLength).trim());
const document = structuredClone(original);
const binaryStart = 20 + jsonLength + 8;
const binary = buffer.subarray(binaryStart, binaryStart + original.buffers[0].byteLength);
const sizes = { SCALAR: 1, VEC2: 2, VEC3: 3, VEC4: 4, MAT4: 16 };
const componentBytes = { 5121: 1, 5123: 2, 5125: 4, 5126: 4 };
function read(index) {
  const a = original.accessors[index], view = original.bufferViews[a.bufferView];
  const n = sizes[a.type], bytes = componentBytes[a.componentType], stride = view.byteStride || n * bytes;
  if (!bytes) throw Error('Unsupported source accessor');
  return Array.from({ length: a.count }, (_, i) => {
    const values = Array.from({ length: n }, (_, j) => {
      const offset = (view.byteOffset || 0) + (a.byteOffset || 0) + i * stride + j * bytes;
      if (a.componentType === 5126) return binary.readFloatLE(offset);
      if (a.componentType === 5125) return binary.readUInt32LE(offset);
      if (a.componentType === 5123) return binary.readUInt16LE(offset);
      return binary.readUInt8(offset);
    });
    return n === 1 ? values[0] : values;
  });
}
const meshNode = original.nodes.find(n => n.name === 'Spaceman');
const sourceMesh = original.meshes[meshNode.mesh];
const visorMaterial = original.materials.findIndex(m => m.name === 'Visor');
const visorParts = sourceMesh.primitives.filter(p => p.material === visorMaterial);
if (!visorParts.length) throw Error('No visor geometry found');
const head = original.nodes.findIndex(n => n.name === 'mixamorig_Head');
const skin = original.skins[meshNode.skin];
const bind = read(skin.inverseBindMatrices)[skin.joints.indexOf(head)];
if (!bind) throw Error('Head bind matrix missing');
const attributes = visorParts[0].attributes;
for (const part of visorParts)
  for (const key of ['POSITION', 'NORMAL', 'TEXCOORD_0'])
    if (part.attributes[key] !== attributes[key]) throw Error('Visor primitives use different attribute sets');
const positions = read(attributes.POSITION), normals = read(attributes.NORMAL), uvs = read(attributes.TEXCOORD_0);
// Extract the original textured face so Unity can show it only during a HUMAN reveal.
// This is a model-specific connected-component selection, checked against its known geometry.
const bodyTriangles = sourceMesh.primitives.filter(p => p.material !== visorMaterial).flatMap(p => {
  const indices = read(p.indices), tris = [];
  for (let i = 0; i < indices.length; i += 3) tris.push(indices.slice(i, i + 3));
  return tris;
});
const parents = bodyTriangles.map((_, i) => i), welded = new Map();
function find(i) { while (parents[i] !== i) { parents[i] = parents[parents[i]]; i = parents[i]; } return i; }
bodyTriangles.forEach((triangle, i) => {
  for (const vertex of triangle) {
    const key = positions[vertex].map(v => Math.round(v * 10000)).join(',');
    if (welded.has(key)) parents[find(i)] = find(welded.get(key)); else welded.set(key, i);
  }
});
const groups = new Map();
bodyTriangles.forEach((triangle, i) => {
  const id = find(i);
  if (!groups.has(id)) groups.set(id, []);
  groups.get(id).push(triangle);
});
const faceInserts = [...groups.values()].filter(triangles => {
  if (triangles.length !== 108) return false;
  const points = triangles.flatMap(t => t.map(i => positions[i]));
  const lo = [0, 1, 2].map(j => Math.min(...points.map(p => p[j])));
  const hi = [0, 1, 2].map(j => Math.max(...points.map(p => p[j])));
  return lo[0] > -9 && hi[0] < 9 && lo[1] > 33 && hi[1] < 49 && lo[2] > 0 && hi[2] < 8;
});
if (faceInserts.length !== 1) throw Error('Original face insert identification failed; source may have changed');
const triangleKey = t => [...t].sort((a, b) => a - b).join(',');
const removeFace = new Set(faceInserts[0].map(triangleKey));
const paddingParts = [...groups.values()].filter(triangles => {
  if (triangles.length !== 988) return false;
  const points = triangles.flatMap(t => t.map(i => positions[i]));
  const lo = [0, 1, 2].map(j => Math.min(...points.map(p => p[j])));
  const hi = [0, 1, 2].map(j => Math.max(...points.map(p => p[j])));
  return lo[0] > -10 && hi[0] < 10 && lo[1] > 30 && hi[1] < 51;
});
if (paddingParts.length !== 1) throw Error('Helmet padding identification failed');
const microphones = [...groups.values()].filter(tris => {
  if (tris.length !== 80) return false;
  const points = tris.flatMap(t => t.map(i => positions[i]));
  const lo = [0,1,2].map(j => Math.min(...points.map(p => p[j])));
  const hi = [0,1,2].map(j => Math.max(...points.map(p => p[j])));
  return lo[1] > 34 && hi[1] < 38 && lo[2] > 3 && hi[2] < 8 && hi[0] < 0;
});
if (microphones.length !== 1) throw Error('Microphone identification failed');
const microphoneKeys = new Set(microphones[0].map(triangleKey));
const paddingKeys = new Set(paddingParts[0].map(triangleKey));
const allIndices = visorParts.flatMap(p => read(p.indices));
const unique = [...new Set(allIndices)], remap = new Map(unique.map((id, index) => [id, index]));
function transform(p, w) {
  return [0, 1, 2].map(row => bind[row] * p[0] + bind[4 + row] * p[1] + bind[8 + row] * p[2] + bind[12 + row] * w);
}
const headPositions = unique.map(i => transform(positions[i], 1));
const min = [0, 1, 2].map(j => Math.min(...headPositions.map(p => p[j])));
const max = [0, 1, 2].map(j => Math.max(...headPositions.map(p => p[j])));
const pivot = [(min[0] + max[0]) / 2, max[1] - .25, min[2] + 1.0];
const chunks = [binary];
let length = binary.length;
function append(values, type, componentType, target, includeBounds = false) {
  const aligned = (length + 3) & ~3;
  if (aligned > length) chunks.push(Buffer.alloc(aligned - length));
  length = aligned;
  const flat = values.flat(), bytes = componentBytes[componentType];
  const data = Buffer.alloc(flat.length * bytes);
  flat.forEach((value, i) => componentType === 5126 ? data.writeFloatLE(value, i * bytes) : data.writeUInt32LE(value, i * bytes));
  const view = document.bufferViews.length;
  document.bufferViews.push({ buffer: 0, byteOffset: length, byteLength: data.length, target });
  chunks.push(data); length += data.length;
  const accessor = { bufferView: view, componentType, count: values.length, type };
  if (includeBounds) {
    accessor.min = [0, 1, 2].map(j => Math.min(...values.map(v => v[j])));
    accessor.max = [0, 1, 2].map(j => Math.max(...values.map(v => v[j])));
  }
  document.accessors.push(accessor);
  return document.accessors.length - 1;
}
const position = append(headPositions.map(p => p.map((value, j) => value - pivot[j])), 'VEC3', 5126, 34962, true);
const normal = append(unique.map(i => {
  const n = transform(normals[i], 0), magnitude = Math.hypot(...n);
  return n.map(v => v / magnitude);
}), 'VEC3', 5126, 34962);
const uv = append(unique.map(i => uvs[i]), 'VEC2', 5126, 34962);
const indices = append(allIndices.map(i => remap.get(i)), 'SCALAR', 5125, 34963);
const faceMaterial = document.materials.length;
const originalFaceMaterial = structuredClone(original.materials[0]);
originalFaceMaterial.name = 'OriginalPortrait';
document.materials.push(originalFaceMaterial);
for (const eyeName of ['EyeL', 'EyeR']) {
  const eye = document.nodes.find(node => node.name === eyeName);
  if (!eye || !original.nodes[head].children.includes(document.nodes.indexOf(eye))) throw Error('Original eye not attached to head');
  for (const primitive of document.meshes[eye.mesh].primitives) primitive.material = faceMaterial;
}
function attachPortraitPart(name, triangles) {
  const sourceIndices = triangles.flat();
  const vertices = [...new Set(sourceIndices)];
  const vertexIds = new Map(vertices.map((id, index) => [id, index]));
  const mesh = document.meshes.length;
  document.meshes.push({
    name,
    primitives: [{
      attributes: {
        POSITION: append(vertices.map(i => transform(positions[i], 1)), 'VEC3', 5126, 34962, true),
        NORMAL: append(vertices.map(i => transform(normals[i], 0)), 'VEC3', 5126, 34962),
        TEXCOORD_0: append(vertices.map(i => uvs[i]), 'VEC2', 5126, 34962)
      },
      indices: append(sourceIndices.map(i => vertexIds.get(i)), 'SCALAR', 5125, 34963),
      material: faceMaterial, mode: 4
    }]
  });
  document.nodes[head].children.push(document.nodes.length);
  document.nodes.push({ name, mesh });
}
attachPortraitPart('OriginalHumanFace', faceInserts[0]);
attachPortraitPart('OriginalHumanPadding', paddingParts[0]);

document.meshes[meshNode.mesh].primitives = sourceMesh.primitives.filter(p => p.material !== visorMaterial).map(p => {
  const originalIndices = read(p.indices), kept = [];
  for (let i = 0; i < originalIndices.length; i += 3) {
    const triangle = originalIndices.slice(i, i + 3);
    if (!removeFace.has(triangleKey(triangle)) && !paddingKeys.has(triangleKey(triangle)) && !microphoneKeys.has(triangleKey(triangle))) kept.push(...triangle);
  }
  if (kept.length === 0) return null;
  return { ...p, indices: kept.length === originalIndices.length ? p.indices : append(kept, 'SCALAR', 5125, 34963) };
}).filter(Boolean);
// The original padding belongs to the HUMAN portrait; AI has its own interior.
const newMesh = document.meshes.length;
document.meshes.push({ name: 'Articulated Visor', primitives: [{ attributes: { POSITION: position, NORMAL: normal, TEXCOORD_0: uv }, indices, material: visorMaterial, mode: 4 }] });
const hingeNode = document.nodes.length;
document.nodes.push({ name: 'VisorHinge', translation: pivot, children: [hingeNode + 1] });
document.nodes.push({ name: 'VisorGeometry', mesh: newMesh });
document.nodes[head].children.push(hingeNode);
document.materials[visorMaterial].alphaMode = 'OPAQUE';
document.materials[visorMaterial].doubleSided = true;
document.materials[visorMaterial].pbrMetallicRoughness.baseColorFactor = [.035, .065, .10, 1];
document.materials[visorMaterial].pbrMetallicRoughness.roughnessFactor = .25;
document.asset.extras = { ...document.asset.extras, imHuman: 'Derived articulated visor; source unchanged' };
document.buffers[0].byteLength = length;
let binOut = Buffer.concat(chunks), jsonOut = Buffer.from(JSON.stringify(document));
jsonOut = Buffer.concat([jsonOut, Buffer.alloc((4 - jsonOut.length % 4) % 4, 32)]);
binOut = Buffer.concat([binOut, Buffer.alloc((4 - binOut.length % 4) % 4)]);
const header = Buffer.alloc(20);
header.write('glTF'); header.writeUInt32LE(2, 4); header.writeUInt32LE(12 + 8 + jsonOut.length + 8 + binOut.length, 8);
header.writeUInt32LE(jsonOut.length, 12); header.writeUInt32LE(0x4e4f534a, 16);
const binHeader = Buffer.alloc(8); binHeader.writeUInt32LE(binOut.length); binHeader.writeUInt32LE(0x004e4942, 4);
for (const view of document.bufferViews) if ((view.byteOffset || 0) + view.byteLength > length) throw Error('Invalid buffer range');
if (allIndices.length % 3 !== 0 || allIndices.some(i => !remap.has(i))) throw Error('Invalid visor index');
const trianglesIn = doc => doc.meshes.reduce((sum, mesh) => sum + mesh.primitives.reduce((count, p) => count
  + doc.accessors[p.indices ?? p.attributes.POSITION].count / 3, 0), 0);
if (trianglesIn(document) + microphoneKeys.size !== trianglesIn(original)) throw Error('Unexpected geometry loss');
if (document.accessors.some(a => a.count < 1) || document.bufferViews.some(v => v.byteLength < 1)) throw Error("Empty accessor/bufferView would prevent Unity import");
const output = Buffer.concat([header, jsonOut, binHeader, binOut]);
if (output.length !== output.readUInt32LE(8)) throw Error('GLB length mismatch');
await fs.mkdir(path.dirname(outputPath), { recursive: true });
await fs.writeFile(outputPath, output);
if (!(await fs.readFile(sourcePath)).equals(buffer)) throw Error('Source model was modified unexpectedly');
const report = { source: path.relative(root, sourcePath), output: path.relative(root, outputPath), sourceBytes: buffer.length, outputBytes: output.length,
  visorTriangles: allIndices.length / 3, visorVertices: unique.length, originalFaceTrianglesRestored: faceInserts[0].length, paddingTrianglesRestoredForHuman: paddingKeys.size, microphoneTrianglesRemoved: microphoneKeys.size,
  hingeHeadSpace: pivot, visorHeadSpace: { min, max }, originalUnchanged: true };
await fs.mkdir(path.join(root, 'AssetReview/VintageCrew'), { recursive: true });
await fs.writeFile(path.join(root, 'AssetReview/VintageCrew/model-preparation.json'), JSON.stringify(report, null, 2));
console.log(JSON.stringify(report, null, 2));

