import * as THREE from 'three';
import { clone as cloneSkeleton } from 'three/examples/jsm/utils/SkeletonUtils.js';
import { RoundedBoxGeometry } from 'three/examples/jsm/geometries/RoundedBoxGeometry.js';
import { clamp, damp, makeRng, randRange } from './util.js';

const CLIPS = {
  idle: 'Idle_Loop',
  walk: 'Walk_Loop',
  run: 'Sprint_Loop',
  punch: 'Punch_Jab',
  sit: 'Sitting_Idle_Loop',
  sleep: 'Sitting_Idle_Loop',
  talk: 'Idle_Talking_Loop',
};

const OUTFITS = {
  m: ['tee', 'shirt', 'polo', 'jacket', 'work', 'office', 'kurta'],
  f: ['top', 'shirt', 'sport', 'kurti', 'saree'],
};

function decodeBase64(value) {
  if (typeof value !== 'string' || !value) return null;
  try {
    const binary = atob(value);
    return Uint8Array.from(binary, (char) => char.charCodeAt(0));
  } catch {
    return null;
  }
}

function bodyMetadata(body) {
  return body?.userData?.hide ? body.userData
    : body?.geometry?.userData?.hide ? body.geometry.userData
      : null;
}

/**
 * Build the body-without-clothing geometry variants once per source GLB.
 * The source stores these masks as mesh extras; sharing the resulting
 * geometries keeps clones cheap while preventing skin through fabric.
 */
function prepareBodyVariants(base) {
  let body = null;
  base.scene.traverse((object) => {
    if (object.name === 'body' && (object.isSkinnedMesh || object.isMesh)) body = object;
  });
  const result = { body, variants: {} };
  const metadata = bodyMetadata(body);
  if (!body?.geometry?.index || !metadata?.hide || !metadata?.mhIndex) return result;
  const vertexMapBytes = decodeBase64(metadata.mhIndex);
  if (!vertexMapBytes || vertexMapBytes.length % 2) return result;
  const vertexMap = new Uint16Array(vertexMapBytes.buffer, vertexMapBytes.byteOffset, vertexMapBytes.length / 2);
  const sourceIndex = body.geometry.index.array;
  const IndexArray = sourceIndex instanceof Uint32Array ? Uint32Array : Uint16Array;
  for (const [outfit, encodedMask] of Object.entries(metadata.hide)) {
    const mask = decodeBase64(encodedMask);
    if (!mask) continue;
    const hidden = (vertexIndex) => {
      const mapped = vertexMap[vertexIndex];
      return mapped === undefined ? 0 : (mask[mapped >> 3] >> (mapped & 7)) & 1;
    };
    const indices = [];
    for (let i = 0; i < sourceIndex.length; i += 3) {
      const a = sourceIndex[i], b = sourceIndex[i + 1], c = sourceIndex[i + 2];
      if (!hidden(a) && !hidden(b) && !hidden(c)) indices.push(a, b, c);
    }
    const geometry = new THREE.BufferGeometry();
    for (const [name, attribute] of Object.entries(body.geometry.attributes)) {
      geometry.setAttribute(name, attribute);
    }
    geometry.setIndex(new THREE.BufferAttribute(new IndexArray(indices), 1));
    geometry.computeBoundingSphere();
    if (body.geometry.boundingBox) geometry.boundingBox = body.geometry.boundingBox.clone();
    result.variants[outfit] = geometry;
  }
  return result;
}

function prepareBase(gltf, gender) {
  const base = {
    gltf,
    gender,
    scene: gltf.scene,
    animations: gltf.animations || [],
    height: Number(gltf.parser?.json?.extras?.height) || 1.8,
  };
  base.bodyVariants = prepareBodyVariants(base);
  // Grounding offsets are stored in rig-local units, so they can be shared
  // by characters of the same source gender and outfit at different heights.
  base.groundOffsetCache = new Map();
  base.outfits = [];
  base.scene.traverse((object) => {
    if (!object.isMesh) return;
    // The MakeHuman export contains a small unrigged helper mesh.  It is not
    // part of the person and must never be rendered as a floating sphere.
    if (!object.isSkinnedMesh) object.visible = false;
    if (object.name.startsWith('outfit__')) {
      const parts = object.name.split('__');
      if (parts[1] && !base.outfits.includes(parts[1])) base.outfits.push(parts[1]);
    }
  });
  return base;
}

