using System.Collections.Generic;
using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Attaches a calibrated Humanoid physics ragdoll onto any Animator rig at runtime.
    /// Kinematic while alive; flips to dynamic physics collapse on death with bullet knockback.
    /// </summary>
    public class RagdollHelper : MonoBehaviour
    {
        private struct BoneSnap
        {
            public Transform tr;
            public Vector3 localPos;
            public Quaternion localRot;
        }

        private Animator _animator;
        private readonly List<Rigidbody> _bodies = new List<Rigidbody>();
        private readonly List<Collider> _colliders = new List<Collider>();
        private readonly List<BoneSnap> _bindPose = new List<BoneSnap>();
        private Rigidbody _hipsRb;
        private Rigidbody _chestRb;
        private Rigidbody _headRb;
        private bool _built;

        public void Initialize(Animator animator)
        {
            _animator = animator;
            if (_built || _animator == null || !_animator.isHuman) return;

            Transform hips = _animator.GetBoneTransform(HumanBodyBones.Hips);
            if (hips != null && hips.name == "root")
            {
                Transform pelvisChild = hips.Find("pelvis");
                if (pelvisChild != null) hips = pelvisChild;
            }
            Transform spine = _animator.GetBoneTransform(HumanBodyBones.Spine);
            Transform chest = _animator.GetBoneTransform(HumanBodyBones.Chest);
            if (chest == null) chest = spine;
            Transform head = _animator.GetBoneTransform(HumanBodyBones.Head);

            Transform uArmL = _animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            Transform lArmL = _animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            Transform handL = _animator.GetBoneTransform(HumanBodyBones.LeftHand);

            Transform uArmR = _animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            Transform lArmR = _animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            Transform handR = _animator.GetBoneTransform(HumanBodyBones.RightHand);

            Transform uLegL = _animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            Transform lLegL = _animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            Transform footL = _animator.GetBoneTransform(HumanBodyBones.LeftFoot);

            Transform uLegR = _animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            Transform lLegR = _animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            Transform footR = _animator.GetBoneTransform(HumanBodyBones.RightFoot);

            if (hips == null || spine == null) return;

            _hipsRb = AddBoneBox(hips, new Vector3(0.28f, 0.22f, 0.20f), 14f);
            _chestRb = AddBoneBox(chest, new Vector3(0.32f, 0.34f, 0.22f), 16f);
            ConnectJoint(_chestRb, _hipsRb, 35f, 25f);

            if (head != null)
            {
                _headRb = AddBoneSphere(head, 0.13f, 5f);
                ConnectJoint(_headRb, _chestRb, 40f, 30f);
            }

            SetupLimb(uArmL, lArmL, handL, _chestRb, 0.06f, 4f, 65f);
            SetupLimb(uArmR, lArmR, handR, _chestRb, 0.06f, 4f, 65f);
            SetupLimb(uLegL, lLegL, footL, _hipsRb, 0.08f, 7f, 55f);
            SetupLimb(uLegR, lLegR, footR, _hipsRb, 0.08f, 7f, 55f);

            foreach (Rigidbody rb in _bodies)
            {
                _bindPose.Add(new BoneSnap
                {
                    tr = rb.transform,
                    localPos = rb.transform.localPosition,
                    localRot = rb.transform.localRotation
                });
            }

            // Prevent sibling/parent limb colliders from exploding against each other or launching the Player
            for (int i = 0; i < _colliders.Count; i++)
            {
                if (_colliders[i] == null) continue;
                for (int j = i + 1; j < _colliders.Count; j++)
                {
                    if (_colliders[j] != null)
                        Physics.IgnoreCollision(_colliders[i], _colliders[j], true);
                }
            }
            PlayerFPSController player = FindFirstObjectByType<PlayerFPSController>();
            if (player != null)
            {
                Collider playerCol = player.GetComponent<Collider>();
                if (playerCol != null)
                {
                    for (int i = 0; i < _colliders.Count; i++)
                        if (_colliders[i] != null) Physics.IgnoreCollision(_colliders[i], playerCol, true);
                }
            }

            SetRagdollActive(false);
            _built = true;
        }

        public void TriggerRagdoll(Vector3 hitDirection, bool headshot)
        {
            if (!_built) return;
            if (_animator != null) _animator.enabled = false;
            SetRagdollActive(true);

            Vector3 dir = hitDirection.sqrMagnitude > 0.01f ? hitDirection.normalized : -transform.forward;
            if (_hipsRb != null)
                _hipsRb.AddForce(dir * 62f + Vector3.up * 12f, ForceMode.Impulse);
            if (headshot && _headRb != null)
                _headRb.AddForce(dir * 72f + Vector3.up * 16f, ForceMode.Impulse);
            else if (_chestRb != null)
                _chestRb.AddForce(dir * 54f + Vector3.up * 6f, ForceMode.Impulse);
        }

        public void ApplyExplosionImpulse(Vector3 blastOrigin, float force, float radius)
        {
            if (!_built) return;
            for (int i = 0; i < _bodies.Count; i++)
            {
                Rigidbody rb = _bodies[i];
                if (rb != null && !rb.isKinematic)
                    rb.AddExplosionForce(force, blastOrigin, radius, 1.35f, ForceMode.Impulse);
            }
        }

        public void ResetRagdoll()
        {
            if (!_built) return;
            SetRagdollActive(false);
            for (int i = 0; i < _bindPose.Count; i++)
            {
                BoneSnap snap = _bindPose[i];
                if (snap.tr != null)
                {
                    snap.tr.localPosition = snap.localPos;
                    snap.tr.localRotation = snap.localRot;
                }
            }
            if (_animator != null)
            {
                _animator.enabled = true;
                _animator.Rebind();
                _animator.Update(0f);
            }
        }

        private void SetRagdollActive(bool active)
        {
            for (int i = 0; i < _bodies.Count; i++)
            {
                if (_bodies[i] == null) continue;
                _bodies[i].isKinematic = !active;
                _bodies[i].detectCollisions = active;
                if (active)
                {
                    _bodies[i].linearVelocity = Vector3.zero;
                    _bodies[i].angularVelocity = Vector3.zero;
                }
            }
            for (int i = 0; i < _colliders.Count; i++)
                if (_colliders[i] != null) _colliders[i].enabled = active;
        }

        private void SetupLimb(Transform upper, Transform lower, Transform end, Rigidbody parentBody, float radius, float mass, float swingLimit)
        {
            if (upper == null || lower == null || parentBody == null) return;
            Rigidbody upperRb = AddBoneCapsule(upper, lower, radius, mass);
            ConnectJoint(upperRb, parentBody, swingLimit, 30f);
            if (end != null)
            {
                Rigidbody lowerRb = AddBoneCapsule(lower, end, radius * 0.85f, mass * 0.75f);
                ConnectJoint(lowerRb, upperRb, swingLimit, 20f);
            }
        }

        private Rigidbody AddBoneBox(Transform bone, Vector3 size, float mass)
        {
            bone.gameObject.layer = 2; // Ignore Raycast
            Rigidbody rb = bone.gameObject.GetComponent<Rigidbody>();
            if (rb == null) rb = bone.gameObject.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.linearDamping = 0.85f;
            rb.angularDamping = 1.5f;
            float inv = 1f / Mathf.Max(0.001f, Mathf.Abs(bone.lossyScale.x));
            BoxCollider bc = bone.gameObject.AddComponent<BoxCollider>();
            bc.size = size * inv;
            _bodies.Add(rb);
            _colliders.Add(bc);
            return rb;
        }

        private Rigidbody AddBoneSphere(Transform bone, float radius, float mass)
        {
            bone.gameObject.layer = 2;
            Rigidbody rb = bone.gameObject.GetComponent<Rigidbody>();
            if (rb == null) rb = bone.gameObject.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.linearDamping = 0.85f;
            rb.angularDamping = 1.5f;
            float inv = 1f / Mathf.Max(0.001f, Mathf.Abs(bone.lossyScale.x));
            SphereCollider sc = bone.gameObject.AddComponent<SphereCollider>();
            sc.radius = radius * inv;
            _bodies.Add(rb);
            _colliders.Add(sc);
            return rb;
        }

        private Rigidbody AddBoneCapsule(Transform bone, Transform child, float radius, float mass)
        {
            bone.gameObject.layer = 2;
            Rigidbody rb = bone.gameObject.GetComponent<Rigidbody>();
            if (rb == null) rb = bone.gameObject.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.linearDamping = 0.85f;
            rb.angularDamping = 1.5f;

            float inv = 1f / Mathf.Max(0.001f, Mathf.Abs(bone.lossyScale.x));
            float localRadius = radius * inv;
            CapsuleCollider cc = bone.gameObject.AddComponent<CapsuleCollider>();
            Vector3 localDir = bone.InverseTransformPoint(child.position);
            float len = Mathf.Max(localRadius * 2.1f, localDir.magnitude);
            cc.radius = localRadius;
            cc.height = len;
            cc.center = localDir * 0.5f;

            float ax = Mathf.Abs(localDir.x), ay = Mathf.Abs(localDir.y), az = Mathf.Abs(localDir.z);
            cc.direction = (ax >= ay && ax >= az) ? 0 : (ay >= az ? 1 : 2);

            _bodies.Add(rb);
            _colliders.Add(cc);
            return rb;
        }

        private static void ConnectJoint(Rigidbody childRb, Rigidbody parentRb, float swingLimit, float twistLimit)
        {
            if (childRb == null || parentRb == null) return;
            CharacterJoint joint = childRb.gameObject.AddComponent<CharacterJoint>();
            joint.connectedBody = parentRb;
            joint.enableProjection = true;
            joint.enablePreprocessing = false;
            joint.swing1Limit = new SoftJointLimit { limit = swingLimit };
            joint.swing2Limit = new SoftJointLimit { limit = swingLimit * 0.7f };
            joint.lowTwistLimit = new SoftJointLimit { limit = -twistLimit };
            joint.highTwistLimit = new SoftJointLimit { limit = twistLimit };
        }
    }
}
