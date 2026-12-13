using System.Collections.Generic;
using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Procedural 2-Bone Analytical IK &amp; Finger Grip solver for SK_Military_FPS_Survivalist arms.
    /// Aligns both gloved hands onto active weapon sockets and animates the left hand during reloads.
    /// </summary>
    public class FpsHandsRig : MonoBehaviour
    {
        private struct FingerChain
        {
            public Transform j1, j2, j3;
            public Quaternion b1, b2, b3;
        }

        private Transform _clavicleL, _upperL, _lowerL, _handL;
        private Transform _clavicleR, _upperR, _lowerR, _handR;
        private readonly List<FingerChain> _leftFingers = new List<FingerChain>();
        private readonly List<FingerChain> _rightFingers = new List<FingerChain>();

        private Transform _targetRightGrip;
        private Transform _targetLeftGrip;
        private Transform _reloadMagSocket;
        private float _leftHandWeight = 1f;
        private float _rightCurl = 1f;
        private float _leftCurl = 0.85f;
        private float _reloadProgress;
        private bool _isReloading;
        private float _moveNorm;
        private float _bobTime;
        private float _triggerPull01;
        private float _pumpOffset01;
        private bool _initialized;

        private float _lenUpperL, _lenLowerL;
        private float _lenUpperR, _lenLowerR;

        public void InitializeRig()
        {
            if (_initialized) return;

            foreach (SkinnedMeshRenderer smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                smr.updateWhenOffscreen = true;

            Animator anim = GetComponentInChildren<Animator>(true);
            if (anim != null) anim.enabled = false;

            Transform sp3 = FindDeep(transform, "spine_03");
            if (sp3 == null) return;

            _clavicleL = sp3.Find("clavicle_l");
            _upperL = _clavicleL?.Find("upperarm_l");
            _lowerL = _upperL?.Find("lowerarm_l");
            _handL = _lowerL?.Find("hand_l");

            _clavicleR = sp3.Find("clavicle_r");
            _upperR = _clavicleR?.Find("upperarm_r");
            _lowerR = _upperR?.Find("lowerarm_r");
            _handR = _lowerR?.Find("hand_r");

            if (_handL == null || _handR == null) return;

            _lenUpperL = Vector3.Distance(_upperL.position, _lowerL.position);
            _lenLowerL = Vector3.Distance(_lowerL.position, _handL.position);
            _lenUpperR = Vector3.Distance(_upperR.position, _lowerR.position);
            _lenLowerR = Vector3.Distance(_lowerR.position, _handR.position);

            CacheFingers(_handL, "_l", _leftFingers);
            CacheFingers(_handR, "_r", _rightFingers);

            // Slight forward shoulder roll so rifle reach stays comfortably inside arm span
            _clavicleL.localRotation *= Quaternion.Euler(0f, 8f, -6f);
            _clavicleR.localRotation *= Quaternion.Euler(0f, -4f, 4f);

            _initialized = true;
        }

        public void SetTargets(Transform rightGrip, Transform leftGrip, Transform magSocket, float leftWeight, float rightCurl, float leftCurl)
        {
            _targetRightGrip = rightGrip;
            _targetLeftGrip = leftGrip;
            _reloadMagSocket = magSocket;
            _leftHandWeight = Mathf.Clamp01(leftWeight);
            _rightCurl = rightCurl;
            _leftCurl = leftCurl;
        }

        public void SetReloadState(bool reloading, float progress01)
        {
            _isReloading = reloading;
            _reloadProgress = Mathf.Clamp01(progress01);
        }

        public void SetLocomotion(float moveNorm, float bobTime)
        {
            _moveNorm = Mathf.Clamp01(moveNorm);
            _bobTime = bobTime;
        }

        public void SetWeaponActions(float triggerPull01, float pumpOffset01)
        {
            _triggerPull01 = Mathf.Clamp01(triggerPull01);
            _pumpOffset01 = Mathf.Clamp01(pumpOffset01);
        }

        private void LateUpdate()
        {
            if (!_initialized) InitializeRig();
            if (!_initialized) return;

            float elbowSwing = _moveNorm > 0.08f ? Mathf.Sin(_bobTime) * 0.055f * _moveNorm : Mathf.Sin(_bobTime) * 0.008f;

            if (_targetRightGrip != null)
            {
                Vector3 rPole = transform.TransformPoint(new Vector3(0.46f, 0.88f + elbowSwing, -0.10f));
                SolveTwoBoneIK(_upperR, _lowerR, _handR, _lenUpperR, _lenLowerR, _targetRightGrip.position, rPole);
                OrientRightHand(_targetRightGrip.rotation);
                ApplyFingerCurl(_rightFingers, _rightCurl, true, _triggerPull01);
            }

            if (_targetLeftGrip != null)
            {
                Vector3 lPos = _targetLeftGrip.position;
                Quaternion lRot = _targetLeftGrip.rotation;

                if (_pumpOffset01 > 0.001f && !_isReloading && _leftHandWeight >= 0.5f)
                {
                    // Rack hand straight back along camera/barrel forward axis during shotgun pump
                    lPos -= transform.forward * (0.092f * _pumpOffset01);
                }

                if (_leftHandWeight < 0.5f)
                {
                    // Defensive off-hand pose for knife with rhythmic pump while running
                    Vector3 restWorld = transform.TransformPoint(new Vector3(-0.26f, 1.32f + elbowSwing * 0.8f, 0.22f + elbowSwing * 0.6f));
                    lPos = Vector3.Lerp(restWorld, lPos, _leftHandWeight * 2f);
                }
                else if (_isReloading)
                {
                    Vector3 pouchPos = transform.TransformPoint(new Vector3(-0.18f, 1.14f, 0.12f));
                    Vector3 magPos = _reloadMagSocket != null ? _reloadMagSocket.position : (lPos + Vector3.down * 0.12f - transform.forward * 0.08f);
                    Quaternion magRot = _reloadMagSocket != null ? _reloadMagSocket.rotation : (lRot * Quaternion.Euler(22f, -24f, -15f));

                    if (_reloadProgress < 0.24f)
                    {
                        float k = Ease.OutCubic(_reloadProgress / 0.24f);
                        lPos = Vector3.Lerp(lPos, magPos, k);
                        lRot = Quaternion.Slerp(lRot, magRot, k);
                    }
                    else if (_reloadProgress < 0.52f)
                    {
                        float k = Ease.OutCubic((_reloadProgress - 0.24f) / 0.28f);
                        lPos = Vector3.Lerp(magPos, pouchPos, k);
                        lRot = Quaternion.Slerp(magRot, lRot * Quaternion.Euler(35f, -12f, -25f), k);
                    }
                    else if (_reloadProgress < 0.78f)
                    {
                        float k = Ease.OutCubic((_reloadProgress - 0.52f) / 0.26f);
                        lPos = Vector3.Lerp(pouchPos, magPos, k);
                        lRot = Quaternion.Slerp(lRot * Quaternion.Euler(35f, -12f, -25f), magRot, k);
                    }
                    else
                    {
                        float k = Ease.OutCubic((_reloadProgress - 0.78f) / 0.22f);
                        lPos = Vector3.Lerp(magPos, _targetLeftGrip.position, k);
                        lRot = Quaternion.Slerp(magRot, _targetLeftGrip.rotation, k);
                    }
                }

                Vector3 lPole = transform.TransformPoint(new Vector3(-0.46f, 0.88f - elbowSwing, -0.10f));
                SolveTwoBoneIK(_upperL, _lowerL, _handL, _lenUpperL, _lenLowerL, lPos, lPole);
                OrientLeftHand(lRot);
                float dynLeftCurl = _isReloading ? Mathf.Lerp(_leftCurl, 1.05f, Mathf.Sin(_reloadProgress * Mathf.PI)) : _leftCurl;
                ApplyFingerCurl(_leftFingers, dynLeftCurl, false, 0f);
            }
        }

        private static void SolveTwoBoneIK(Transform root, Transform mid, Transform tip, float l1, float l2, Vector3 targetPos, Vector3 polePos)
        {
            Vector3 rootPos = root.position;
            Vector3 toTarget = targetPos - rootPos;
            float dist = Mathf.Clamp(toTarget.magnitude, 0.06f, (l1 + l2) * 0.985f);
            Vector3 dir = toTarget.normalized;

            // Law of cosines for shoulder angle
            float cosA = Mathf.Clamp((l1 * l1 + dist * dist - l2 * l2) / (2f * l1 * dist), -1f, 1f);
            float angleA = Mathf.Acos(cosA);

            Vector3 bendNormal = Vector3.Cross(dir, polePos - rootPos);
            if (bendNormal.sqrMagnitude < 0.0001f) bendNormal = Vector3.up;
            bendNormal.Normalize();
            Vector3 bendDir = Vector3.Cross(bendNormal, dir).normalized;

            Vector3 elbowPos = rootPos + (dir * Mathf.Cos(angleA) + bendDir * Mathf.Sin(angleA)) * l1;

            // Aim root -> elbow
            Vector3 curUpper = (mid.position - root.position).normalized;
            Vector3 desUpper = (elbowPos - root.position).normalized;
            if (curUpper.sqrMagnitude > 0.0001f && desUpper.sqrMagnitude > 0.0001f)
                root.rotation = Quaternion.FromToRotation(curUpper, desUpper) * root.rotation;

            // Aim mid -> target
            Vector3 curLower = (tip.position - mid.position).normalized;
            Vector3 desLower = (targetPos - mid.position).normalized;
            if (curLower.sqrMagnitude > 0.0001f && desLower.sqrMagnitude > 0.0001f)
                mid.rotation = Quaternion.FromToRotation(curLower, desLower) * mid.rotation;
        }

        private void OrientRightHand(Quaternion targetGripRot)
        {
            // On hand_r: local +X = fingers forward, local +Y = back of hand, local +Z = thumb/index side
            Vector3 desiredFingers = targetGripRot * Vector3.forward;
            Vector3 desiredBackOfHand = targetGripRot * Vector3.up;
            Quaternion basis = Quaternion.LookRotation(desiredFingers, desiredBackOfHand);
            // Map local (+X forward, +Y up) -> Unity LookRotation (+Z forward, +Y up)
            _handR.rotation = basis * Quaternion.Euler(0f, -90f, 0f);
        }

        private void OrientLeftHand(Quaternion targetGripRot)
        {
            // On hand_l: local -X = fingers forward, local -Y = back of hand, local -Z = thumb side
            Vector3 desiredFingers = targetGripRot * Vector3.forward;
            Vector3 desiredBackOfHand = targetGripRot * Vector3.up;
            Quaternion basis = Quaternion.LookRotation(desiredFingers, desiredBackOfHand);
            _handL.rotation = basis * Quaternion.Euler(0f, -90f, 180f);
        }

        private static void CacheFingers(Transform hand, string suffix, List<FingerChain> list)
        {
            string[] names = { "index", "middle", "ring", "pinky", "thumb" };
            for (int i = 0; i < names.Length; i++)
            {
                Transform j1 = hand.Find($"{names[i]}_01{suffix}");
                if (j1 == null) continue;
                Transform j2 = j1.Find($"{names[i]}_02{suffix}");
                Transform j3 = j2 != null ? j2.Find($"{names[i]}_03{suffix}") : null;
                list.Add(new FingerChain
                {
                    j1 = j1, j2 = j2, j3 = j3,
                    b1 = j1.localRotation,
                    b2 = j2 != null ? j2.localRotation : Quaternion.identity,
                    b3 = j3 != null ? j3.localRotation : Quaternion.identity
                });
            }
        }

        private static void ApplyFingerCurl(List<FingerChain> list, float curlWeight, bool isRight, float triggerPull01)
        {
            float angle1 = 36f * curlWeight;
            float angle2 = 52f * curlWeight;
            float angle3 = 38f * curlWeight;

            for (int i = 0; i < list.Count; i++)
            {
                FingerChain fc = list[i];
                bool isIndex = i == 0;
                bool isThumb = i == list.Count - 1;
                if (isThumb)
                {
                    if (fc.j1 != null) fc.j1.localRotation = fc.b1 * Quaternion.Euler(0f, -12f * curlWeight, -24f * curlWeight);
                    if (fc.j2 != null) fc.j2.localRotation = fc.b2 * Quaternion.Euler(0f, 0f, -34f * curlWeight);
                    if (fc.j3 != null) fc.j3.localRotation = fc.b3 * Quaternion.Euler(0f, 0f, -30f * curlWeight);
                }
                else
                {
                    float pullExtra = (isRight && isIndex) ? (triggerPull01 * 24f) : 0f;
                    if (fc.j1 != null) fc.j1.localRotation = fc.b1 * Quaternion.Euler(0f, 0f, -angle1 - pullExtra * 0.45f);
                    if (fc.j2 != null) fc.j2.localRotation = fc.b2 * Quaternion.Euler(0f, 0f, -angle2 - pullExtra * 0.75f);
                    if (fc.j3 != null) fc.j3.localRotation = fc.b3 * Quaternion.Euler(0f, 0f, -angle3 - pullExtra * 0.45f);
                }
            }
        }

        private static Transform FindDeep(Transform parent, string name)
        {
            if (parent.name == name) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform res = FindDeep(parent.GetChild(i), name);
                if (res != null) return res;
            }
            return null;
        }
    }
}