function materialFor(assets, source, color, kind) {
  if (!source) return new THREE.MeshStandardMaterial({ color: color ?? 0xffffff });
  const cache = assets._realisticMaterialCache || (assets._realisticMaterialCache = new Map());
  const key = [source.uuid, color ?? 'source', kind].join(':');
  if (cache.has(key)) return cache.get(key);
  const material = source.clone();
  if (color !== undefined && color !== null && material.color) {
    if (kind === 'skin') {
      // Keep the scanned skin detail while bringing it closer to the requested
      // tone; multiplying a photo texture by a dark color makes faces muddy.
      material.color.set(color).lerp(new THREE.Color(0xffffff), 0.58);
    } else {
      material.color.set(color);
    }
  }
  if (kind === 'cloth') {
    material.roughness = 0.88;
    material.polygonOffset = true;
    material.polygonOffsetFactor = -2;
    material.polygonOffsetUnits = -6;
  } else if (kind === 'skin') {
    material.roughness = 0.62;
  }
  material.needsUpdate = true;
  cache.set(key, material);
  return material;
}

function asMaterialArray(material) {
  return Array.isArray(material) ? material : [material];
}

/**
 * Skinned MakeHuman character with the same small interface as Humanoid.
 * The procedural implementation remains the fallback for tests and for a
 * failed asset request; it is not used once realistic models are ready.
 */
export class RealisticHumanoid {
  constructor(assets, opts = {}) {
    const {
      skin = 0xc99a72, shirt = 0x3f6f8a, pants = 0x2a3242, shoes = 0x1a1a1d,
      hair = 0x2a1f16, hairStyle = 'short', beard = false, height = 1.0,
      kind = 'adult', seed = 1, apron = null, hat = null,
      vest = null, badge = null, cap = null, scarf = null,
    } = opts;
    const characters = assets.realisticCharacters;
    if (!characters?.ready) throw new Error('Realistic character assets are not ready');
    const requestedGender = opts.gender === 'f' || opts.gender === 'female' ? 'f'
      : opts.gender === 'm' || opts.gender === 'male' ? 'm' : (seed % 4 === 0 ? 'f' : 'm');
    const gender = characters[requestedGender] ? requestedGender : (characters.m ? 'm' : 'f');
    const base = characters[gender];
    if (!base) throw new Error('No realistic character base is available');

    this.assets = assets;
    this.gender = gender;
    this.base = base;
    this.rng = makeRng(seed);
    this.gaitTempo = randRange(this.rng, 0.96, 1.04);
    this.armSwingScale = 1;
    this.heightScale = height;
    this.hs = kind === 'child' ? 0.66 : 1;
    this.root = new THREE.Group();
    this.root.name = 'realistic-human';
    this.body = new THREE.Group();
    this.root.add(this.body);
    this.rig = cloneSkeleton(base.scene);
    this.body.add(this.rig);
    // Fit the complete skinned rest mesh, including shoes.  The GLB extras
    // height describes the body only and would leave the soles below ground.
    this.root.scale.setScalar(1);

    this.bones = {};
    this.outfitMeshes = [];
    this.hairMeshes = [];
    this.beardMeshes = [];
    this.bodyMesh = null;
    this.rig.traverse((object) => {
      if (object.isBone) this.bones[object.name] = object;
      if (!object.isMesh) return;
      object.frustumCulled = false;
      object.castShadow = true;
      object.receiveShadow = true;
      if (!object.isSkinnedMesh) {
        object.visible = false;
        return;
      }
      const name = object.name;
      if (name === 'body') this.bodyMesh = object;
      else if (name.startsWith('outfit__')) this.outfitMeshes.push(object);
      else if (name.startsWith('hair__')) this.hairMeshes.push(object);
      else if (name === 'beard' || name === 'moonchh') this.beardMeshes.push(object);
    });

    const availableOutfits = base.outfits.length ? base.outfits : OUTFITS[gender];
    const requestedOutfit = opts.outfit && availableOutfits.includes(opts.outfit) ? opts.outfit : null;
    const outfitIndex = opts.outfitIndex ?? (seed % availableOutfits.length);
    this.outfit = requestedOutfit || availableOutfits[outfitIndex] || OUTFITS[gender][0];
    this.dress(this.outfit, { skin, shirt, pants, shoes, hair, hairStyle, beard, seed });
    this._fitRestPose(height * this.hs * 1.8);

    this.mixer = new THREE.AnimationMixer(this.rig);
    this.actions = {};
    for (const clip of base.animations) this.actions[clip.name] = this.mixer.clipAction(clip);
    this.baseRigY = this.rig.position.y;
    this.clipGroundOffsets = {};
    this._calibrateGroundOffsets();
    this.groundOffset = this.clipGroundOffsets.Idle_Loop || 0;
    this.rig.position.y = this.baseRigY + this.groundOffset;
    this.current = null;
    this.currentName = null;
    this.pose = 'idle';
    this.punchTime = 0;
    this.lookTarget = new THREE.Vector2();
    this.phase = randRange(this.rng, 0, 6.28);
    this.walkAmount = 0;
    this.lids = [];
    this.head = this.bones.Head || null;
    this.torso = this.bones.Spine2 || null;
    this.accessories = [];
    this._buildAccessories({ apron, hat, vest, badge, cap, scarf });
    this.mats = {};
    this.play('idle', 0);
    this.mixer.update(randRange(this.rng, 0, 1.5));
    this.root.updateMatrixWorld(true);
  }

