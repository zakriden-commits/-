#!/usr/bin/env python3
"""Check the built-in Unity modules required by this project's C# sources."""
import json
import sys
from pathlib import Path

# CoreModule is always present in Unity. These are the non-core modules whose
# types are used by Assets/Scripts; keep this list aligned with the source.
REQUIRED_MODULES = {
    "com.unity.modules.animation": "Animator, Animation and AnimationClip",
    "com.unity.modules.audio": "AudioSource and AudioClip",
    "com.unity.modules.imgui": "GUI, GUIStyle and GUIContent",
    "com.unity.modules.physics": "Rigidbody, colliders and JointSpring",
    "com.unity.modules.vehicles": "WheelCollider",
}


def project_roots():
    root = Path(__file__).resolve().parents[2]
    roots = [root]
    nested = root / "Game"
    if (nested / "Packages" / "manifest.json").is_file():
        roots.append(nested)
    return roots


def main():
    failed = False
    for root in project_roots():
        path = root / "Packages" / "manifest.json"
        try:
            dependencies = json.loads(path.read_text(encoding="utf-8"))["dependencies"]
        except (OSError, ValueError, KeyError) as exc:
            print(f"ERROR {path}: {exc}")
            failed = True
            continue
        missing = [name for name in REQUIRED_MODULES if name not in dependencies]
        if missing:
            failed = True
            for name in missing:
                print(f"ERROR {path}: missing {name} ({REQUIRED_MODULES[name]})")
        else:
            print(f"OK {path}: {len(REQUIRED_MODULES)} required Unity modules present")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
