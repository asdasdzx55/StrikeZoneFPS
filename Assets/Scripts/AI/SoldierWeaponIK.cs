using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Attached to the Animator GameObject of humanoid bots so both arms and hands
    /// physically grip the HK416 rifle with target aim-pitch, breathing sway, and firing recoil kick.
    /// </summary>
    public class SoldierWeaponIK : MonoBehaviour
    {
        private Animator _anim;
        private SoldierBot _bot;
        private Transform _rifleMount;
        private Transform _muzzlePoint;
        private Transform _aimTarget;
        private float _recoilKick;
        private float _aimPitch;
        private float _phaseSeed;

        public void Initialize(Animator anim, SoldierBot bot, Transform rifleMount, Transform muzzlePoint)
        {
            _anim = anim;
            _bot = bot;
            _rifleMount = rifleMount;
            _muzzlePoint = muzzlePoint;
            _phaseSeed = Mathf.Abs(GetInstanceID() % 100) * 0.13f;
        }

        public void SetAimTarget(Transform target) => _aimTarget = target;

        public void RecordShotRecoil() => _recoilKick = Mathf.Min(0.065f, _recoilKick + 0.032f);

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

            _recoilKick = Mathf.Lerp(_recoilKick, 0f, Time.deltaTime * 14f);

            float targetPitch = 0f;
            if (_aimTarget != null)
            {
                Vector3 toAim = (_aimTarget.position + Vector3.up * 1.15f) - chest.position;
                float horiz = new Vector2(toAim.x, toAim.z).magnitude;
                if (horiz > 0.5f)
                    targetPitch = Mathf.Clamp(Mathf.Atan2(toAim.y, horiz), -0.42f, 0.42f);
            }
            _aimPitch = Mathf.Lerp(_aimPitch, targetPitch, Time.deltaTime * 10f);

            Transform root = _anim.transform;
            Vector3 charR = root.right;
            Vector3 charU = root.up;
            Vector3 charF = root.forward;

            float breath = Mathf.Sin(Time.time * 2.4f + _phaseSeed) * 0.008f;
            Vector3 mountPos = chest.position
                             + charR * 0.14f
                             + charU * (-0.075f + breath + _recoilKick * 0.35f)
                             + charF * (0.245f - _recoilKick);

            float recoilPitchUp = _recoilKick * 3.8f;
            Vector3 aimDir = (charF - charR * 0.20f + charU * (0.03f + Mathf.Sin(_aimPitch) + recoilPitchUp)).normalized;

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