  _fitRestPose(targetHeight) {
    // Measure the actual starting/bind pose, before an AnimationMixer has
    // touched any bone.  Use root-local space so later placement or yaw cannot
    // change the fitting result.  This includes the selected clothing, hair,
    // eyes and shoes, rather than the GLB's body-only height metadata.
    const savedPosition = this.root.position.clone();
    const savedQuaternion = this.root.quaternion.clone();
    this.root.position.set(0, 0, 0);
    this.root.quaternion.identity();
    this.root.scale.setScalar(1);
    this.root.updateMatrixWorld(true);
    let minY = Infinity;
    let maxY = -Infinity;
    const point = this.root.position.clone();
    const restBones = new Map();
    const restMeshes = new Map();
    this.rig.traverse((object) => {
      if (object.isBone) restBones.set(object, object.matrixWorld.clone());
    });
    this.rig.traverse((mesh) => {
      if (!mesh.isSkinnedMesh || !mesh.visible) return;
      mesh.skeleton?.update();
      const positions = mesh.geometry.attributes.position;
      const bounds = {
        min: new THREE.Vector3(Infinity, Infinity, Infinity),
        max: new THREE.Vector3(-Infinity, -Infinity, -Infinity),
      };
      restMeshes.set(mesh, bounds);
      for (let i = 0; i < positions.count; i += 1) {
        point.fromBufferAttribute(positions, i);
        mesh.applyBoneTransform(i, point);
        mesh.localToWorld(point);
        // The root is at the identity during this measurement, so world space
        // is also the character's local space. Keep this bind-pose data for
        // bone-attached optional clothing without sampling again later.
        bounds.min.min(point);
        bounds.max.max(point);
        minY = Math.min(minY, point.y);
        maxY = Math.max(maxY, point.y);
      }
    });
    this._restBoneWorld = restBones;
    this._restMeshBounds = restMeshes;
    this.root.position.copy(savedPosition);
    this.root.quaternion.copy(savedQuaternion);
    if (!Number.isFinite(minY) || !Number.isFinite(maxY) || maxY - minY < 0.01) {
      this.root.updateMatrixWorld(true);
      return;
    }
    const restHeight = maxY - minY;
    const rootScale = targetHeight / restHeight;
    this.root.scale.setScalar(rootScale);
    // The measurement was made at unit root scale.  A local rig translation
    // is scaled by root just like the vertices, putting the soles at Y=0.
    this.rig.position.y -= minY;
    this.restBounds = { minY, maxY, height: restHeight, targetHeight, rootScale };
    this.root.updateMatrixWorld(true);
  }

  _groundMeshes() {
    if (this._groundMeshCache) return this._groundMeshCache;
    const meshes = [];
    this.rig.traverse((mesh) => {
      if (mesh.isSkinnedMesh && mesh.visible && mesh.name.toLowerCase().includes('shoe')) meshes.push(mesh);
    });
    // Every supplied outfit has shoes.  Retain a body-mesh fallback for a
    // custom source pack rather than silently skipping ground validation.
    if (!meshes.length) {
      this.rig.traverse((mesh) => {
        if (mesh.isSkinnedMesh && mesh.visible) meshes.push(mesh);
      });
    }
    this._groundMeshCache = meshes;
    return meshes;
  }

