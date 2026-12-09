using System.Collections.Generic;
using UnityEngine;

public class MixamoToBodyPoseTransformsMapper : MonoBehaviour
{
    [SerializeField] private Animator mixamoAnimator;
    [SerializeField] private Transform bodyPoseTransformsRoot;
    [SerializeField] private bool copyWorldPosition = true;
    [SerializeField] private bool copyWorldRotation = true;

    private readonly Dictionary<HumanBodyBones, Transform> _targetBoneMap = new Dictionary<HumanBodyBones, Transform>();

    private static readonly (HumanBodyBones bone, string[] candidateNames)[] BoneSearchTable =
    {
        (HumanBodyBones.Hips, new[] { "Hips", "Body_Hips", "FullBody_Hips" }),
        (HumanBodyBones.Spine, new[] { "Spine", "SpineLower", "Body_SpineLower", "FullBody_SpineLower" }),
        (HumanBodyBones.Chest, new[] { "Chest", "SpineMiddle", "Body_SpineMiddle", "FullBody_SpineMiddle" }),
        (HumanBodyBones.UpperChest, new[] { "UpperChest", "SpineUpper", "Body_SpineUpper", "FullBody_SpineUpper" }),
        (HumanBodyBones.Neck, new[] { "Neck", "Body_Neck", "FullBody_Neck" }),
        (HumanBodyBones.Head, new[] { "Head", "Body_Head", "FullBody_Head" }),

        (HumanBodyBones.LeftShoulder, new[] { "LeftShoulder", "Body_LeftShoulder", "FullBody_LeftShoulder" }),
        (HumanBodyBones.LeftUpperArm, new[] { "LeftArm", "LeftUpperArm", "Body_LeftArmUpper", "FullBody_LeftArmUpper" }),
        (HumanBodyBones.LeftLowerArm, new[] { "LeftForeArm", "LeftLowerArm", "Body_LeftArmLower", "FullBody_LeftArmLower" }),
        (HumanBodyBones.LeftHand, new[] { "LeftHand", "Body_LeftHandWrist", "FullBody_LeftHandWrist" }),

        (HumanBodyBones.RightShoulder, new[] { "RightShoulder", "Body_RightShoulder", "FullBody_RightShoulder" }),
        (HumanBodyBones.RightUpperArm, new[] { "RightArm", "RightUpperArm", "Body_RightArmUpper", "FullBody_RightArmUpper" }),
        (HumanBodyBones.RightLowerArm, new[] { "RightForeArm", "RightLowerArm", "Body_RightArmLower", "FullBody_RightArmLower" }),
        (HumanBodyBones.RightHand, new[] { "RightHand", "Body_RightHandWrist", "FullBody_RightHandWrist" }),

        (HumanBodyBones.LeftUpperLeg, new[] { "LeftUpLeg", "LeftUpperLeg", "Body_LeftLegUpper", "FullBody_LeftLegUpper" }),
        (HumanBodyBones.LeftLowerLeg, new[] { "LeftLeg", "LeftLowerLeg", "Body_LeftLegLower", "FullBody_LeftLegLower" }),
        (HumanBodyBones.LeftFoot, new[] { "LeftFoot", "Body_LeftLegAnkle", "FullBody_LeftLegAnkle" }),

        (HumanBodyBones.RightUpperLeg, new[] { "RightUpLeg", "RightUpperLeg", "Body_RightLegUpper", "FullBody_RightLegUpper" }),
        (HumanBodyBones.RightLowerLeg, new[] { "RightLeg", "RightLowerLeg", "Body_RightLegLower", "FullBody_RightLegLower" }),
        (HumanBodyBones.RightFoot, new[] { "RightFoot", "Body_RightLegAnkle", "FullBody_RightLegAnkle" })
    };

    private void Awake()
    {
        RebuildBoneLookup();
    }

    [ContextMenu("Rebuild Bone Lookup")]
    public void RebuildBoneLookup()
    {
        _targetBoneMap.Clear();
        if (bodyPoseTransformsRoot == null) return;

        Transform[] allChildren = bodyPoseTransformsRoot.GetComponentsInChildren<Transform>(true);

        foreach (var entry in BoneSearchTable)
        {
            Transform matched = FindMatchingChild(allChildren, entry.candidateNames);
            if (matched != null)
            {
                _targetBoneMap[entry.bone] = matched;
            }
        }
    }

    private static Transform FindMatchingChild(Transform[] candidates, string[] names)
    {
        for (int i = 0; i < candidates.Length; i++)
        {
            string childName = candidates[i].name;
            for (int n = 0; n < names.Length; n++)
            {
                if (childName.Equals(names[n], System.StringComparison.OrdinalIgnoreCase) ||
                    childName.EndsWith("_" + names[n], System.StringComparison.OrdinalIgnoreCase))
                {
                    return candidates[i];
                }
            }
        }
        return null;
    }

    private void LateUpdate()
    {
        if (mixamoAnimator == null || !mixamoAnimator.isHuman || _targetBoneMap.Count == 0)
            return;

        foreach (var pair in _targetBoneMap)
        {
            Transform sourceBone = mixamoAnimator.GetBoneTransform(pair.Key);
            Transform targetBone = pair.Value;
            if (sourceBone == null || targetBone == null) continue;

            if (copyWorldPosition)
            {
                targetBone.position = sourceBone.position;
            }

            if (copyWorldRotation)
            {
                targetBone.rotation = sourceBone.rotation;
            }
        }
    }
}