using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Crisp world-space billboard health bar above bots so damage &amp; HP drain read immediately.
    /// </summary>
    public class BotHealthBar : MonoBehaviour
    {
        private UnityEngine.UI.Image _fillImg;
        private Canvas _canvas;
        private Camera _cam;
        private float _targetFill = 1f;
        private SoldierBot _ownerBot;
        private NetworkPlayerAvatar _ownerAvatar;
        private bool _aliveFlag = true;

        public void Initialize(TeamSide team)
        {
            _ownerBot = GetComponent<SoldierBot>();
            _ownerAvatar = GetComponent<NetworkPlayerAvatar>();
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                if (transform.GetChild(i).name == "BotHpCanvas")
                    Destroy(transform.GetChild(i).gameObject);
            }
            GameObject cObj = new GameObject("BotHpCanvas");
            cObj.transform.SetParent(transform, false);
            cObj.transform.localPosition = new Vector3(0f, 2.12f, 0f);
            cObj.transform.localScale = Vector3.one * 0.0085f;

            _canvas = cObj.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;

            RectTransform rt = cObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(110f, 14f);

            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Color32[] px = {
                new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255),
                new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255)
            };
            tex.SetPixels32(px);
            tex.Apply();
            Sprite spr = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));

            GameObject bgObj = new GameObject("Bg");
            RectTransform bgRt = bgObj.AddComponent<RectTransform>();
            bgRt.SetParent(rt, false);
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            var bgImg = bgObj.AddComponent<UnityEngine.UI.Image>();
            bgImg.sprite = spr;
            bgImg.color = Palette.PanelDark;

            GameObject fillObj = new GameObject("Fill");
            RectTransform fRt = fillObj.AddComponent<RectTransform>();
            fRt.SetParent(rt, false);
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = new Vector2(2f, 2f);
            fRt.offsetMax = new Vector2(-2f, -2f);
            _fillImg = fillObj.AddComponent<UnityEngine.UI.Image>();
            _fillImg.sprite = spr;
            _fillImg.type = UnityEngine.UI.Image.Type.Filled;
            _fillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            _fillImg.fillAmount = 1f;
            SetTeamColor(team);
        }

        public void SetTeamColor(TeamSide team, bool isBoss = false)
        {
            if (_fillImg != null)
            {
                TeamSide localTeam = GameLoop.Instance != null ? GameLoop.Instance.PlayerTeam : TeamSide.Swat;
                bool isFriendly = team != TeamSide.Zombie && team == localTeam;
                _fillImg.color = isBoss ? Palette.BossCrimson : (team == TeamSide.Zombie ? Palette.ZombieSkin : (isFriendly ? Palette.HealthGreen : Palette.DangerRed));
            }
            if (_canvas != null)
            {
                _canvas.transform.localPosition = new Vector3(0f, isBoss ? 2.45f : 2.12f, 0f);
                _canvas.transform.localScale = Vector3.one * (isBoss ? 0.0115f : 0.0085f);
            }
        }

        public void SetHealthRatio(float ratio01, bool alive)
        {
            _targetFill = Mathf.Clamp01(ratio01);
            _aliveFlag = alive;
            if (_canvas != null)
                _canvas.gameObject.SetActive(alive && _targetFill > 0f);
        }

        private void LateUpdate()
        {
            if (_canvas == null) return;
            bool shouldShow = _aliveFlag && _targetFill > 0f;
            if (shouldShow && _ownerBot != null && _ownerBot.HoldInStandby)
                shouldShow = false;
            if (shouldShow && _ownerAvatar != null && _ownerAvatar.IsOwner)
                shouldShow = false;
            if (shouldShow && _cam == null) _cam = Camera.main;
            if (shouldShow && _cam != null)
            {
                float dist = Vector3.Distance(_cam.transform.position, transform.position);
                float maxVisDist = (_ownerBot != null && (_ownerBot.IsBossZombie || _ownerBot.IsHorrorTitan)) ? 120f : 56f;
                if (dist > maxVisDist) shouldShow = false;
            }
            if (_canvas.gameObject.activeSelf != shouldShow)
                _canvas.gameObject.SetActive(shouldShow);
            if (!shouldShow) return;
            if (_cam != null)
                _canvas.transform.rotation = _cam.transform.rotation;
            if (_fillImg != null)
                _fillImg.fillAmount = Mathf.Lerp(_fillImg.fillAmount, _targetFill, Time.deltaTime * 14f);
        }
    }
}