  _measureGroundMin() {
    let minY = Infinity;
    const point = this.root.position.clone();
    for (const mesh of this._groundMeshes()) {
      mesh.skeleton?.update();
      const positions = mesh.geometry.attributes.position;
      for (let i = 0; i < positions.count; i += 1) {
        point.fromBufferAttribute(positions, i);
        mesh.applyBoneTransform(i, point);
        mesh.localToWorld(point);
        minY = Math.min(minY, point.y);
      }
    }
    return minY;
  }

  _calibrateGroundOffsets() {
    const cached = this.base.groundOffsetCache?.get(this.outfit);
    if (cached) {
      this.clipGroundOffsets = { ...cached };
      return;
    }
    const names = ['Idle_Loop', 'Walk_Loop', 'Jog_Fwd_Loop', 'Sprint_Loop', 'Punch_Jab', 'Sitting_Idle_Loop', 'Idle_Talking_Loop'];
    const baseY = this.rig.position.y;
    const savedPosition = this.root.position.clone();
    const savedQuaternion = this.root.quaternion.clone();
    this.root.position.set(0, 0, 0);
    this.root.quaternion.identity();
    this.root.updateMatrixWorld(true);
    for (const name of names) {
      const action = this.actions[name];
      if (!action) continue;
      this.mixer.stopAllAction();
      action.reset();
      action.play();
      action.setEffectiveWeight(1);
      let minY = Infinity;
      const duration = action.getClip().duration;
      // A coarse sample can miss the lowest shoe vertex between animation
      // keys.  Dense sampling is done once per character, not every frame.
      for (let i = 0; i <= 32; i += 1) {
        this.mixer.setTime(duration * i / 32);
        this.root.updateMatrixWorld(true);
        minY = Math.min(minY, this._measureGroundMin());
      }
      if (Number.isFinite(minY)) this.clipGroundOffsets[name] = Math.max(0, -minY / Math.abs(this.root.scale.y));
    }
    this.mixer.stopAllAction();
    this.rig.position.y = baseY;
    this.root.position.copy(savedPosition);
    this.root.quaternion.copy(savedQuaternion);
    this.root.updateMatrixWorld(true);
    this.base.groundOffsetCache?.set(this.outfit, { ...this.clipGroundOffsets });
  }

  dress(outfit, look) {
    this.outfit = outfit;
    for (const object of this.outfitMeshes) {
      const parts = object.name.split('__');
      const visible = parts[1] === outfit;
      object.visible = visible;
      if (!visible) continue;
      const part = parts[2];
      const color = part === 'bottom' ? look.pants : part === 'top' ? look.shirt : undefined;
      object.material = asMaterialArray(object.material).map((source) => materialFor(
        this.assets, source, color, color === undefined ? 'source' : 'cloth',
      ));
      if (object.material.length === 1) object.material = object.material[0];
    }
    if (this.bodyMesh) {
      const variant = this.base.bodyVariants.variants[outfit];
      if (variant) this.bodyMesh.geometry = variant;
      this.bodyMesh.material = asMaterialArray(this.bodyMesh.material).map((source) => materialFor(
        this.assets, source, look.skin, 'skin',
      ));
      if (this.bodyMesh.material.length === 1) this.bodyMesh.material = this.bodyMesh.material[0];
    }

    const hairStyles = { short: 0, long: this.gender === 'f' ? 0 : 3, bun: this.gender === 'f' ? 3 : 3, curly: 2, ponytail: 1 };
    const hairIndex = look.hairIndex ?? hairStyles[look.hairStyle] ?? (look.seed % Math.max(1, this.hairMeshes.length));
    for (const object of this.hairMeshes) {
      const index = Number(object.name.split('__')[1]);
      const visible = index === hairIndex;
      object.visible = visible;
      if (visible) {
        object.material = asMaterialArray(object.material).map((source) => materialFor(
          this.assets, source, look.hair, 'hair',
        ));
        if (object.material.length === 1) object.material = object.material[0];
      }
    }
    for (const object of this.beardMeshes) {
      object.visible = Boolean(look.beard);
      if (object.visible) {
        object.material = asMaterialArray(object.material).map((source) => materialFor(
          this.assets, source, look.hair, 'hair',
        ));
        if (object.material.length === 1) object.material = object.material[0];
      }
    }
    // Brows and lashes use the hair colour, while the scanned eyes keep their
    // own texture and remain untouched.
    this.rig.traverse((object) => {
      if (!object.isMesh || !['brows', 'lashes'].includes(object.name)) return;
      object.material = asMaterialArray(object.material).map((source) => materialFor(
        this.assets, source, look.hair, 'hair',
      ));
      if (object.material.length === 1) object.material = object.material[0];
    });
    this._groundMeshCache = null;
  }

