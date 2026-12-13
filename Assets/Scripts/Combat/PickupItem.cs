using System.Collections;
using UnityEngine;

namespace StrikeZone
{
    public enum PickupType
    {
        Ammo,
        Medkit,
        Cash,
        Antidote
    }

    /// <summary>
    /// Tactical world pickup (Ammo Crate or Medkit) with palette glow, bobbing rotation, and respawn/drop support.
    /// </summary>
    public class PickupItem : MonoBehaviour
    {
        public PickupType pickupType = PickupType.Ammo;
        public int healAmount = 35;
        public float respawnSeconds = 18f;
        public bool oneShotDrop = false;

        private bool _available = true;
        private Vector3 _basePos;
        private Renderer[] _renderers;
        private Collider _triggerCol;

        public static PickupItem SpawnRuntimeDrop(PickupType type, Vector3 worldPos)
        {
            GameObject go = new GameObject(type == PickupType.Ammo ? "DroppedAmmoPack" : "DroppedMedkit");
            go.transform.position = worldPos + Vector3.up * 0.45f;
            PickupItem item = go.AddComponent<PickupItem>();
            item.pickupType = type;
            item.oneShotDrop = true;
            item.BuildVisual();
            return item;
        }

        private void Awake()
        {
            _basePos = transform.position;
            EnsureCollider();
            if (transform.childCount == 0)
                BuildVisual();
            _renderers = GetComponentsInChildren<Renderer>(true);
        }

        private void Update()
        {
            if (!_available) return;
            transform.Rotate(Vector3.up, 72f * Time.deltaTime, Space.World);
            transform.position = _basePos + Vector3.up * (Mathf.Sin(Time.time * 2.4f) * 0.08f);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_available) return;
            PlayerFPSController player = other.GetComponentInParent<PlayerFPSController>();
            if (player == null || player.IsDead) return;

            bool consumed = false;
            if (pickupType == PickupType.Antidote)
            {
                consumed = true;
                ShowFeedback("ANTIDOTE SECURED! SAVING HUMANITY...", Palette.HealthGreen);
                StoryMissionManager.Instance?.CollectAntidote();
            }
            else if (pickupType == PickupType.Cash)
            {
                GameLoop.Instance?.AddBonusPoints(150, "+150 PTS  SUPPLY CRATE");
                consumed = true;
            }
            else if (pickupType == PickupType.Medkit)
            {
                if (player.Health < player.MaxHealth)
                {
                    if (NetworkSessionService.IsOnlineActive && NetworkPlayerAvatar.LocalAvatar != null)
                        NetworkPlayerAvatar.LocalAvatar.RequestMedkitHealServerRpc(player.MaxHealth);
                    else
                        player.HealFull();
                    consumed = true;
                    ShowFeedback("+FULL HP", Palette.HealthGreen);
                }
            }
            else
            {
                if (player.Arsenal != null)
                {
                    player.Arsenal.AddReserveAmmo(30, 12);
                    player.Arsenal.AddGrenades(1);
                    consumed = true;
                    ShowFeedback("+AMMO  +1 FRAG", Palette.Accent);
                }
            }

            if (!consumed) return;
            AudioManager.Instance?.PlayBuyConfirm();
            VfxPool.Instance?.SpawnImpact(transform.position, Vector3.up, false);

            if (oneShotDrop)
                Destroy(gameObject);
            else
                StartCoroutine(RespawnRoutine());
        }

        private void ShowFeedback(string text, Color col)
        {
            if (GameLoop.Instance != null)
            {
                // Surface pickup toast on HUD via a brief score refresh / popup helper
                GameLoop.Instance.NotifyPickup(text, col);
            }
        }

        private IEnumerator RespawnRoutine()
        {
            _available = false;
            SetVisualActive(false);
            yield return new WaitForSeconds(respawnSeconds);
            _available = true;
            SetVisualActive(true);
        }

        private void SetVisualActive(bool active)
        {
            if (_triggerCol != null) _triggerCol.enabled = active;
            if (_renderers != null)
            {
                for (int i = 0; i < _renderers.Length; i++)
                    if (_renderers[i] != null) _renderers[i].enabled = active;
            }
        }

        private void EnsureCollider()
        {
            SphereCollider sc = GetComponent<SphereCollider>();
            if (sc == null) sc = gameObject.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 1.05f;
            _triggerCol = sc;
        }

        public void BuildVisual()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Color mainCol = pickupType == PickupType.Antidote
                ? new Color(0.15f, 0.95f, 0.85f)
                : (pickupType == PickupType.Medkit ? Palette.HealthGreen : (pickupType == PickupType.Cash ? Palette.WeaponGold : Palette.Accent));

            Material boxMat = new Material(urpLit);
            boxMat.SetColor("_BaseColor", pickupType == PickupType.Cash ? Palette.WeaponOlive : (pickupType == PickupType.Antidote ? new Color(0.08f, 0.25f, 0.30f) : Palette.Trim));
            boxMat.SetFloat("_Metallic", 0.55f);
            boxMat.SetFloat("_Smoothness", 0.45f);

            Material glowMat = new Material(urpLit);
            glowMat.SetColor("_BaseColor", mainCol);
            glowMat.EnableKeyword("_EMISSION");
            glowMat.SetColor("_EmissionColor", mainCol * 1.5f);

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "PackBody";
            body.transform.SetParent(transform, false);
            body.transform.localScale = new Vector3(0.42f, 0.24f, 0.30f);
            Destroy(body.GetComponent<Collider>());
            body.GetComponent<Renderer>().sharedMaterial = boxMat;

            GameObject stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stripe.name = "PackStripe";
            stripe.transform.SetParent(transform, false);
            stripe.transform.localPosition = new Vector3(0f, 0.13f, 0f);
            stripe.transform.localScale = new Vector3(0.32f, 0.04f, 0.12f);
            Destroy(stripe.GetComponent<Collider>());
            stripe.GetComponent<Renderer>().sharedMaterial = glowMat;

            if (pickupType == PickupType.Medkit)
            {
                GameObject cross = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cross.name = "PackCross";
                cross.transform.SetParent(transform, false);
                cross.transform.localPosition = new Vector3(0f, 0.13f, 0f);
                cross.transform.localScale = new Vector3(0.12f, 0.04f, 0.26f);
                Destroy(cross.GetComponent<Collider>());
                cross.GetComponent<Renderer>().sharedMaterial = glowMat;
            }
            else if (pickupType == PickupType.Antidote)
            {
                GameObject vial = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                vial.name = "AntidoteVial";
                vial.transform.SetParent(transform, false);
                vial.transform.localPosition = new Vector3(0f, 0.42f, 0f);
                vial.transform.localScale = new Vector3(0.18f, 0.32f, 0.18f);
                Destroy(vial.GetComponent<Collider>());
                vial.GetComponent<Renderer>().sharedMaterial = glowMat;

                GameObject halo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                halo.name = "AntidoteHalo";
                halo.transform.SetParent(transform, false);
                halo.transform.localPosition = new Vector3(0f, 0.42f, 0f);
                halo.transform.localScale = new Vector3(0.55f, 0.03f, 0.55f);
                Destroy(halo.GetComponent<Collider>());
                halo.GetComponent<Renderer>().sharedMaterial = glowMat;
            }
            _renderers = GetComponentsInChildren<Renderer>(true);
        }
    }
}
