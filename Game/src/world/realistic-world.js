import * as THREE from 'three';

export function hasRealisticWorld(assets) {
  return Boolean(assets.models?.house && assets.models?.shop && assets.models?.apartment);
}

function normalizedClone(gltf, centerFootprint = true) {
  const model = gltf.scene.clone(true);
  model.updateMatrixWorld(true);
  const box = new THREE.Box3().setFromObject(model);
  if (box.isEmpty()) return model;
  const center = box.getCenter(new THREE.Vector3());
  if (centerFootprint) {
    model.position.x -= center.x;
    model.position.z -= center.z;
  }
  model.position.y -= box.min.y;
  model.updateMatrixWorld(true);
  return model;
}

function addBuilding(parent, gltf, { x, z, scale = 1, rotation = 0, name }) {
  const wrapper = new THREE.Group();
  wrapper.name = name || 'realistic-building';
  wrapper.add(normalizedClone(gltf));
  wrapper.position.set(x, 0, z);
  wrapper.rotation.y = rotation;
  wrapper.scale.setScalar(scale);
  wrapper.userData.realisticAsset = true;
  parent.add(wrapper);
  return wrapper;
}

/**
 * The playable house uses a separately prepared exterior mesh.  Its source
 * porch and static door leaf were removed during preparation; the authored
 * interior, animated door and collision layout remain the gameplay source of
 * truth.  The small +Z offset avoids coplanar flicker with the old wall.
 */
function addPlayableHouse(parent, gltf) {
  const model = gltf.scene.clone(true);
  model.name = 'realistic-playable-house-exterior';
  model.position.z = 0.18;
  model.userData.realisticAsset = true;
  model.traverse((object) => {
    if (!object.isMesh) return;
    object.castShadow = true;
    object.receiveShadow = true;
    const materials = Array.isArray(object.material) ? object.material : [object.material];
    for (const material of materials) {
      if (material) material.side = THREE.FrontSide;
    }
  });
  parent.add(model);
  return model;
}

/** A real traffic-light model with independently switchable lamp materials. */
export class TrafficLight {
  constructor(assets, position, rotation = 0) {
    this.group = normalizedClone(assets.models.trafficLight, false);
    this.group.name = 'realistic-traffic-light';
    this.group.position.copy(position);
    this.group.rotation.y = rotation;
    this.group.userData.realisticAsset = true;
    this.lamps = { red: [], amber: [], green: [] };
    const clones = new Map();
    this.group.traverse((object) => {
      if (!object.isMesh) return;
      object.castShadow = true;
      object.receiveShadow = true;
      // The source uses lamp_red for the countdown sign as well as for the
      // signal.  Only signals_* meshes participate in the light phase; the
      // sign must stay a static printed sign rather than becoming a red lamp.
      const isSignal = object.name.startsWith('signals');
      const materials = Array.isArray(object.material) ? object.material : [object.material];
      object.material = materials.map((source) => {
        if (!source) return source;
        const name = source.name?.toLowerCase() || '';
        const color = isSignal && name.includes('red') ? 'red'
          : isSignal && name.includes('amber') ? 'amber'
            : isSignal && name.includes('green') ? 'green' : null;
        if (!color) return source;
        // Each clone owns its lamp materials so one intersection cannot change
        // another intersection's phase.
        if (clones.has(source.uuid)) return clones.get(source.uuid);
        const material = source.clone();
        clones.set(source.uuid, material);
        const baseColor = material.color?.clone() || new THREE.Color(0xffffff);
        const offColor = baseColor.clone().multiplyScalar(0.1);
        material.userData.lampBaseColor = baseColor;
        material.userData.lampOffColor = offColor;
        material.emissive = new THREE.Color(color === 'red' ? 0xff1808 : color === 'amber' ? 0xff9b08 : 0x08ff38);
        material.emissiveIntensity = 0.01;
        material.needsUpdate = true;
        this.lamps[color].push(material);
        return material;
      });
      if (object.material.length === 1) object.material = object.material[0];
    });
    this.phase = 0;
    this.setPhase(0);
  }

  setPhase(phase) {
    this.phase = phase;
    const active = phase % 8 < 3 ? 'red' : phase % 8 < 5 ? 'green' : 'amber';
    for (const [name, materials] of Object.entries(this.lamps)) {
      for (const material of materials) {
        const on = name === active;
        material.emissiveIntensity = on ? 2.4 : 0.01;
        if (material.color && material.userData.lampBaseColor && material.userData.lampOffColor) {
          material.color.copy(on ? material.userData.lampBaseColor : material.userData.lampOffColor);
        }
      }
    }
    this.active = active;
  }

  update(dt) {
    this.setPhase((this.phase + dt) % 8);
  }
}

/**
 * Replace only the decorative facades.  The playable house and shop retain
 * their authored floors, walls, doors and collision shapes.
 */
export function addRealisticWorld(parent, assets, colliders) {
  const result = { buildings: [], trafficLights: [], playableHouse: null };
  if (!hasRealisticWorld(assets)) return result;
  if (assets.models.housePlayable) {
    result.playableHouse = addPlayableHouse(parent, assets.models.housePlayable);
  }
  const buildings = new THREE.Group();
  buildings.name = 'realistic-buildings';
  parent.add(buildings);

  // Neighbouring houses line the north sidewalk.  Their front (+Z) is aligned
  // with the existing house front at z=2; their footprints stay outside the
  // player's x=-6..4 interior.
  const houseFrontHalfDepth = 5.1645;
  for (const [x, scale] of [[-11, 0.72], [11, 0.78], [-20, 0.62], [21.5, 0.68], [-29, 0.62]]) {
    result.buildings.push(addBuilding(buildings, assets.models.house, {
      x, z: 2 - houseFrontHalfDepth * scale, scale, name: 'realistic-house',
    }));
  }

  // A row of textured shophouses closes the background behind the playable
  // house.  They are decorative and deliberately outside all walk routes.
  for (let i = 0; i < 7; i++) {
    const scale = 0.58 + (i % 2) * 0.05;
    result.buildings.push(addBuilding(buildings, assets.models.shop, {
      x: -19.2 + i * 6.4, z: -8 - 6.32 * scale, scale,
      name: 'realistic-shophouse',
    }));
  }
  result.buildings.push(addBuilding(buildings, assets.models.apartment, {
    x: 0, z: -23, scale: 0.35, name: 'realistic-apartment-block',
  }));
  result.buildings.push(addBuilding(buildings, assets.models.apartment, {
    x: 30, z: -20, scale: 0.25, name: 'realistic-apartment-block',
  }));

  if (assets.models.trafficLight) {
    for (const [x, z, rotation] of [[-5, 3.2, 0], [5, 12.8, Math.PI]]) {
      const light = new TrafficLight(assets, new THREE.Vector3(x, 0, z), rotation);
      parent.add(light.group);
      result.trafficLights.push(light);
      colliders?.addBox(x, z, 0.34, 0.34, 'trafficLight');
    }
  }
  return result;
}