  _restPartBounds(prefix, excludeShoes = false) {
    const combined = {
      min: new THREE.Vector3(Infinity, Infinity, Infinity),
      max: new THREE.Vector3(-Infinity, -Infinity, -Infinity),
    };
    let found = false;
    for (const [mesh, bounds] of this._restMeshBounds || []) {
      if (!mesh.name.startsWith(prefix)) continue;
      if (excludeShoes && mesh.name.toLowerCase().includes('shoe')) continue;
      combined.min.min(bounds.min);
      combined.max.max(bounds.max);
      found = true;
    }
    return found ? combined : null;
  }

  _restBonePosition(name) {
    const matrix = this._restBoneWorld?.get(this.bones[name]);
    return matrix ? new THREE.Vector3().setFromMatrixPosition(matrix) : new THREE.Vector3();
  }

  _attachRestGroup(boneName, group) {
    const bone = this.bones[boneName];
    const rest = this._restBoneWorld?.get(bone);
    if (!bone || !rest) return false;
    // Children are authored in the character's bind-pose local coordinates.
    // This inverse rest transform makes the group follow the bone's subsequent
    // animation delta while retaining those authored positions and sizes.
    rest.clone().invert().decompose(group.position, group.quaternion, group.scale);
    bone.add(group);
    group.traverse((object) => {
      if (!object.isMesh) return;
      object.castShadow = true;
      object.receiveShadow = true;
      object.frustumCulled = false;
    });
    this.accessories.push(group);
    return true;
  }

