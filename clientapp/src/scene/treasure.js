// A treasure chest on a round stage. Five membership cards stand in front of it, one per tier: the coins beside a card are the points of that tier.
// data: [{ code, label, value (cards), points }]
import {
  BoxGeometry, Color, CylinderGeometry, DoubleSide, Fog, Group, InstancedMesh, LatheGeometry, Mesh, MeshBasicMaterial, MeshStandardMaterial, Object3D, PlaneGeometry, PointLight, SphereGeometry, SpotLight, TorusGeometry, Vector2,
} from 'three';
import { mergeGeometries } from 'three/examples/jsm/utils/BufferGeometryUtils.js';
import { RoundedBoxGeometry } from 'three/examples/jsm/geometries/RoundedBoxGeometry.js';
import { box, clamp, noise, normalsOf, paint, pixels, rnd } from './stage.js';

const SERIF = '"Playfair Display Variable", Georgia, serif';
const SANS = '"Be Vietnam Pro", sans-serif';
const FACES = { I: ['#5b6b80', '#2f3b4c'], N: ['#2f77ad', '#164467'], S: ['#d7dbe0', '#8d959f'], G: ['#e9bd52', '#a06d10'], P: ['#4a4036', '#17120d'] };
const PILE = 26;
const flat = (list) => mergeGeometries(list.map((g) => (g.index ? g.toNonIndexed() : g)));
const round = (w, h, d, r, x, y, z) => new RoundedBoxGeometry(w, h, d, 4, r).translate(x, y, z);

function planks(tone) { // old walnut boards
  const n = noise(512, 3, 6);
  return pixels(512, (i, x, y) => { const b = (y / 102) | 0; const g = Math.sin((y + n[(y * 512 + ((x >> 3) + b * 97) % 512) % 262144] * 120) * 0.42 + b) * 14; const gap = y % 102 < 4 ? 0.35 : 1; const k = (tone + g + (n[i] - 0.5) * 80 + (b * 23) % 17) * gap; return [k, k * 0.62, k * 0.34]; });
}
function marble() {
  const a = noise(512, 3, 6); const b = noise(512, 7, 5);
  return pixels(512, (i) => { const v = Math.abs(Math.sin((a[i] * 7 + b[i] * 2) * 3.1)); const k = 62 + b[i] * 44; const gold = v < 0.05 ? 110 * (1 - v / 0.05) : 0; return [k + gold, k * 0.78 + gold * 0.72, k * 0.56 + gold * 0.26]; }, { repeat: [3, 3] });
}
const reeds = () => { const h = new Float32Array(256 * 256); for (let y = 0; y < 256; y++) for (let x = 0; x < 256; x++) h[y * 256 + x] = Math.sin(x * 0.785) * 0.5; return normalsOf(h, 256, 1.6, { repeat: [3, 1] }); };
function coinFace() {
  return paint(256, 256, (g) => {
    const m = g.createRadialGradient(100, 90, 10, 128, 128, 130); m.addColorStop(0, '#ffe9a6'); m.addColorStop(0.6, '#e6b13a'); m.addColorStop(1, '#a8740f'); g.fillStyle = m; g.fillRect(0, 0, 256, 256);
    g.strokeStyle = '#8f600a'; g.lineWidth = 7; g.beginPath(); g.arc(128, 128, 98, 0, 7); g.stroke(); g.lineWidth = 3; g.strokeStyle = '#fff0bd'; g.beginPath(); g.arc(128, 128, 91, 0, 7); g.stroke();
    g.fillStyle = '#9a690c'; g.beginPath(); for (let i = 0; i < 10; i++) { const r = i % 2 ? 26 : 62; const a = (i * Math.PI) / 5 - Math.PI / 2; g[i ? 'lineTo' : 'moveTo'](128 + Math.cos(a) * r, 128 + Math.sin(a) * r); } g.closePath(); g.fill();
  });
}

