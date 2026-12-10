using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Attached to the Animator GameObject of humanoid bots so both arms and hands
    /// physically grip the HK416 rifle during Idle/Walk/Run instead of swinging at the sides.
    /// </summary>
    public class SoldierWeaponIK : MonoBehaviour
    {
        private Animator _anim;
        private SoldierBot _bot;
        private Transform _rifleMount;
        private Transform _muzzlePoint;

        public void Initialize(Animator anim, SoldierBot bot, Transform rifleMount, Transform muzzlePoint)
        {
            _anim = anim;
            _bot = bot;
            _rifleMount = rifleMount;
            _muzzlePoint = muzzlePoint;
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (_anim == null || !_anim.isHuman) return;

            bool active = _bot != null && !_bot.IsDead && !_bot.IsZombie &&
                          _rifleMount != null && _rifleMount.gameObject.activeInHierarchy;

            if (!active)
            {
                _anim.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
                _anim.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);
                _anim.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
                _anim.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0f);
                _anim.SetIKHintPositionWeight(AvatarIKHint.RightElbow, 0f);
                _anim.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, 0f);
                return;
            }

            Transform chest = _anim.GetBoneTransform(HumanBodyBones.UpperChest)
                           ?? _anim.GetBoneTransform(HumanBodyBones.Chest);
            if (chest == null) return;

            Transform root = _anim.transform;
            Vector3 charR = root.right;
            Vector3 charU = root.up;
            Vector3 charF = root.forward;

            // Keep the rifle cleanly across the chest/right shoulder, synced to spine breathing/bob
            Vector3 mountPos = chest.position + charR * 0.14f - charU * 0.08f + charF * 0.24f;
            Vector3 aimDir = (charF - charR * 0.22f + charU * 0.03f).normalized;

            _rifleMount.position = mountPos;
            _rifleMount.rotation = Quaternion.LookRotation(aimDir, charU) * Quaternion.Euler(0f, -90f, 0f);

            if (_muzzlePoint != null)
            {
                _muzzlePoint.position = mountPos + aimDir * 0.44f + charU * 0.04f;
                _muzzlePoint.rotation = Quaternion.LookRotation(aimDir, charU);
            }

            Vector3 rightGrip = mountPos - aimDir * 0.05f - charU * 0.045f;
            Vector3 leftGrip = mountPos + aimDir * 0.23f - charU * 0.015f;
            Vector3 rightElbow = chest.position + charR * 0.42f - charU * 0.22f - charF * 0.04f;
            Vector3 leftElbow = chest.position - charR * 0.34f - charU * 0.22f + charF * 0.08f;

            _anim.SetIKPositionWeight(AvatarIKGoal.RightHand, 1f);
            _anim.SetIKPosition(AvatarIKGoal.RightHand, rightGrip);
            _anim.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);

            _anim.SetIKPositionWeight(AvatarIKGoal.LeftHand, 1f);
            _anim.SetIKPosition(AvatarIKGoal.LeftHand, leftGrip);
            _anim.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0f);

            _anim.SetIKHintPositionWeight(AvatarIKHint.RightElbow, 0.85f);
            _anim.SetIKHintPosition(AvatarIKHint.RightElbow, rightElbow);
            _anim.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, 0.85f);
            _anim.SetIKHintPosition(AvatarIKHint.LeftElbow, leftElbow);
        }
    }
}