  _buildAccessories({ apron, hat, vest, badge, cap, scarf }) {
    if (![apron, hat, vest, badge, cap, scarf].some((value) => value !== null && value !== undefined)) return;
    const unit = clamp((this.restBounds?.height || 1.78) / 1.78, 0.75, 1.25);
    const torso = this._restBonePosition('Spine2');
    const neck = this._restBonePosition('Neck');
    const head = this._restBonePosition('Head');
    const top = this._restPartBounds(`outfit__${this.outfit}__`, true);
    const hair = this._restPartBounds('hair__');
    const frontZ = top ? top.max.z : torso.z + 0.14 * unit;
    const backZ = top ? top.min.z : torso.z - 0.12 * unit;
    const material = (color, roughness = 0.82, metalness = 0) => new THREE.MeshStandardMaterial({
      color, roughness, metalness,
    });
    const rounded = (w, h, d, r = 0.008 * unit) => new RoundedBoxGeometry(
      Math.max(0.001, w), Math.max(0.001, h), Math.max(0.001, d), 2,
      Math.min(r, w * 0.2, h * 0.2, d * 0.2),
    );
    const add = (group, geometry, mat, position, rotation = null) => {
      const object = new THREE.Mesh(geometry, mat);
      object.position.copy(position);
      if (rotation) object.rotation.set(...rotation);
      group.add(object);
      return object;
    };
    const vector = (x, y, z) => new THREE.Vector3(x, y, z);

    if (vest !== null && vest !== undefined) {
      const group = new THREE.Group();
      group.name = 'realistic-vest';
      const mat = material(vest, 0.58, 0.08);
      const stripeMat = material(0xd7dee4, 0.32, 0.15);
      const width = 0.30 * unit;
      const height = 0.34 * unit;
      const centerY = torso.y - 0.10 * unit;
      const depth = Math.max(0.16 * unit, frontZ - backZ);
      add(group, rounded(width, height, 0.018 * unit), mat,
        vector(torso.x, centerY, frontZ + 0.009 * unit));
      add(group, rounded(width, height, 0.018 * unit), mat,
        vector(torso.x, centerY, backZ - 0.009 * unit));
      for (const side of [-1, 1]) {
        add(group, rounded(0.018 * unit, height, depth), mat,
          vector(torso.x + side * width * 0.5, centerY, (frontZ + backZ) * 0.5));
      }
      for (const offset of [-0.065, 0.065]) {
        add(group, rounded(width * 0.92, 0.025 * unit, 0.008 * unit, 0.003 * unit), stripeMat,
          vector(torso.x, centerY + offset * unit, frontZ + 0.022 * unit));
      }
      if (badge !== null && badge !== undefined) {
        add(group, rounded(0.065 * unit, 0.045 * unit, 0.012 * unit, 0.004 * unit),
          material(badge, 0.28, 0.65),
          vector(torso.x - 0.09 * unit, centerY + 0.08 * unit, frontZ + 0.03 * unit));
      }
      this._attachRestGroup('Spine2', group);
    }

    if (apron !== null && apron !== undefined) {
      const group = new THREE.Group();
      group.name = 'realistic-apron';
      const mat = material(apron, 0.92);
      const width = 0.25 * unit;
      const height = 0.46 * unit;
      const centerY = torso.y - 0.22 * unit;
      add(group, rounded(width, height, 0.018 * unit), mat,
        vector(torso.x, centerY, frontZ + 0.025 * unit));
      for (const side of [-1, 1]) {
        add(group, rounded(0.025 * unit, 0.28 * unit, 0.014 * unit, 0.004 * unit), mat,
          vector(torso.x + side * 0.075 * unit, torso.y + 0.015 * unit, frontZ + 0.018 * unit));
      }
      this._attachRestGroup('Spine2', group);
    }

    if (scarf !== null && scarf !== undefined) {
      const group = new THREE.Group();
      group.name = 'realistic-scarf';
      const mat = material(scarf, 0.95);
      add(group, new THREE.TorusGeometry(0.075 * unit, 0.022 * unit, 8, 20), mat,
        vector(neck.x, neck.y + 0.015 * unit, neck.z + 0.015 * unit), [Math.PI / 2, 0, 0]);
      add(group, rounded(0.085 * unit, 0.22 * unit, 0.018 * unit), mat,
        vector(neck.x + 0.025 * unit, neck.y - 0.11 * unit, neck.z + 0.105 * unit));
      this._attachRestGroup('Spine2', group);
    }

    const capColor = cap !== null && cap !== undefined ? cap : hat;
    if (capColor !== null && capColor !== undefined) {
      const group = new THREE.Group();
      group.name = 'realistic-cap';
      const mat = material(capColor, 0.76);
      const topY = hair ? hair.max.y : Math.max(head.y + 0.22 * unit, this.restBounds?.maxY || head.y + 0.22 * unit);
      const centerX = hair ? (hair.min.x + hair.max.x) * 0.5 : head.x;
      const centerZ = hair ? (hair.min.z + hair.max.z) * 0.5 : head.z;
      const radiusX = clamp((hair ? hair.max.x - hair.min.x : 0.18 * unit) * 0.56, 0.07 * unit, 0.13 * unit);
      const radiusZ = clamp((hair ? hair.max.z - hair.min.z : 0.22 * unit) * 0.55, 0.08 * unit, 0.14 * unit);
      const baseY = topY - 0.075 * unit;
      const dome = add(group, new THREE.SphereGeometry(1, 16, 8, 0, Math.PI * 2, 0, Math.PI / 2), mat,
        vector(centerX, baseY, centerZ));
      dome.scale.set(radiusX, 0.075 * unit, radiusZ);
      add(group, rounded(0.17 * unit, 0.016 * unit, 0.12 * unit, 0.006 * unit), mat,
        vector(centerX, baseY + 0.008 * unit,
          (hair ? hair.max.z : head.z + 0.13 * unit) + 0.025 * unit));
      this._attachRestGroup('Head', group);
    }
  }

  setPose(pose) {
    this.pose = pose || 'idle';
  }

  play(name, fade = 0.16, speed = 1) {
    const clipName = CLIPS[name] || name;
    const action = this.actions[clipName];
    if (!action) return false;
    const isPunch = name === 'punch' || clipName === CLIPS.punch;
    // AnimationAction caches its effective time scale.  Updating only the
    // public timeScale property would leave speed changes frozen after the
    // first frame, so always go through setEffectiveTimeScale.
    if (this.currentName === name && (!isPunch || action.isRunning())) {
      action.setEffectiveTimeScale(speed);
      return true;
    }
    const previous = this.current;
    action.reset();
    action.setEffectiveWeight(1);
    action.setEffectiveTimeScale(speed);
    if (isPunch) {
      action.setLoop(THREE.LoopOnce, 1);
      action.clampWhenFinished = true;
    } else {
      action.setLoop(THREE.LoopRepeat, Infinity);
      action.clampWhenFinished = false;
    }
    action.play();
    if (previous && previous !== action) {
      if (fade > 0) action.crossFadeFrom(previous, fade, false);
      else previous.stop();
    }
    this.current = action;
    this.currentName = name;
    return true;
  }

