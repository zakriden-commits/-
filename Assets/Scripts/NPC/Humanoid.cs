using System;
using System.Collections.Generic;
using UnityEngine;

public enum HumanoidVariant
{
    Civilian,
    TaxiDriver,
    BusDriver,
    Fsb
}

/// <summary>
/// Humanoid visual with imported clip discovery and a bone-pose fallback.
/// The public gameplay surface is intentionally kept small and stable.
/// </summary>
public sealed class Humanoid : MonoBehaviour
{
    // Measured stance speeds of the retargeted source takes. Playback rate,
    // rather than gameplay velocity, is adjusted to keep feet from sliding.
    private const float WalkNominalSpeed = 1.0f;
    private const float RunNominalSpeed = 9.5f;
    private const float PunchDuration = 0.45f;

    public float Speed;
    public bool Running;
    public float PunchTime;
    public HumanoidVariant Variant = HumanoidVariant.Civilian;
    public GameObject Model { get; private set; }

    public bool Masked
    {
        get { return masked; }
        set
        {
            masked = value;
            UpdateAccessories();
        }
    }

    private bool masked;
    private bool built;
    private bool visible = true;
    private bool useAnimator;
    private bool useLegacyClips;
    private bool importedModel;
    private bool manualPose;
    private string manualPoseName;
    private string currentState = "idle";
    private float phase;
    private float punchRequested;
    private float punchPlaybackSpeed = 1f;
    private Animator animator;
    private Animation legacy;
    private readonly Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<Transform, Quaternion> restRotations = new Dictionary<Transform, Quaternion>();
    private readonly Dictionary<Transform, Vector3> restPositions = new Dictionary<Transform, Vector3>();
    private Transform hips;
    private Transform leftArm;
    private Transform rightArm;
    private Transform leftLeg;
    private Transform rightLeg;
    private GameObject balaclava;
    private GameObject whiteMask;
    private GameObject vest;

    private void Start()
    {
        Build();
    }

    public void Build()
    {
        if (built)
        {
            return;
        }
        built = true;
        string resourceKey = CharacterResourceKey();
        Model = ModelLibrary.SpawnCharacter(resourceKey, transform, 1.8f);
        importedModel = Model != null;
        if (!importedModel)
        {
            BuildFallback();
        }
        else
        {
            SetupImportedModel();
        }
        CacheBones();
        ConfigureVariant();
        PlayState("idle");
    }

    public void SetVisible(bool value)
    {
        visible = value;
        if (Model == null)
        {
            return;
        }
        foreach (Renderer renderer in Model.GetComponentsInChildren<Renderer>(true))
        {
            renderer.enabled = value;
        }
        UpdateAccessories();
    }

    public void Punch()
    {
        PunchTime = PunchDuration;
        punchRequested = PunchDuration;
        AnimationClip clip;
        punchPlaybackSpeed = clips.TryGetValue("punch", out clip) && clip.length > 0.01f
            ? clip.length / PunchDuration : 1f;
        PlayState("punch");
    }

    public void SetPose(string pose)
    {
        string requested = string.IsNullOrWhiteSpace(pose) ? string.Empty : pose.Trim().ToLowerInvariant();
        if (requested.Length == 0 || requested == "idle")
        {
            manualPose = false;
            manualPoseName = null;
            PlayState("idle");
            return;
        }
        manualPose = true;
        manualPoseName = requested;
        currentState = manualPoseName;
        UpdateAnimationSpeed();
        if (useAnimator && animator != null && animator.HasState(0, Animator.StringToHash(manualPoseName)))
        {
            animator.Play(manualPoseName, 0, 0f);
            return;
        }
        if (legacy != null)
        {
            legacy.Stop();
        }
        if (animator != null)
        {
            animator.enabled = false;
            useAnimator = false;
        }
    }

    public void SetVariant(HumanoidVariant variant)
    {
        if (Variant == variant)
        {
            if (built)
            {
                ConfigureVariant();
            }
            return;
        }
        Variant = variant;
        if (built)
        {
            ReloadModel();
        }
    }

