// Makes Assets/Data/mall.json: the whole mall of the browser game, as plain numbers for Unity.
// It only reads the browser game and changes nothing there.
//
//   node --experimental-transform-types Tools/export-mall.mjs ../Game my-word
//
// Every word gives a different mall, and the same word always gives the same one. Afterward,
// choose "Overclock Mall > Rebuild Mall Scene" in Unity.
import fs from 'node:fs';
import { registerHooks } from 'node:module';
import { fileURLToPath, pathToFileURL } from 'node:url';

// The browser game leaves out ".ts" in its imports. This teaches Node to find the files anyway.
registerHooks({
  resolve(name, context, next) {
    if (!name.startsWith('.') || /\.(ts|json|mjs)$/.test(name)) return next(name, context);
    const file = new URL(name + '.ts', context.parentURL);
    const url = fs.existsSync(fileURLToPath(file)) ? file : new URL(name + '/index.ts', context.parentURL);
    return { url: url.href, shortCircuit: true, format: 'module-typescript' };
  },
  load(url, context, next) {
    if (!url.endsWith('.json')) return next(url, context);
    return { source: 'export default ' + fs.readFileSync(fileURLToPath(url), 'utf8'), format: 'module', shortCircuit: true };
  },
});

const [game = '../Game', seed = 'unity'] = process.argv.slice(2);
const shared = pathToFileURL(fs.realpathSync(game) + '/shared/src/').href;
const { generateMall } = await import(shared + 'mallgen/generateMall.ts');
const mall = generateMall(seed);

// In the browser, z grows toward you. In Unity it grows away from you. So every z changes its
// sign, and with it everything that says "north", "south" or "faces this way".
const n = (value) => Math.round(value * 1000) / 1000 + 0;
const box = (b) => [n(b.minX), n(b.minY), n(-b.maxZ), n(b.maxX), n(b.maxY), n(-b.minZ)];
const rect = (r) => ({ minX: n(r.minX), minZ: n(-r.maxZ), maxX: n(r.maxX), maxZ: n(-r.minZ) });
const sign = (s) => ({
  text: s.text, color: s.color, x: n(s.x), y: n(s.y), z: n(-s.z), width: n(s.width), height: n(s.height),
  axis: s.axis ?? 'z', facing: s.axis === 'x' ? s.facing : -s.facing,
});

const result = {
  seed, width: mall.width, depth: mall.depth, floorHeight: mall.floorHeight, floors: mall.floors,
  atrium: rect(mall.atrium),
  // kind, material, color, six numbers for the corners, and what it is: solid, hidden or decor
  boxes: [
    ...mall.solids.map((s) => [s.kind, s.material, s.color, ...box(s), s.hidden ? 'hidden' : 'solid']),
    ...mall.decor.map((d) => ['decor', d.material, d.color, ...box(d), 'decor']),
  ],
  ramps: mall.ramps.map((r) => ({
    ...rect(r), lowY: r.lowY, highY: r.highY, axis: r.axis, ascending: r.axis === 'z' ? -r.ascending : r.ascending,
    kind: r.kind ?? 'escalator',
  })),
  stores: mall.stores.map((s) => ({ ...rect(s), id: s.id, name: s.name, zone: s.zone, floor: s.floor, facing: s.side === 'north' ? 1 : -1 })),
  signs: mall.signs.map(sign),
  wayfinding: mall.wayfinding.map(sign),
  loot: mall.lootSpots.map((l) => [l.zone, n(l.x), n(l.y), n(-l.z)]),
  benches: mall.workbenches.map((b) => ({ ...rect(b), y: n(b.y) })),
  areas: mall.areas.map((a) => ({ ...rect(a), kind: a.kind, name: a.name, floor: a.floor })),
  elevators: mall.elevators.map((e) => ({
    ...rect(e), doorSide: -e.doorSide, doorMinX: n(e.doorMinX), doorMaxX: n(e.doorMaxX),
    minFloor: e.minFloor, maxFloor: e.maxFloor, phase: e.phaseMs / 1000,
  })),
  sealedBoxes: mall.sealedBoxes.map((b) => ({ box: box(b), zone: b.zone })),
  secretDoor: box(mall.secretDoor),
  infoBoards: mall.infoBoards.map((b) => ({ x: n(b.x), y: n(b.y), z: n(-b.z), floor: b.floor })),
  spawns: mall.spawnPoints.map((s) => ({ x: n(s.x), y: n(s.y), z: n(-s.z), yaw: Math.round((-s.yaw * 180) / Math.PI) })),
};

const lines = Object.entries(result).map(([key, value]) =>
  Array.isArray(value) ? `"${key}": [\n${value.map((v) => JSON.stringify(v)).join(',\n')}\n]` : `"${key}": ${JSON.stringify(value)}`);
fs.writeFileSync(new URL('../Assets/Data/mall.json', import.meta.url), `{\n${lines.join(',\n')}\n}\n`);
console.log(`Mall "${seed}": ${result.boxes.length} boxes, ${result.stores.length} shops, ${result.loot.length} places for loot.`);
