using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crownfall.Presentation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

public static partial class MedievalFinalIntegration
{
    const string FinalArt = Output + "/FirstRelease";
    const string ArchivedCatalog = Output + "/Editor/DeferredFirstRelease.asset";
    static readonly string[] Wildlife = { "ANI_002_", "ANI_003_", "ANI_006_", "ANI_007_", "ANI_008_" };

    enum GripStyle { Sword, Greatsword, Spear, Pike, Bow, Crossbow }

    readonly struct GripProfile
    {
        public readonly GripStyle Style;
        public readonly Vector3 Handle, Foregrip, String, Forward, Up;
        public bool HeldLeft => Style == GripStyle.Bow || Style == GripStyle.Crossbow;

        public GripProfile(Transform model, GripStyle style)
        {
            Style = style;
            var bounds = EquipmentBounds(model);
            var axis = LongAxis(bounds.size);
            var leather = MaterialCenter(model, "Leather");
            var metalTip = MaterialCenter(model, "SteelEdge") ?? MaterialCenter(model, "Steel");
            Handle = leather ?? Vector3.zero;
            String = MaterialCenter(model, "String") ?? bounds.center;
            Foregrip = Handle;
            if (style == GripStyle.Bow)
            {
                if (!leather.HasValue || (String - Handle).sqrMagnitude < .000001f)
                    throw new InvalidOperationException("Missing bow grip or string material on " + model.name);
                Up = axis;
                Forward = Vector3.ProjectOnPlane(Handle - String, Up).normalized;
            }
            else if (style == GripStyle.Crossbow)
            {
                axis = bounds.size.y >= bounds.size.z ? Vector3.up : Vector3.forward;
                if (Vector3.Dot(bounds.center - Handle, axis) < 0) axis = -axis;
                Forward = axis;
                Up = Vector3.ProjectOnPlane(bounds.center - Handle, Forward).normalized;
                Foregrip = Vector3.ProjectOnPlane(bounds.center - Handle, Up) + Handle;
            }
            else
            {
                if (!metalTip.HasValue) throw new InvalidOperationException("No blade/head material on " + model.name);
                if (Vector3.Dot(metalTip.Value - Handle, axis) < 0) axis = -axis;
                Forward = axis;
                Up = Vector3.ProjectOnPlane(Vector3.forward, Forward).normalized;
            }
            if (Up.sqrMagnitude < .1f) Up = Vector3.ProjectOnPlane(Vector3.up, Forward).normalized;
            if (Forward.sqrMagnitude < .1f || Up.sqrMagnitude < .1f)
                throw new InvalidOperationException("Cannot establish weapon axes for " + model.name);
        }
    }

    static Vector3 LongAxis(Vector3 size) => size.x > size.y && size.x > size.z ? Vector3.right :
        size.y >= size.z ? Vector3.up : Vector3.forward;

    static bool DeferFirstRelease(string id) =>
        Wildlife.Any(prefix => id.StartsWith(prefix, StringComparison.Ordinal)) ||
        id == "Male_Harvesting" || id == "Female_Harvesting";

    static void ConfigureAvailability(MedievalAssetCatalog catalog)
    {
        Directory.CreateDirectory(Output + "/Editor");
        AssetDatabase.Refresh();
        var archive = AssetDatabase.LoadAssetAtPath<MedievalAssetCatalog>(ArchivedCatalog);
        if (!archive)
        {
            archive = ScriptableObject.CreateInstance<MedievalAssetCatalog>();
            AssetDatabase.CreateAsset(archive, ArchivedCatalog);
        }
        foreach (var entry in catalog.entries.Where(e => DeferFirstRelease(e.id)).ToArray())
        {
            archive.entries.RemoveAll(e => e.id == entry.id);
            archive.entries.Add(entry);
        }
        catalog.entries.RemoveAll(e => DeferFirstRelease(e.id));
        catalog.deferredAssetIds = archive.entries.Select(e => e.id).OrderBy(i => i, StringComparer.Ordinal).ToArray();
        catalog.firstRelease = true;
        EditorUtility.SetDirty(archive);
        EditorUtility.SetDirty(catalog);
    }

    [MenuItem("Crownfall/Medieval Assets/08 - Final First-Release Corrections")]
    public static void ApplyFirstRelease()
    {
        Directory.CreateDirectory(FinalArt);
        AssetDatabase.Refresh();
        var catalog = AssetDatabase.LoadAssetAtPath<MedievalAssetCatalog>(Output + "/Catalog.asset");
        if (!catalog) throw new InvalidOperationException("The existing medieval catalog is required.");
        paths = AssetDatabase.FindAssets("t:Model", new[] { Root }).Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p.Contains("/BulkLibrary/")).ToArray();