    private void ReloadModel()
    {
        if (Model != null)
        {
            if (Application.isPlaying)
            {
                Destroy(Model);
            }
            else
            {
                DestroyImmediate(Model);
            }
        }
        Model = null;
        importedModel = false;
        useAnimator = false;
        useLegacyClips = false;
        manualPose = false;
        manualPoseName = null;
        currentState = "idle";
        animator = null;
        legacy = null;
        clips.Clear();
        restRotations.Clear();
        restPositions.Clear();
        hips = null;
        leftArm = null;
        rightArm = null;
        leftLeg = null;
        rightLeg = null;
        balaclava = null;
        whiteMask = null;
        vest = null;
        built = false;
        Build();
        SetVisible(visible);
    }

    private string CharacterResourceKey()
    {
        switch (Variant)
        {
            case HumanoidVariant.TaxiDriver:
                return "character_taxi";
            case HumanoidVariant.BusDriver:
                return "character_bus";
            case HumanoidVariant.Fsb:
                return "character_fsb";
            default:
                // Keep the original public resource key for civilians.
                return "character";
        }
    }

    private void SetupImportedModel()
    {
        animator = Model.GetComponentInChildren<Animator>(true);
        legacy = Model.GetComponent<Animation>();
        if (legacy == null)
        {
            legacy = Model.AddComponent<Animation>();
        }
        legacy.playAutomatically = false;

        var discovered = new List<AnimationClip>();
        foreach (Animation animation in Model.GetComponentsInChildren<Animation>(true))
        {
            if (animation.clip != null && !discovered.Contains(animation.clip))
            {
                discovered.Add(animation.clip);
            }
            foreach (AnimationState state in animation)
            {
                if (state.clip != null && !discovered.Contains(state.clip))
                {
                    discovered.Add(state.clip);
                }
            }
        }
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                if (clip != null && !discovered.Contains(clip))
                {
                    discovered.Add(clip);
                }
            }
        }
        AnimationClip[] resourceClips = Resources.LoadAll<AnimationClip>("Models/" + CharacterResourceKey());
        if (resourceClips.Length == 0)
        {
            resourceClips = Resources.LoadAll<AnimationClip>("Models");
        }
        foreach (AnimationClip clip in resourceClips)
        {
            if (clip != null && !discovered.Contains(clip))
            {
                discovered.Add(clip);
            }
        }

        string[] names = { "idle", "walk", "run", "punch", "sit", "arrest" };
        foreach (string name in names)
        {
            AnimationClip clip = FindClip(discovered, name);
            if (clip != null)
            {
                clips[name] = clip;
            }
        }

        bool humanRig = animator != null && animator.avatar != null && animator.avatar.isHuman;
        RuntimeAnimatorController controller = Resources.Load<RuntimeAnimatorController>("AnimatorControllers/Humanoid");
        if (animator != null && controller != null && humanRig)
        {
            animator.runtimeAnimatorController = controller;
            animator.enabled = true;
            useAnimator = true;
        }
        if (useAnimator)
        {
            if (legacy != null)
            {
                legacy.Stop();
            }
            return;
        }

        if (animator != null)
        {
            animator.enabled = false;
        }
        // Non-legacy humanoid clips must not be fed to the legacy Animation
        // component.  They are used by Animator after the editor setup, or by
        // the bone-pose fallback when no controller has been generated yet.
        if (humanRig)
        {
            return;
        }
        foreach (KeyValuePair<string, AnimationClip> pair in clips)
        {
            legacy.AddClip(pair.Value, pair.Key);
        }
        useLegacyClips = clips.Count > 0;
        if (useLegacyClips && clips.ContainsKey("idle"))
        {
            legacy.clip = clips["idle"];
            legacy.Play("idle");
        }
    }

    private static AnimationClip FindClip(List<AnimationClip> source, string name)
    {
        foreach (AnimationClip clip in source)
        {
            if (clip == null)
            {
                continue;
            }
            string clipName = clip.name.ToLowerInvariant();
            if (clipName == name || clipName.EndsWith("|" + name, StringComparison.Ordinal) ||
                clipName.EndsWith("@" + name, StringComparison.Ordinal) || clipName.EndsWith("_" + name, StringComparison.Ordinal))
            {
                return clip;
            }
        }
        AnimationClip resource = Resources.Load<AnimationClip>("Models/character@" + name);
        return resource;
    }

    private void BuildFallback()
    {
        Model = new GameObject("Character_fallback");
        Model.transform.SetParent(transform, false);
        Material skin = Art.Solid(new Color(0.65f, 0.48f, 0.34f, 1f));
        Material clothes = Art.Solid(new Color(0.16f, 0.25f, 0.38f, 1f));
        Material trousers = Art.Solid(new Color(0.08f, 0.09f, 0.12f, 1f));
        MeshLib.Capsule("Body", 0.24f, 0.82f, new Vector3(0f, 1.05f, 0f), clothes, Model.transform);
        MeshLib.Sphere("Head", 0.18f, new Vector3(0f, 1.62f, 0f), skin, Model.transform);
        leftArm = new GameObject("LeftArm").transform;
        leftArm.SetParent(Model.transform, false);
        leftArm.localPosition = new Vector3(-0.30f, 1.35f, 0f);
        MeshLib.Capsule("Left_arm_mesh", 0.075f, 0.62f, new Vector3(0f, -0.28f, 0f), clothes, leftArm);
        rightArm = new GameObject("RightArm").transform;
        rightArm.SetParent(Model.transform, false);
        rightArm.localPosition = new Vector3(0.30f, 1.35f, 0f);
        MeshLib.Capsule("Right_arm_mesh", 0.075f, 0.62f, new Vector3(0f, -0.28f, 0f), clothes, rightArm);
        leftLeg = new GameObject("LeftLeg").transform;
        leftLeg.SetParent(Model.transform, false);
        leftLeg.localPosition = new Vector3(-0.13f, 0.72f, 0f);
        MeshLib.Capsule("Left_leg_mesh", 0.09f, 0.68f, new Vector3(0f, -0.32f, 0f), trousers, leftLeg);
        rightLeg = new GameObject("RightLeg").transform;
        rightLeg.SetParent(Model.transform, false);
        rightLeg.localPosition = new Vector3(0.13f, 0.72f, 0f);
        MeshLib.Capsule("Right_leg_mesh", 0.09f, 0.68f, new Vector3(0f, -0.32f, 0f), trousers, rightLeg);
        hips = Model.transform;
    }

    private void CacheBones()
    {
        if (Model == null)
        {
            return;
        }
        foreach (Transform bone in Model.GetComponentsInChildren<Transform>(true))
        {
            string name = bone.name.ToLowerInvariant();
            if (name.Contains("hips") && hips == null)
            {
                hips = bone;
            }
            if (name.Contains("leftarm") && leftArm == null)
            {
                leftArm = bone;
            }
            if (name.Contains("rightarm") && rightArm == null)
            {
                rightArm = bone;
            }
            if ((name.Contains("leftupleg") || name.Contains("leftleg")) && leftLeg == null)
            {
                leftLeg = bone;
            }
            if ((name.Contains("rightupleg") || name.Contains("rightleg")) && rightLeg == null)
            {
                rightLeg = bone;
            }
            if (!restRotations.ContainsKey(bone))
            {
                restRotations[bone] = bone.localRotation;
                restPositions[bone] = bone.localPosition;
            }
        }
    }

    private void ConfigureVariant()
    {
        if (Model == null)
        {
            return;
        }
        masked = Variant == HumanoidVariant.Fsb;
        // Variant colours and FSB/taxi/bus equipment are authored in the FBX.
        // Tinting every material here would destroy the palette texture, and
        // static runtime copies would not follow the skeleton.
        if (!importedModel)
        {
            CreateAccessories();
        }
        UpdateAccessories();
    }

    private void CreateAccessories()
    {
        if (balaclava != null || Model == null || importedModel || Variant != HumanoidVariant.Fsb)
        {
            return;
        }
        Material dark = Art.Solid(new Color(0.025f, 0.03f, 0.04f, 1f));
        Material white = Art.Solid(new Color(0.92f, 0.92f, 0.88f, 1f));
        balaclava = MeshLib.Sphere("Balaclava", 0.20f, new Vector3(0f, 1.62f, 0f), dark, Model.transform);
        whiteMask = MeshLib.Box("White_mask", new Vector3(0.25f, 0.16f, 0.055f),
            new Vector3(0f, 1.61f, 0.18f), white, Model.transform);
        vest = MeshLib.Box("FSB_vest", new Vector3(0.52f, 0.58f, 0.30f),
            new Vector3(0f, 1.08f, 0f), dark, Model.transform);
    }

    private void UpdateAccessories()
    {
        bool show = visible && masked;
        if (importedModel && Model != null)
        {
            // These meshes are skinned to mixamorig:Head/Spine2 in the FBX.
            // Toggling their GameObjects preserves that deformation and avoids
            // creating a second, stationary mask or vest.
            foreach (Transform child in Model.GetComponentsInChildren<Transform>(true))
            {
                string name = child.name.ToLowerInvariant();
                bool accessory = name.Contains("balaclava") || name.Contains("white_mask") ||
                    name.Contains("fsb_vest") || name.Contains("fsb_white_mask");
                if (accessory)
                {
                    child.gameObject.SetActive(show);
                }
            }
        }
        if (balaclava != null)
        {
            balaclava.SetActive(show);
        }
        if (whiteMask != null)
        {
            whiteMask.SetActive(show);
        }
        if (vest != null)
        {
            vest.SetActive(show);
        }
    }

    private void Update()
    {
        if (!built)
        {
            Build();
        }
        PunchTime = Mathf.Max(0f, PunchTime - Time.deltaTime);
        punchRequested = Mathf.Max(0f, punchRequested - Time.deltaTime);
        float nominalSpeed = Running ? RunNominalSpeed : WalkNominalSpeed;
        float gaitRate = Mathf.Clamp(Mathf.Abs(Speed) / nominalSpeed, 0.5f, 3f);
        phase += Time.deltaTime * (Running ? 10.47f : 6.283f) * gaitRate;
        UpdateAnimationSpeed();

        if (manualPose)
        {
            if (useAnimator)
            {
                UpdateAnimator();
            }
            else
            {
                ApplyManualPose();
            }
            return;
        }
        string desired = PunchTime > 0f ? "punch" : Running && Speed > 0.15f ? "run" : Speed > 0.15f ? "walk" : "idle";
        if (desired != currentState)
        {
            PlayState(desired);
        }
        if (useAnimator)
        {
            UpdateAnimator();
        }
        else if (!useLegacyClips || !HasClip(currentState))
        {
            AnimateBones();
        }
    }

    private void PlayState(string state)
    {
        currentState = state;
        UpdateAnimationSpeed();
        if (state == "sit" || state == "arrest")
        {
            SetPose(state);
            return;
        }
        if (useAnimator && animator != null)
        {
            if (animator.HasState(0, Animator.StringToHash(state)))
            {
                animator.Play(state, 0, 0f);
            }
            SetAnimatorFloat("Speed", Mathf.Clamp01(Mathf.Abs(Speed) / 6f));
            SetAnimatorBool("Running", Running);
            if (state == "punch")
            {
                SetAnimatorTrigger("Punch");
            }
            return;
        }
        if (useLegacyClips && legacy != null && clips.ContainsKey(state))
        {
            legacy.Stop();
            legacy.Play(state);
        }
        else if (useLegacyClips && legacy != null)
        {
            legacy.Stop();
        }
    }

    private bool HasClip(string state)
    {
        return clips.ContainsKey(state);
    }

    private void UpdateAnimationSpeed()
    {
        float target = 1f;
        if (currentState == "walk")
        {
            target = Mathf.Clamp(Mathf.Abs(Speed) / WalkNominalSpeed, 0.65f, 3f);
        }
        else if (currentState == "run")
        {
            target = Mathf.Clamp(Mathf.Abs(Speed) / RunNominalSpeed, 0.2f, 1.8f);
        }
        else if (currentState == "punch")
        {
            target = Mathf.Max(0.1f, punchPlaybackSpeed);
        }
        if (useAnimator && animator != null)
        {
            animator.speed = target;
        }
        if (useLegacyClips && legacy != null)
        {
            AnimationState state = legacy[currentState];
            if (state != null)
            {
                state.speed = target;
            }
        }
    }

    private void UpdateAnimator()
    {
        UpdateAnimationSpeed();
        SetAnimatorFloat("Speed", Mathf.Clamp01(Mathf.Abs(Speed) / 6f));
        SetAnimatorBool("Running", Running);
        if (punchRequested > 0.43f)
        {
            SetAnimatorTrigger("Punch");
        }
    }

    private void SetAnimatorFloat(string name, float value)
    {
        if (animator == null)
        {
            return;
        }
        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.name == name && parameter.type == AnimatorControllerParameterType.Float)
            {
                animator.SetFloat(name, value);
                return;
            }
        }
    }

    private void SetAnimatorBool(string name, bool value)
    {
        if (animator == null)
        {
            return;
        }
        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.name == name && parameter.type == AnimatorControllerParameterType.Bool)
            {
                animator.SetBool(name, value);
                return;
            }
        }
    }

    private void SetAnimatorTrigger(string name)
    {
        if (animator == null)
        {
            return;
        }
        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.name == name && parameter.type == AnimatorControllerParameterType.Trigger)
            {
                animator.SetTrigger(name);
                return;
            }
        }
    }

    private void ApplyManualPose()
    {
        if (hips != null && restPositions.ContainsKey(hips))
        {
            hips.localPosition = restPositions[hips] + (manualPoseName == "sit" ? new Vector3(0f, -0.15f, 0f) : Vector3.zero);
        }
        if (manualPoseName == "sit")
        {
            RotateBone(leftLeg, -75f);
            RotateBone(rightLeg, -75f);
            RotateBone(leftArm, -35f);
            RotateBone(rightArm, -35f);
        }
        else
        {
            RotateBone(leftArm, -75f);
            RotateBone(rightArm, -75f);
            RotateBone(leftLeg, 0f);
            RotateBone(rightLeg, 0f);
        }
    }

    private void AnimateBones()
    {
        float swing = Mathf.Sin(phase) * (Speed > 0.15f ? (Running ? 0.75f : 0.45f) : 0.03f);
        RotateBone(leftLeg, swing * 55f);
        RotateBone(rightLeg, -swing * 55f);
        RotateBone(leftArm, -swing * 45f);
        RotateBone(rightArm, swing * 45f);
        if (PunchTime > 0f && rightArm != null && restRotations.ContainsKey(rightArm))
        {
            float amount = Mathf.Sin((1f - PunchTime / PunchDuration) * Mathf.PI);
            rightArm.localRotation = restRotations[rightArm] * Quaternion.Euler(-90f * amount, 0f, 0f);
        }
        if (hips != null && restPositions.ContainsKey(hips))
        {
            hips.localPosition = restPositions[hips] + new Vector3(0f, Mathf.Abs(Mathf.Sin(phase)) * 0.025f * (Speed > 0.15f ? 1f : 0f), 0f);
        }
    }

    private void RotateBone(Transform bone, float x)
    {
        if (bone != null && restRotations.ContainsKey(bone))
        {
            bone.localRotation = restRotations[bone] * Quaternion.Euler(x, 0f, 0f);
        }
    }
}