  punch() {
    this.punchTime = 0.45;
    const action = this.actions[CLIPS.punch];
    this.punchRate = action ? action.getClip().duration / 0.45 : 1;
    this.play('punch', 0.05, this.punchRate);
  }

  update(dt, speed = 0, crouch = 0, t = 0, sprinting = null) {
    this.punchTime = Math.max(0, this.punchTime - dt);
    const moving = Math.abs(speed) > 0.08;
    // The player's ordinary walk is already about 3 m/s.  Use the actual
    // sprint intent instead of treating every fast walk as a jog.  NPCs pass
    // their chase state explicitly; the speed fallback keeps custom callers
    // compatible without changing the procedural Humanoid interface.
    const wantsRun = sprinting === null ? Math.abs(speed) > 3.8 : Boolean(sprinting);
    let desired = this.pose;
    if (desired === 'sleep') desired = 'sit';
    if (this.punchTime > 0) desired = 'punch';
    else if (desired === 'idle' || desired === 'walk' || desired === 'run') {
      // Re-evaluate both directions: a patrolling NPC can accelerate into a
      // chase without first returning to idle, and can slow back to walking.
      desired = moving ? (wantsRun ? 'run' : 'walk') : 'idle';
    }

    const locomotion = desired === 'walk' || desired === 'run';
    // Toe-contact measurements of the supplied retargeted takes put Walk at
    // about 1.0 m/s and Sprint at about 9.5 m/s at playback rate 1. Match the
    // stance speed to gameplay while retaining the authored Sprint take for
    // both player sprinting and NPC chases.
    const nominal = desired === 'run' ? 9.5 : 1.0;
    let rate = locomotion
      ? clamp(Math.abs(speed) / nominal, desired === 'run' ? 0.2 : 0.65, desired === 'run' ? 1.8 : 3.0) * this.gaitTempo
      : 1;
    if (desired === 'punch') rate = this.punchRate || 1;
    if (crouch > 0.5 && desired === 'walk') rate *= 0.82;
    this.play(desired, 0.14, rate);
    this.mixer.update(dt);

    // Crossfades blend two poses.  Blend their calibrated vertical offsets
    // with the same action weights, then apply the result after the mixer has
    // written the bones.  This avoids a visible step during walk/idle changes.
    let weightSum = 0;
    let offsetSum = 0;
    for (const action of Object.values(this.actions)) {
      if (!action.isRunning()) continue;
      const weight = action.getEffectiveWeight();
      if (weight <= 0) continue;
      offsetSum += (this.clipGroundOffsets[action.getClip().name] || 0) * weight;
      weightSum += weight;
    }
    const clipName = CLIPS[desired] || desired;
    const targetGroundOffset = weightSum > 0
      ? offsetSum / weightSum
      : (this.clipGroundOffsets[clipName] || 0);
    this.groundOffset = damp(this.groundOffset, targetGroundOffset, 24, dt);
    this.rig.position.y = this.baseRigY + this.groundOffset;
    this.walkAmount = damp(this.walkAmount, clamp(Math.abs(speed) / 1.4, 0, 1.6), 9, dt);
    this.phase += dt * (4.2 + Math.abs(speed) * 3.4) * this.gaitTempo;

    // AnimationMixer writes the bone every frame.  Add a small look rotation
    // after that write instead of accumulating it into the clip.
    if (this.head && (Math.abs(this.lookTarget.x) > 0.001 || Math.abs(this.lookTarget.y) > 0.001)) {
      const look = new THREE.Quaternion().setFromEuler(new THREE.Euler(
        this.lookTarget.y * 0.35, this.lookTarget.x * 0.45, 0, 'YXZ',
      ));
      this.head.quaternion.multiply(look);
    }
  }

  faceYaw(yaw) { this.root.rotation.y = yaw; }
}

export { prepareBase };