export function build({ scene, gl, key, lamp, redraw }) {
  scene.fog = new Fog('#241503', 13, 30); scene.environmentIntensity = 0.42;
  key.color.set('#ffd79a'); key.intensity = 1.5; key.position.set(-5, 10, 8); Object.assign(key.shadow.camera, { left: -8, right: 8, top: 8, bottom: -4 }); key.shadow.mapSize.set(2048, 2048);
  const spot = new SpotLight('#ffe0a3', 420, 24, 0.44, 0.75); spot.position.set(0.5, 11, 4.5); spot.target.position.set(0, 1.4, -1.6); scene.add(spot, spot.target);
  const fire = new PointLight('#ffb02e', 26, 9, 1.8); fire.position.set(0, 2.9, -1.5); scene.add(fire);

  const wood = new MeshStandardMaterial({ map: planks(118), roughness: 0.62 }); const brass = new MeshStandardMaterial({ color: '#d8a441', roughness: 0.24, metalness: 0.96 }); const iron = new MeshStandardMaterial({ color: '#6b4a1c', roughness: 0.42, metalness: 0.85 });
  const stone = new MeshStandardMaterial({ map: marble(), roughness: 0.24, metalness: 0.1 }); const velvet = new MeshStandardMaterial({ color: '#6b1f1c', roughness: 0.95 });
  const mesh = (geo, mat, parent = scene, cast = true) => { const m = new Mesh(geo, mat); m.castShadow = cast; m.receiveShadow = true; parent.add(m); return m; };

  // stage: two marble steps with brass lips, polished floor, curtain behind
  mesh(flat([new CylinderGeometry(6.6, 6.7, 0.22, 96).translate(0, 0.11, 0), new CylinderGeometry(3.1, 3.25, 0.34, 80).translate(0, 0.39, -1.6), new CylinderGeometry(2.3, 2.42, 0.34, 80).translate(0, 0.73, -1.6)]), stone);
  mesh(flat([new TorusGeometry(6.62, 0.035, 10, 120).rotateX(Math.PI / 2).translate(0, 0.21, 0), new TorusGeometry(3.12, 0.03, 10, 100).rotateX(Math.PI / 2).translate(0, 0.55, -1.6), new TorusGeometry(2.32, 0.03, 10, 90).rotateX(Math.PI / 2).translate(0, 0.89, -1.6)]), brass);
  const drape = new PlaneGeometry(30, 12, 420, 24); const p = drape.attributes.position; for (let i = 0; i < p.count; i++) { const x = p.getX(i); const y = p.getY(i); const swag = Math.exp(-(((x) / 4.4) ** 2)) * 1.1; p.setZ(i, Math.sin(x * 5.2 + Math.sin(x * 1.3) * 1.6) * (0.3 + (6 - y) * 0.016) - swag); } drape.computeVertexNormals();
  mesh(drape.translate(0, 5.4, -6.4), new MeshStandardMaterial({ color: '#7a2f16', roughness: 0.72, side: DoubleSide }), scene, false);
  const fringe = []; for (let x = -14; x <= 14; x += 0.4) fringe.push(new CylinderGeometry(0.035, 0.06, 0.34, 8).translate(x, 6.05 - Math.sin(((x + 14) % 5.6) / 5.6 * Math.PI) * 0.75, -5.3)); mesh(flat(fringe), brass, scene, false);

  // the chest: planks, bands, rivets, lock, open lid
  const chest = new Group(); chest.position.set(0, 0.9, -1.6); chest.scale.setScalar(1.18); scene.add(chest);
  mesh(flat([box(2.5, 1.05, 0.08, 0, 0.62, 0.72), box(2.5, 1.05, 0.08, 0, 0.62, -0.72), box(0.08, 1.05, 1.4, -1.22, 0.62, 0), box(0.08, 1.05, 1.4, 1.22, 0.62, 0), box(2.5, 0.1, 1.5, 0, 0.12, 0)]), wood, chest);
  const bands = [box(2.62, 0.1, 1.6, 0, 0.13, 0)]; for (const x of [-1.24, -0.62, 0.62, 1.24]) bands.push(box(0.15, 1.1, 0.05, x, 0.62, 0.775), box(0.15, 1.1, 0.05, x, 0.62, -0.775)); for (const s of [-1, 1]) bands.push(box(0.05, 1.1, 0.16, s * 1.275, 0.62, 0.7), box(0.05, 1.1, 0.16, s * 1.275, 0.62, -0.7), new TorusGeometry(0.17, 0.032, 10, 26, Math.PI).rotateY(Math.PI / 2).rotateX(Math.PI).translate(s * 1.34, 0.72, 0)); bands.push(box(2.66, 0.1, 0.06, 0, 1.13, 0.77), box(2.66, 0.1, 0.06, 0, 1.13, -0.77), box(0.06, 0.1, 1.56, -1.28, 1.13, 0), box(0.06, 0.1, 1.56, 1.28, 1.13, 0)); mesh(flat(bands), brass, chest);
  const rivet = []; for (const x of [-1.24, -0.62, 0.62, 1.24]) for (const y of [0.3, 0.55, 0.8, 1.02]) rivet.push(new SphereGeometry(0.034, 12, 8).translate(x, y, 0.81)); for (let x = -1.05; x < 1.1; x += 0.21) rivet.push(new SphereGeometry(0.022, 10, 8).translate(x, 1.13, 0.81)); mesh(flat(rivet), iron, chest, false);
  mesh(flat([round(0.42, 0.5, 0.07, 0.05, 0, 0.86, 0.8)]), brass, chest); mesh(flat([new CylinderGeometry(0.055, 0.055, 0.02, 20).rotateX(Math.PI / 2).translate(0, 0.9, 0.84), box(0.05, 0.16, 0.02, 0, 0.81, 0.84)]), new MeshStandardMaterial({ color: '#1b0f02', roughness: 0.9 }), chest, false);
  const lid = new Group(); lid.position.set(0, 1.18, -0.74); chest.add(lid);
  const arch = (r, w, x) => new CylinderGeometry(r, r, w, 40, 1, true, 0, Math.PI).rotateZ(Math.PI / 2).scale(1, 0.78, 1).translate(x, 0, 0.74);
  const turned = (g) => g.rotateX(0); mesh(turned(arch(0.76, 2.5, 0)), Object.assign(wood.clone(), { side: DoubleSide }), lid); mesh(turned(arch(0.72, 2.46, 0)), Object.assign(velvet.clone(), { side: DoubleSide }), lid, false);
  const gold2 = Object.assign(brass.clone(), { side: DoubleSide }); for (const x of [-1.24, -0.62, 0.62, 1.24]) mesh(arch(0.79, 0.15, x), gold2, lid); mesh(flat([box(2.64, 0.08, 0.06, 0, 0.02, 1.5), box(2.64, 0.08, 0.06, 0, 0.02, -0.02)]), brass, lid);
  for (const s of [-1, 1]) mesh(new CylinderGeometry(0.75, 0.75, 0.05, 40, 1, false, 0, Math.PI).rotateZ(Math.PI / 2).scale(1, 0.78, 1).translate(s * 1.23, 0, 0.74), wood, lid);

  // coins: a heap in the chest, stacks beside the cards, a few on the floor
  const edge = new MeshStandardMaterial({ color: '#dba63a', roughness: 0.28, metalness: 0.92, normalMap: reeds() }); const face = new MeshStandardMaterial({ map: coinFace(), roughness: 0.3, metalness: 0.75 });
  const coinGeo = new CylinderGeometry(0.17, 0.17, 0.05, 36); const HEAP = 230; const heap = new InstancedMesh(coinGeo, [edge, face, face], HEAP); heap.castShadow = heap.receiveShadow = true; chest.add(heap); const o = new Object3D();
  for (let i = 0; i < HEAP; i++) { const a = rnd() * 6.283; const r = Math.sqrt(rnd()); const x = Math.cos(a) * r * 1.08; const z = Math.sin(a) * r * 0.58; o.position.set(x, 0.86 + (1 - r * r) * 0.62 * (0.75 + rnd() * 0.3), z); o.rotation.set(z * 0.9 + (rnd() - 0.5) * 0.9, rnd() * 6, -x * 0.5 + (rnd() - 0.5) * 0.9); o.scale.setScalar(0.92 + rnd() * 0.3); o.updateMatrix(); heap.setMatrixAt(i, o.matrix); }
  const loose = new InstancedMesh(coinGeo, [edge, face, face], 34); loose.castShadow = true; for (let i = 0; i < 34; i++) { const a = rnd() * 6.283; const r = 1.9 + rnd() * 1.15; const z = -1.6 + Math.sin(a) * r * 0.9; const x = Math.cos(a) * r; const d = Math.hypot(x, z + 1.6); o.position.set(x, (d < 2.28 ? 0.9 : d < 3.05 ? 0.56 : 0.22) + 0.03, z); o.rotation.set((rnd() - 0.5) * 0.1, rnd() * 6, 0); o.scale.setScalar(1); o.updateMatrix(); loose.setMatrixAt(i, o.matrix); } scene.add(loose);
  const jewel = (c, x, y, z, s) => { const m = mesh(new SphereGeometry(s, 7, 5), new MeshStandardMaterial({ color: c, roughness: 0.05, metalness: 0.2, emissive: c, emissiveIntensity: 0.35, flatShading: true }), chest); m.position.set(x, y, z); return m; }; jewel('#c4163c', -0.5, 1.36, 0.3, 0.13); jewel('#1c8c5b', 0.45, 1.4, 0.22, 0.12); jewel('#2766c9', 0.05, 1.52, -0.1, 0.11);
  const glow = lamp(0, 2.5, -1.35, 5.4, '#ffb640'); const core = lamp(0, 2.4, -1.2, 2.4, '#ffe2a0');

  // tier cards
  const post = new LatheGeometry([[0.001, 0], [0.5, 0], [0.5, 0.06], [0.44, 0.1], [0.4, 0.3], [0.46, 0.36], [0.46, 0.42], [0.001, 0.42]].map((q) => new Vector2(...q)), 48); const lips = flat([new TorusGeometry(0.465, 0.016, 8, 56).rotateX(Math.PI / 2).translate(0, 0.39, 0), new TorusGeometry(0.5, 0.014, 8, 56).rotateX(Math.PI / 2).translate(0, 0.05, 0)]);
  const plate = new RoundedBoxGeometry(1.36, 0.88, 0.05, 5, 0.025); const holder = flat([box(0.7, 0.05, 0.16, 0, 0.445, 0), box(0.7, 0.1, 0.03, 0, 0.49, 0.06), box(0.7, 0.1, 0.03, 0, 0.49, -0.06)]); const hit = box(1.55, 1.9, 1.2, 0, 0.9, 0.1); const hidden = new MeshBasicMaterial({ visible: false });
  const cards = Array.from({ length: 5 }, (_, i) => {
    const g = new Group(); g.userData.i = i; const a = i - 2; g.position.set(a * 1.78, 0.22, 2.35 - Math.abs(a) ** 1.5 * 0.34); g.rotation.y = -a * 0.13; scene.add(g);
    mesh(post, stone, g); mesh(lips, brass, g); mesh(holder, brass, g); mesh(hit, hidden, g, false);
    const map = paint(1024, 662, () => {}); const card = new Group(); card.position.set(0, 0.92, 0); g.add(card); const skin = new MeshStandardMaterial({ map, roughness: 0.3, metalness: 0.35, emissive: '#ffffff', emissiveMap: map, emissiveIntensity: 0.34 }); const body = mesh(plate, new MeshStandardMaterial({ color: '#d8a441', metalness: 0.9, roughness: 0.3 }), card); const front = mesh(new PlaneGeometry(1.34, 0.866).translate(0, 0, 0.027), skin, card, false); body.castShadow = true;
    const pile = new InstancedMesh(coinGeo, [edge, face, face], PILE * 2); pile.castShadow = pile.receiveShadow = true; pile.frustumCulled = false; g.add(pile); const aura = lamp(0, 0.95, -0.25, 1.9, '#ffbf5a', g);
    return { g, card, map, front, skin, pile, aura, want: 0, size: -1, pop: 0, phase: rnd() * 6, points: 0 };
  });

  // points flying from the cards into the chest
  const FLY = 120; const sparks = new InstancedMesh(new SphereGeometry(1, 8, 6), new MeshBasicMaterial({ color: new Color(2.4, 1.6, 0.6), toneMapped: false }), FLY); sparks.frustumCulled = false; scene.add(sparks); const fly = Array.from({ length: FLY }, (_, k) => ({ i: k % 5, t: rnd(), v: 0.16 + rnd() * 0.2, w: rnd() * 6, s: 0.012 + rnd() * 0.022, x: (rnd() - 0.5) * 0.9 })); let sum = 0;

  const write = (c, d) => {
    const g = c.map.image.getContext('2d'); const [a, b] = FACES[d.code] || FACES.G; const w = 1024; const h = 662; const m = g.createLinearGradient(0, 0, w, h); m.addColorStop(0, a); m.addColorStop(1, b); g.fillStyle = m; g.fillRect(0, 0, w, h);
    g.strokeStyle = 'rgba(255,255,255,.14)'; g.lineWidth = 2; for (let i = 0; i < 16; i++) { g.beginPath(); g.arc(w * 0.92, h * 1.05, 120 + i * 46, 0, 7); g.stroke(); } const inkDark = d.code === 'S' || d.code === 'G'; const ink = inkDark ? '#2c1c02' : '#fff6df';
    g.fillStyle = inkDark ? 'rgba(70,45,5,.35)' : 'rgba(255,226,160,.5)'; g.beginPath(); g.roundRect(822, 66, 130, 98, 18); g.fill(); g.strokeStyle = ink; g.globalAlpha = 0.4; g.lineWidth = 4; g.strokeRect(858, 66, 58, 98); g.beginPath(); g.moveTo(822, 115); g.lineTo(952, 115); g.stroke(); g.globalAlpha = 1;
    g.fillStyle = ink; g.textAlign = 'left'; let px = 88; do { g.font = `600 ${px}px ${SERIF}`; px -= 4; } while (g.measureText(d.label).width > 700 && px > 40); g.fillText(d.label, 66, 150); g.font = `600 268px ${SERIF}`; g.fillText(String(d.value), 58, 420); const tw = g.measureText(String(d.value)).width; g.font = `500 60px ${SANS}`; g.fillText('thẻ', 84 + tw, 420); g.font = `500 62px ${SANS}`; g.fillText(`${Math.round(d.points).toLocaleString("vi-VN")} điểm`, 58, 520); c.map.needsUpdate = true;
  };
  const stack = (c, n) => { for (let k = 0; k < PILE * 2; k++) { const left = k % 2 ? 1 : -1; const lv = k >> 1; const on = k < n; o.position.set(left * 0.27 + Math.sin(k * 7) * 0.012, 0.03 + lv * 0.051, 0.68 + (k % 2) * 0.03 + Math.cos(k * 5) * 0.012); o.rotation.set(0, k, 0); o.scale.setScalar(on ? 0.94 : 1e-4); o.updateMatrix(); c.pile.setMatrixAt(k, o.matrix); } c.pile.instanceMatrix.needsUpdate = true; };

  return {
    eye: [0, 3.5, 12.6], look: [0, 1.92, 0], fov: 25, aspect: 2.15, sway: 1.1, hot: cards.map((c) => c.g),
    setData(list = []) { const rows = (list || []).slice(0, 5); sum = rows.reduce((n, r) => n + r.points, 0); const max = Math.max(1, ...rows.map((r) => r.points)); cards.forEach((c, i) => { const d = rows[i]; c.g.visible = Boolean(d); if (!d) return; c.points = d.points; c.want = d.points > 0 ? Math.max(1, Math.round(Math.sqrt(d.points / max) * 14)) : 0; c.size = -1; write(c, d); }); heap.count = sum > 0 ? HEAP : 0; },
    update(t, dt, { open, mouse }) {
      const e = 1 - Math.pow(0.86, dt); lid.rotation.x = -1.12 - Math.sin(t * 0.7) * 0.035 - clamp(1 - t / 1.6, 0, 1) * -1.1; const pulse = 0.85 + Math.sin(t * 1.7) * 0.1 + Math.sin(t * 4.1) * 0.05; fire.intensity = sum > 0 ? 26 * pulse : 3; glow.material.opacity = sum > 0 ? 0.55 * pulse : 0.08; core.material.opacity = sum > 0 ? 0.6 * pulse : 0.05; spot.position.x = 0.5 + mouse.x * 2.4;
      cards.forEach((c, i) => { const on = open === i; c.pop += ((on ? 1 : 0) - c.pop) * e; c.card.position.y = 0.92 + c.pop * 0.2; c.card.position.z = c.pop * 0.25; c.card.rotation.set(-0.1 - mouse.y * 0.08, mouse.x * 0.28 + Math.sin(t * 0.6 + c.phase) * 0.07 + c.pop * Math.sin(t * 2.2) * 0.16, 0); c.skin.emissiveIntensity = 0.34 + c.pop * 0.35; c.aura.material.opacity = 0.12 + c.pop * 0.6; const n = Math.min(c.want, Math.floor(clamp((t - 0.5 - i * 0.15) * 14, 0, c.want))); if (n !== c.size) { c.size = n; stack(c, n); } });
      fly.forEach((s, k) => { const c = cards[s.i]; const busy = c.g.visible && sum > 0 && (k / FLY) < 0.25 + (c.points / sum) * 1.5 && c.points > 0; s.t += s.v * 0.016 * dt; if (s.t > 1) s.t = 0; const q = s.t; const x0 = c.g.position.x + s.x; const y0 = 1.4; const z0 = c.g.position.z; o.position.set(x0 + (s.x * 0.8 - x0) * q + Math.sin(q * 7 + s.w) * 0.12 + mouse.x * 0.3 * q * (1 - q) * 4, y0 + (2.35 - y0) * q + Math.sin(q * Math.PI) * 1.25, z0 + (-1.5 - z0) * q); o.rotation.set(0, 0, 0); o.scale.setScalar(busy ? s.s * (0.6 + Math.sin(t * 9 + s.w) * 0.4) * clamp(q * 8, 0, 1) * clamp((1 - q) * 8, 0, 1) + 1e-5 : 1e-5); o.updateMatrix(); sparks.setMatrixAt(k, o.matrix); }); sparks.instanceMatrix.needsUpdate = true; redraw();
    },
  };
}