        foreach (var entry in catalog.entries.Where(e => e.category == "Military" && !e.id.Contains("Cavalry")))
            CorrectMilitaryGrips(entry);
        ReplaceHunting(catalog, false);
        ReplaceHunting(catalog, true);
        ConfigureAvailability(catalog);
        AssetDatabase.SaveAssets();
        Debug.Log($"Patch 01.4B.24: {catalog.entries.Count} active, {catalog.deferredAssetIds.Length} archived.");
    }

    static (GripStyle style, string name) Classify(string id)
    {
        if (id.Contains("Crossbow")) return (GripStyle.Crossbow, "WPN_009_Crossbow");
        if (id.Contains("Longbow")) return (GripStyle.Bow, "WPN_008_LongBow");
        if (id.Contains("Archer")) return (GripStyle.Bow, "WPN_007_ShortBow");
        if (id.Contains("Pikeman")) return (GripStyle.Pike, "WPN_005_Pike");
        if (id.Contains("Spearman")) return (GripStyle.Spear, "WPN_004_Spear");
        if (id.Contains("RoyalGuard")) return (GripStyle.Greatsword, "WPN_003_GreatSword");
        return (GripStyle.Sword, "WPN_001_ShortSword");
    }

    static void CorrectMilitaryGrips(MedievalAssetCatalog.Entry entry)
    {
        var path = AssetDatabase.GetAssetPath(entry.prefab);
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var animator = root.GetComponentsInChildren<Animator>().First(a => a.isHuman && a.runtimeAnimatorController);
            var (style, name) = Classify(entry.id);
            var weapon = animator.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
            if (!weapon) throw new InvalidOperationException($"Missing {name} on {entry.id}");
            var sourceWeapon = AssetDatabase.LoadAssetAtPath<GameObject>(Find(name)).transform;
            var profile = new GripProfile(sourceWeapon, style);
            if(style==GripStyle.Bow)InstallDrawString(sourceWeapon,weapon,profile);
            var machine = ((AnimatorController)animator.runtimeAnimatorController).layers[0].stateMachine;
            foreach (var state in machine.states.Select(s => s.state))
            {
                bool combat = state.name.StartsWith("Attack", StringComparison.Ordinal);
                if (!(state.name == "Idle" || state.name == "Walk" || state.name == "Run" || combat)) continue;
                var source = OriginalMilitaryMotion(entry.id, state, combat);
                state.motion = CalibrateClip(animator, weapon, profile, source, entry.id, state.name, combat, false);
                EditorUtility.SetDirty(state);
            }
            // Use the same calibrated held prop outside those states; shields are untouched.
            var idle = machine.states.Select(s => s.state).First(s => s.name == "Idle");
            ApplyIdleGrip(animator, weapon, (AnimationClip)idle.motion);
            if (!PrefabUtility.SaveAsPrefabAsset(root, path)) throw new IOException("Could not save " + entry.id);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static AnimationClip OriginalMilitaryMotion(string id, AnimatorState state, bool combat)
    {
        var current = state.motion as AnimationClip;
        if (current && !AssetDatabase.GetAssetPath(current).StartsWith(FinalArt + "/", StringComparison.Ordinal)) return current;
        if (id.Contains("Crossbow") && combat || id.Contains("Pikeman") && combat)
            return AssetDatabase.LoadAssetAtPath<AnimationClip>(CombatOutput + "/" + state.name + ".anim");
        var family = combat && id != "Infantry_01_Rigged" ? MilitaryFamily(id) : "Swordsman";
        return Clips(paths.First(p => p.EndsWith("/Military/" + family + "/" + state.name + ".fbx", StringComparison.Ordinal)))
            .First(c => c.humanMotion);
    }

    static Vector3 Palm(Animator animator, bool left)
    {
        var wrist = animator.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
        var finger = animator.GetBoneTransform(left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
        return finger ? Vector3.Lerp(wrist.position, finger.position, .58f) : wrist.position;
    }

    static Vector3 ThumbDirection(Animator animator, Vector3 fallback)
    {
        var index = animator.GetBoneTransform(HumanBodyBones.RightIndexProximal);
        var little = animator.GetBoneTransform(HumanBodyBones.RightLittleProximal);
        var direction = index && little ? index.position - little.position : fallback;
        return direction.sqrMagnitude > .00001f ? direction.normalized : fallback;
    }

    static bool PoseWeapon(Animator rig, Transform weapon, GripProfile profile, float phase, bool attack, bool hunt)
    {
        var left = new Arm(rig, true);
        var right = new Arm(rig, false);
        var shoulder = (left.Upper.position + right.Upper.position) * .5f;
        var across = (right.Upper.position - left.Upper.position).normalized;
        var forward = Vector3.Cross(across, Vector3.up).normalized;
        var aim = forward;
        var up = Vector3.up;
        var grip = profile.Handle;
        bool solve = false;
        if (profile.Style == GripStyle.Sword || profile.Style == GripStyle.Greatsword)
        {
            // The thumb-side of the animated fist is the blade exit, independent of FBX axes.
            aim = ThumbDirection(rig, (right.Hand.position - right.Lower.position).normalized);
            up = right.Hand.position - right.Lower.position;
            if (profile.Style == GripStyle.Greatsword && attack)
            {
                left.Reach(Palm(rig, false) - aim * .10f - (Palm(rig,true)-left.Hand.position), -Vector3.up - across * .25f);
                solve = true;
            }
        }
        else if (profile.Style == GripStyle.Spear || profile.Style == GripStyle.Pike)
        {
            aim = (forward + Vector3.up * (attack ? .025f : .78f)).normalized;
            if (attack)
            {
                left.Reach(Palm(rig, false) + aim * .31f - (Palm(rig,true)-left.Hand.position), -Vector3.up - across * .32f);
                solve = true;
            }
        }
        else if (profile.Style == GripStyle.Bow)
        {
            if (hunt) forward = Vector3.forward;
            aim = (forward + Vector3.up * (attack ? .03f : -.30f)).normalized;
            if (attack)
            {
                float raise = Mathf.SmoothStep(0, 1, phase / .22f) * (1 - Mathf.SmoothStep(0, 1, (phase - .82f) / .18f));
                var supported = shoulder + forward * .49f - across * .13f - Vector3.up * .12f;
                left.Reach(Vector3.Lerp(left.Hand.position, supported, raise), -Vector3.up - across * .35f);
                solve = true;
            }
        }
        else
        {
            grip = profile.Foregrip;
            float originalPitch = Vector3.Dot(weapon.TransformDirection(profile.Forward), Vector3.up);
            aim = (forward + Vector3.up * (attack ? Mathf.Clamp(originalPitch, -.65f, .20f) : -.25f)).normalized;
        }
        up = Vector3.ProjectOnPlane(up, aim).normalized;
        if (up.sqrMagnitude < .1f)up = Vector3.ProjectOnPlane(forward, aim).normalized;
        weapon.rotation = Quaternion.LookRotation(aim, up) *
            Quaternion.Inverse(Quaternion.LookRotation(profile.Forward, profile.Up));
        weapon.position = Palm(rig, profile.HeldLeft) - weapon.TransformVector(grip);

        if (profile.Style == GripStyle.Bow && attack)
        {
            float draw=DrawAmount(phase);
            float engage = Mathf.SmoothStep(0, 1, phase / .23f) * (1 - Mathf.SmoothStep(0, 1, (phase - .83f) / .17f));
            Vector3 stringHand = weapon.TransformPoint(profile.String) - aim * (.25f * draw) + Vector3.up * .02f;
            right.Reach(Vector3.Lerp(right.Hand.position, stringHand-(Palm(rig,false)-right.Hand.position), engage),
                -Vector3.up + across * .45f);
        }
        if (profile.Style == GripStyle.Crossbow && attack && phase < .38f)
        {
            right.Reach(weapon.TransformPoint(profile.Handle), -Vector3.up + across * .42f);
            solve = true;
        }
        return solve;
    }

    static bool ArmMuscle(string name) => name.Contains("Arm ") || name.Contains("Forearm ") ||
        name.Contains("Hand ") || name.Contains("Shoulder ");

    static float DrawAmount(float phase) => Mathf.SmoothStep(0, 1, (phase - .18f) / .45f) *
        (1 - Mathf.SmoothStep(0, 1, (phase - .70f) / .075f));

    static void InstallDrawString(Transform source,Transform weapon,GripProfile profile)
    {
        var original=source.GetComponentsInChildren<MeshRenderer>().First(r=>
            r.sharedMaterials.Any(m=>m&&m.name.Contains("String")));
        int slot=Array.FindIndex(original.sharedMaterials,m=>m&&m.name.Contains("String"));
        var oldMesh=original.GetComponent<MeshFilter>().sharedMesh;
        var bladePath=AnimationUtility.CalculateTransformPath(original.transform,source);
        var fitted=string.IsNullOrEmpty(bladePath)?weapon:weapon.Find(bladePath);
        var filter=fitted.GetComponent<MeshFilter>();
        string bodyKey=source.name+"_DrawnBowBody";
        var body=AssetDatabase.LoadAssetAtPath<Mesh>(CombatOutput+"/"+bodyKey+".asset");
        if(!body)
        {
            var copy=UnityEngine.Object.Instantiate(oldMesh);
            copy.name=bodyKey;
            copy.SetTriangles(Array.Empty<int>(),slot);
            body=StoreMesh(copy,bodyKey);
        }
        filter.sharedMesh=body;

        var draw=weapon.Find("Bowstring Draw");
        if(!draw){draw=new GameObject("Bowstring Draw").transform;draw.SetParent(weapon,false);}
        draw.localPosition=profile.String;
        var node=weapon.Find("Animated Bowstring");
        if(!node){node=new GameObject("Animated Bowstring",typeof(SkinnedMeshRenderer)).transform;node.SetParent(weapon,false);}
        var skin=node.GetComponent<SkinnedMeshRenderer>();
        string stringKey=source.name+"_AnimatedString";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(CombatOutput+"/"+stringKey+".asset");
        if(!mesh)
        {
            var vertices=oldMesh.vertices;
            var along=oldMesh.GetTriangles(slot).Distinct()
                .Select(i=>Vector3.Dot(source.InverseTransformPoint(original.transform.TransformPoint(vertices[i]))-profile.String,profile.Up))
                .ToArray();
            var points=new[]{profile.String+profile.Up*along.Min(),profile.String,profile.String+profile.Up*along.Max()};
            var side=Vector3.Cross(profile.Up,profile.Forward).normalized;
            float radius=.0021f/Mathf.Max(.001f,source.TransformVector(profile.Forward).magnitude);
            var positions=new List<Vector3>();
            var weights=new List<BoneWeight>();
            var indices=new List<int>();
            for(int ring=0;ring<3;ring++)
            for(int j=0;j<6;j++)
            {
                float angle=j*Mathf.PI/3;
                positions.Add(points[ring]+radius*(Mathf.Cos(angle)*profile.Forward+Mathf.Sin(angle)*side));
                weights.Add(new BoneWeight { boneIndex0=ring==1?1:0,weight0=1 });
                if(ring==2)continue;
                int a=ring*6+j,b=ring*6+(j+1)%6;
                indices.AddRange(new[]{a,b,a+6,b,b+6,a+6});
            }
            var shaped=new Mesh { name=stringKey };
            shaped.SetVertices(positions);
            shaped.SetTriangles(indices,0);
            shaped.boneWeights=weights.ToArray();
            shaped.bindposes=new[]{Matrix4x4.identity,Matrix4x4.Translate(-profile.String)};
            shaped.RecalculateNormals();
            shaped.RecalculateBounds();
            mesh=StoreMesh(shaped,stringKey);
        }
        skin.sharedMesh=mesh;
        skin.sharedMaterial=original.sharedMaterials[slot];
        skin.bones=new[]{weapon,draw};
        skin.rootBone=weapon;
        var bounds=mesh.bounds;
        bounds.Encapsulate(profile.String-profile.Forward*(.35f/Mathf.Max(.001f,weapon.TransformVector(profile.Forward).magnitude)));
        skin.localBounds=bounds;
    }

    static AnimationClip CalibrateClip(Animator animator, Transform originalWeapon, GripProfile profile,
        AnimationClip input, string id, string state, bool attack, bool hunt)
    {
        if (!input || !input.humanMotion) throw new InvalidOperationException($"Missing humanoid take {id}/{state}");
        var probe = UnityEngine.Object.Instantiate(animator.gameObject);
        try
        {
            var rig = probe.GetComponent<Animator>();
            var weaponPath = AnimationUtility.CalculateTransformPath(originalWeapon, animator.transform);
            var weapon = probe.transform.Find(weaponPath);
            using var human = new HumanPoseHandler(rig.avatar, rig.transform);
            var pose = new HumanPose();
            var keys = new List<(float time, Vector3 position, Quaternion rotation, float[] muscles, Vector3 nock)>();
            var length = input.length;
            var steps = Mathf.Max(2, Mathf.CeilToInt(length * 24));
            bool posed = false;
            var phases=Enumerable.Range(0,steps+1).Select(i=>i/(float)steps);
            if(profile.Style==GripStyle.Bow&&attack)phases=phases.Concat(new[]{.70f,.775f}).Distinct().OrderBy(p=>p);
            foreach(float phase in phases)
            {
                float time = phase * length;
                input.SampleAnimation(probe, time);
                posed |= PoseWeapon(rig, weapon, profile, phase, attack, hunt);
                human.GetHumanPose(ref pose);
                var travel=attack&&profile.Style==GripStyle.Bow?
                    .25f*DrawAmount(phase)/Mathf.Max(.001f,weapon.TransformVector(profile.Forward).magnitude):0;
                keys.Add((time, weapon.localPosition, weapon.localRotation, (float[])pose.muscles.Clone(),
                    profile.String-profile.Forward*travel));
            }
            var clip = UnityEngine.Object.Instantiate(input);
            clip.name = id + "_" + state;
            if (posed)
                for (int muscle = 0; muscle < HumanTrait.MuscleCount; muscle++)
                {
                    var name = HumanTrait.MuscleName[muscle];
                    if (!ArmMuscle(name)) continue;
                    int index = muscle;
                    AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), name),
                        new AnimationCurve(keys.Select(k => new Keyframe(k.time, k.muscles[index])).ToArray()));
                }
            Set("m_LocalPosition.x", keys.Select(k => new Keyframe(k.time, k.position.x)));
            Set("m_LocalPosition.y", keys.Select(k => new Keyframe(k.time, k.position.y)));
            Set("m_LocalPosition.z", keys.Select(k => new Keyframe(k.time, k.position.z)));
            Set("m_LocalRotation.x", keys.Select(k => new Keyframe(k.time, k.rotation.x)));
            Set("m_LocalRotation.y", keys.Select(k => new Keyframe(k.time, k.rotation.y)));
            Set("m_LocalRotation.z", keys.Select(k => new Keyframe(k.time, k.rotation.z)));
            Set("m_LocalRotation.w", keys.Select(k => new Keyframe(k.time, k.rotation.w)));
            if(profile.Style==GripStyle.Bow)
            {
                SetNock("m_LocalPosition.x",keys.Select(k=>new Keyframe(k.time,k.nock.x)));
                SetNock("m_LocalPosition.y",keys.Select(k=>new Keyframe(k.time,k.nock.y)));
                SetNock("m_LocalPosition.z",keys.Select(k=>new Keyframe(k.time,k.nock.z)));
            }
            clip.EnsureQuaternionContinuity();
            if (hunt)
            {
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = false;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                AnimationUtility.SetAnimationEvents(clip, new[] {
                    new AnimationEvent { time = length * .70f, functionName = nameof(MedievalProjectileEmitter.ReleaseHuntingArrow) }
                });
            }
            var path = FinalArt + "/" + clip.name + ".anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (!existing) { AssetDatabase.CreateAsset(clip, path); return clip; }
            EditorUtility.CopySerialized(clip, existing);
            UnityEngine.Object.DestroyImmediate(clip);
            EditorUtility.SetDirty(existing);
            return existing;

            void Set(string property, IEnumerable<Keyframe> values) =>
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(weaponPath, typeof(Transform), property),
                    new AnimationCurve(values.ToArray()));
            void SetNock(string property,IEnumerable<Keyframe> values) =>
                AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(weaponPath+"/Bowstring Draw",typeof(Transform),property),
                    new AnimationCurve(values.ToArray()));
        }
        finally { UnityEngine.Object.DestroyImmediate(probe); }
    }

    static void ApplyIdleGrip(Animator animator, Transform weapon, AnimationClip idle)
    {
        var probe = UnityEngine.Object.Instantiate(animator.gameObject);
        try
        {
            idle.SampleAnimation(probe, idle.length * .2f);
            var sampled = probe.transform.Find(AnimationUtility.CalculateTransformPath(weapon, animator.transform));
            weapon.localPosition = sampled.localPosition;
            weapon.localRotation = sampled.localRotation;
        }
        finally { UnityEngine.Object.DestroyImmediate(probe); }
    }

    static void ReplaceHunting(MedievalAssetCatalog catalog, bool female)
    {
        var id = female ? "Female_Hunting" : "Male_Hunting";
        var entry = catalog.entries.Single(e => e.id == id);
        var villager = catalog.Find(female ? "CHR_002_FemaleVillager_Rigged" : "CHR_001_MaleVillager_Rigged");
        var path = AssetDatabase.GetAssetPath(entry.prefab);
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var hunter = root.transform.Find("Retargeted Hunter");
            if (!hunter)
            {
                var old = root.transform.Find("Visual Origin");
                if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
                hunter = ((GameObject)PrefabUtility.InstantiatePrefab(villager, root.transform)).transform;
                hunter.name = "Retargeted Hunter";
            }
            var animator = hunter.GetComponentsInChildren<Animator>().First(a => a.isHuman);
            var bow = animator.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "TLS_006_HuntingBow");
            if (!bow)
            {
                var hand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                bow = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Find("TLS_006_HuntingBow")), hand)).transform;
            }
            var sourceBow=AssetDatabase.LoadAssetAtPath<GameObject>(Find("TLS_006_HuntingBow")).transform;
            var profile = new GripProfile(sourceBow, GripStyle.Bow);
            InstallDrawString(sourceBow,bow,profile);
            var archer = Clips(paths.First(p => p.EndsWith("/Military/Archer/Attack_01.fbx", StringComparison.Ordinal))).First(c => c.humanMotion);
            var baseAnimator = villager.GetComponentsInChildren<Animator>().First(a => a.isHuman);
            var originalIdle = (AnimationClip)((AnimatorController)baseAnimator.runtimeAnimatorController).layers[0].stateMachine.defaultState.motion;
            var idle = CalibrateClip(animator, bow, profile, originalIdle, id, "Idle", false, false);
            const string state = "Hunt_ArcherAttack";
            var attack = CalibrateClip(animator, bow, profile, archer, id, state, true, true);
            entry.animationStates = Controller(animator.gameObject, id, new[] { ("Idle", idle), (state, attack) });
            var machine = ((AnimatorController)animator.runtimeAnimatorController).layers[0].stateMachine;
            var attackState = machine.states.Select(s => s.state).Single(s => s.name == state);
            if (!attackState.transitions.Any(t => t.destinationState == machine.defaultState))
            {
                var exit = attackState.AddTransition(machine.defaultState);
                exit.hasExitTime = true;
                exit.exitTime = 1;
                exit.duration = .07f;
            }
            var emitter = animator.GetComponent<MedievalProjectileEmitter>();
            if (!emitter) emitter = animator.gameObject.AddComponent<MedievalProjectileEmitter>();
            emitter.projectileVisual = AssetDatabase.LoadAssetAtPath<GameObject>(Find("PRJ_001_Arrow"));
            var arrow = emitter.projectileVisual.transform;
            var arrowBounds = EquipmentBounds(arrow);
            var arrowAxis = LongAxis(arrowBounds.size);
            var tip = MaterialCenter(arrow,"Steel");
            emitter.visualForward = tip.HasValue && Vector3.Dot(tip.Value - arrowBounds.center,arrowAxis)<0?-arrowAxis:arrowAxis;
            float arrowMetres=arrow.TransformVector(Vector3.Scale(arrowBounds.size,arrowAxis)).magnitude;
            emitter.visualScale=.75f/Mathf.Max(.001f,arrowMetres);
            var muzzle = bow.Find("Arrow Release");
            if (!muzzle) { muzzle = new GameObject("Arrow Release").transform; muzzle.SetParent(bow, false); }
            muzzle.localPosition = profile.Handle +
                profile.Forward * (.08f/Mathf.Max(.001f,bow.TransformVector(profile.Forward).magnitude)) +
                profile.Up * (.045f/Mathf.Max(.001f,bow.TransformVector(profile.Up).magnitude));
            emitter.muzzle = muzzle;
            entry.attackState = state;
            entry.attackReleaseSeconds = attack.length * .70f;
            ApplyIdleGrip(animator,bow,idle);
            if (!PrefabUtility.SaveAsPrefabAsset(root, path)) throw new IOException("Could not save " + id);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    public static void FirstReleaseSmoke()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<MedievalAssetCatalog>(Output + "/Catalog.asset");
        var archive = AssetDatabase.LoadAssetAtPath<MedievalAssetCatalog>(ArchivedCatalog);
        const string evidence = "Library/MedievalFirstRelease";
        Directory.CreateDirectory(evidence);
        var checks = new List<string>();
        int failures = 0;
        void Expect(bool condition, string description)
        {
            checks.Add((condition ? "PASS " : "FAIL ") + description);
            if (!condition) failures++;
        }

        var buildRoots = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path)
            .Concat(AssetDatabase.GetAllAssetPaths().Where(p => p.Contains("/Resources/") && !p.Contains("/Editor/") &&
                !AssetDatabase.IsValidFolder(p))).Append(Output + "/Catalog.asset").ToArray();
        var dependencies = AssetDatabase.GetDependencies(buildRoots, true);
        var leaked = dependencies.Where(p => Wildlife.Any(p.Contains) ||
            p.EndsWith("/Male_Harvesting.prefab", StringComparison.Ordinal) ||
            p.EndsWith("/Female_Harvesting.prefab", StringComparison.Ordinal) ||
            p == ArchivedCatalog || p.Contains("/CivilianActivities/Male/Harvesting.fbx") ||
            p.Contains("/CivilianActivities/Female/Harvesting.fbx")).ToArray();
        Expect(leaked.Length == 0, "No deferred asset dependencies in build scenes, Resources, or active catalog " + string.Join(", ", leaked));
        Expect(catalog.firstRelease && !catalog.PredatorEncountersEnabled && !catalog.WildAnimalCombatEnabled &&
            archive.entries.All(e => e.prefab && !catalog.Find(e.id)), $"All {archive.entries.Count} archived prefab references retained and inactive");
        Expect(catalog.FindFarmingWork(true) == catalog.Find("Female_Cultivation") &&
            catalog.FindFarmingWork(false) == catalog.Find("Male_Cultivation"), "Cultivation-only farming for both villagers");
        var sheep = catalog.entries.Single(e => e.id == MedievalAssetCatalog.FirstReleaseLivestock);
        Expect(new[] { "Idle", "Walk", "Graze" }.All(sheep.animationStates.Contains) &&
             catalog.entries.Where(e => e.id.StartsWith("ANI_", StringComparison.Ordinal)).All(e => e.id.StartsWith("ANI_005_")),
             "Sheep is the only active livestock; idle, walk, graze available");
        Expect(catalog.Find("NAV_001_FishingBoat") && catalog.Find("Male_Fishing"), "Boat and villager fishing still available");
        var cavalry = catalog.entries.Single(e => e.id == "CHR_012_LightCavalryRider_Rigged");
        Expect(catalog.Find("Warhorse_Idle") && new[] { "Idle", "Walk", "Canter", "LanceAttack", "SwordAttack" }.All(cavalry.animationStates.Contains),
            "Warhorse and mounted cavalry retained");

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camera = new GameObject("First release camera").AddComponent<Camera>();
        camera.orthographic = true;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.20f,.25f,.29f);
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.shadows=LightShadows.Soft;
        sun.intensity=1.5f;
        sun.transform.rotation=Quaternion.Euler(52,-155,0);
        var fill=new GameObject("Fill").AddComponent<Light>();
        fill.type=LightType.Directional;
        fill.intensity=.6f;
        fill.transform.rotation=Quaternion.Euler(40,45,0);
        var plane=GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.transform.localScale=Vector3.one*20;
        var ground=new Material(Shader.Find("Universal Render Pipeline/Lit")) { color=new Color(.25f,.29f,.25f) };
        plane.GetComponent<Renderer>().sharedMaterial=ground;
        var buffer=new RenderTexture(1200,640,24);
        var pixels=new Texture2D(1200,640,TextureFormat.RGB24,false);
        try
        {
            var ids = new[] { "CHR_005_RoyalSwordsman_Rigged", "CHR_008_RoyalGuard_Rigged", "CHR_006_LightSpearman_Rigged",
                "CHR_007_RoyalPikeman_Rigged", "CHR_009_LightArcher_Rigged", "CHR_010_EliteLongbowman_Rigged", "CHR_011_Crossbowman_Rigged" };
            foreach (var pose in new[] {"Idle","Walk","Run","Attack"})
            {
                var units=new List<GameObject>();
                var graphs=new List<PlayableGraph>();
                try
                {
                    for(int i=0;i<ids.Length;i++)
                    {
                        var entry=catalog.entries.Single(e=>e.id==ids[i]);
                        var actor=UnityEngine.Object.Instantiate(entry.prefab,
                            new Vector3((i%4-1.5f)*2.65f,0,(i/4-.5f)*2.9f),Quaternion.identity);
                        units.Add(actor);
                        var state=pose=="Attack"?entry.attackState:pose;
                        float progress=.29f;
                        if (pose=="Attack")
                        {
                            var animator=actor.GetComponentInChildren<Animator>();
                            var controller=(AnimatorController)animator.runtimeAnimatorController;
                            var motion=(AnimationClip)controller.layers[0].stateMachine.states.Single(s=>s.state.name==state).state.motion;
                            progress=entry.attackReleaseSeconds>0?Mathf.Clamp01(entry.attackReleaseSeconds/motion.length):.59f;
                        }
                        graphs.Add(PreviewState(actor,state,progress));
                        var contact=GroundHeight(actor,true);
                        Expect(contact>-.22f&&contact<.42f,$"{entry.id} {pose} ground contact {contact:F2} m");
                    }
                    Capture("Military_"+pose,new Vector3(0,1,0),3.35f,new Vector3(.35f,.53f,1));
                    if(pose=="Attack")Capture("Military_Attack_ThreeQuarter",new Vector3(0,1,0),4.35f,new Vector3(1,.55f,.62f));
                }
                finally
                {
                    foreach(var graph in graphs)if(graph.IsValid())graph.Destroy();
                    foreach(var actor in units)UnityEngine.Object.DestroyImmediate(actor);
                }
            }

            foreach (var id in new[] {"Male_Hunting","Female_Hunting"})
            {
                var actor=UnityEngine.Object.Instantiate(catalog.Find(id));
                var emitter=actor.GetComponentInChildren<MedievalProjectileEmitter>();
                var point=MedievalShowcase.CreateHuntingTarget(new Vector3(0,1.15f,5),catalog.factionMaterials);
                emitter.PreviewTarget=point.transform;
                var graph=PreviewState(actor,"Hunt_ArcherAttack",0);
                try
                {
                    var state=catalog.entries.Single(e=>e.id==id);
                    var animator=actor.GetComponentInChildren<Animator>();
                    var controller=(AnimatorController)animator.runtimeAnimatorController;
                    var clip=(AnimationClip)controller.layers[0].stateMachine.states.Single(s=>s.state.name==state.attackState).state.motion;
                    var marker=AnimationUtility.GetAnimationEvents(clip).Single(e=>e.functionName==nameof(MedievalProjectileEmitter.ReleaseHuntingArrow));
                    var nock=actor.GetComponentsInChildren<Transform>().Single(t=>t.name=="Bowstring Draw");
                    var restingNock=nock.localPosition;
                    graph.Evaluate(marker.time-.04f);
                    Expect(nock.parent.TransformVector(nock.localPosition-restingNock).magnitude>.10f,
                        id+" bowstring visibly draws before launch");
                    Expect(emitter.InFlightCount==0,id+" has no visible arrow before release");
                    Capture(id+"_Draw",new Vector3(0,1,0),1.12f,new Vector3(1,.32f,.58f));
                    graph.Evaluate(.08f);
                    Expect(emitter.InFlightCount==1,id+" animation event spawns exactly one arrow");
                    var flight=GameObject.Find("Arrow in flight");
                    if (flight)
                    {
                        var start=flight.transform.position;
                        Expect(Vector3.Distance(start,actor.transform.position)<2.9f,id+" arrow starts near the bow, not offscreen");
                        emitter.Advance(.18f);
                        var moved=flight.transform.position;
                        Expect(Vector3.Distance(moved,point.transform.position)<Vector3.Distance(start,point.transform.position),
                            id+" arrow travels towards target");
                        var arrowBounds=PoseBounds(flight.GetComponentsInChildren<Renderer>())??new Bounds();
                        Expect(arrowBounds.size.magnitude>.45f&&arrowBounds.size.magnitude<1.2f,
                            id+" arrow has visible world-space geometry: "+arrowBounds.size.ToString("F3"));
                        Capture(id+"_ArrowInFlight",new Vector3(0,1,2.25f),1.78f,new Vector3(1,.43f,.44f));
                        emitter.Advance(1);
                        Expect(emitter.InFlightCount==0&&!flight.activeSelf,id+" arrow reaches target and recycles");
                    }
                }
                finally
                {
                    graph.Destroy();
                    UnityEngine.Object.DestroyImmediate(actor);
                    UnityEngine.Object.DestroyImmediate(point);
                }
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(pixels);
            UnityEngine.Object.DestroyImmediate(buffer);
            UnityEngine.Object.DestroyImmediate(ground);
            string result=$"Patch 01.4B.24 targeted smoke: {failures} failures";
            File.WriteAllLines(evidence+"/Report.txt",new[] {result}.Concat(checks));
            Debug.Log(result);
        }
        if(failures>0)throw new InvalidOperationException("First-release smoke checks failed. See "+evidence+"/Report.txt");

        void Capture(string name,Vector3 focus,float size,Vector3 view)
        {
            camera.orthographicSize=size;
            camera.transform.position=focus+view.normalized*(size*5+6);
            camera.transform.LookAt(focus);
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,
                new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination=buffer });
            var previous=RenderTexture.active;
            try
            {
                RenderTexture.active=buffer;
                pixels.ReadPixels(new Rect(0,0,buffer.width,buffer.height),0,0);
                pixels.Apply();
                File.WriteAllBytes(evidence+"/"+name+".png",pixels.EncodeToPNG());
            }
            finally { RenderTexture.active=previous; }
        }
    }

    public static void ApplyAndVerifyFirstRelease()
    {
        ApplyFirstRelease();
        FirstReleaseSmoke();
    }

    static PlayableGraph PreviewState(GameObject item,string state,float progress)
    {
        var animator=item.GetComponentsInChildren<Animator>().First(a=>a.runtimeAnimatorController);
        animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        var graph=PlayableGraph.Create("First release verification");
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        var player=AnimatorControllerPlayable.Create(graph,animator.runtimeAnimatorController);
        var output=AnimationPlayableOutput.Create(graph,"Animation",animator);
        output.SetSourcePlayable(player);
        int hash=Animator.StringToHash("Base Layer."+state);
        if(!player.HasState(0,hash))
        {
            graph.Destroy();
            throw new InvalidOperationException(item.name+" lacks "+state);
        }
        graph.Play();
        player.Play(hash,0,progress);
        graph.Evaluate(.001f);
        return graph;
    }
}
