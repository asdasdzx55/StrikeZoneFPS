using System.IO;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEngine;

namespace StrikeZone
{
    public static class NetworkSetupBuilder
    {
        [MenuItem("StrikeZone/Build Network Prefabs & Settings")]
        public static void BuildNetworkPrefabs()
        {
            Directory.CreateDirectory("Assets/Prefabs/Network");
            Directory.CreateDirectory("Assets/Resources/Network");

            // 1. NetworkMatchSync.prefab
            string syncPath = "Assets/Prefabs/Network/NetworkMatchSync.prefab";
            GameObject syncTemp = new GameObject("NetworkMatchSync");
            syncTemp.AddComponent<NetworkObject>();
            syncTemp.AddComponent<NetworkMatchSync>();
            GameObject syncPrefab = PrefabUtility.SaveAsPrefabAsset(syncTemp, syncPath);
            Object.DestroyImmediate(syncTemp);

            // 2. NetworkPlayerAvatar.prefab
            string avatarPath = "Assets/Prefabs/Network/NetworkPlayerAvatar.prefab";
            GameObject avatarTemp = new GameObject("NetworkPlayerAvatar");
            avatarTemp.AddComponent<NetworkObject>();
            var netTr = avatarTemp.AddComponent<NetworkTransform>();
            netTr.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
            netTr.UseHalfFloatPrecision = false;
            netTr.UseUnreliableDeltas = true;
            netTr.Interpolate = true;
            netTr.PositionThreshold = 0.001f;
            netTr.RotAngleThreshold = 0.25f;

            var avatarComp = avatarTemp.AddComponent<NetworkPlayerAvatar>();
            var hpBar = avatarTemp.AddComponent<BotHealthBar>();

            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(avatarTemp.transform, false);

            Animator charAnim = null;
            Renderer[] tintRenderers = new Renderer[0];
            GameObject soldierAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/SwatSoldier.prefab");
            if (soldierAsset != null)
            {
                GameObject soldierModel = Object.Instantiate(soldierAsset, visualRoot.transform);
                soldierModel.name = "SoldierMesh";
                foreach (var c in soldierModel.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
                foreach (var hb in soldierModel.GetComponentsInChildren<Hitbox>(true))
                    Object.DestroyImmediate(hb);
                charAnim = soldierModel.GetComponentInChildren<Animator>(true);
                if (charAnim != null)
                {
                    charAnim.applyRootMotion = false;
                    charAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                }
                tintRenderers = soldierModel.GetComponentsInChildren<Renderer>(true);
                foreach (var smr in soldierModel.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    smr.updateWhenOffscreen = true;
            }

            GameObject rifleProp = null;
            GameObject rifleAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Weapons/Rifle_HK416_FPS.prefab");
            if (rifleAsset != null)
            {
                rifleProp = Object.Instantiate(rifleAsset, visualRoot.transform);
                rifleProp.name = "RemoteRifle";
                rifleProp.transform.localPosition = new Vector3(0.20f, 1.24f, 0.36f);
                rifleProp.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                rifleProp.transform.localScale = Vector3.one * 1.45f;
                foreach (var c in rifleProp.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
            }

            // Remote Body Hitbox
            GameObject bodyHbObj = new GameObject("AvatarBodyHitbox");
            bodyHbObj.transform.SetParent(avatarTemp.transform, false);
            var bodyCol = bodyHbObj.AddComponent<CapsuleCollider>();
            bodyCol.center = new Vector3(0f, 0.85f, 0f);
            bodyCol.radius = 0.34f;
            bodyCol.height = 1.25f;
            var bodyHb = bodyHbObj.AddComponent<Hitbox>();
            bodyHb.isHeadshot = false;
            bodyHb.multiplier = 1f;
            bodyHb.ownerAvatar = avatarComp;

            // Remote Head Hitbox
            GameObject headHbObj = new GameObject("AvatarHeadHitbox");
            headHbObj.transform.SetParent(avatarTemp.transform, false);
            var headCol = headHbObj.AddComponent<SphereCollider>();
            headCol.center = new Vector3(0f, 1.65f, 0f);
            headCol.radius = 0.22f;
            var headHb = headHbObj.AddComponent<Hitbox>();
            headHb.isHeadshot = true;
            headHb.multiplier = 2.5f;
            headHb.ownerAvatar = avatarComp;

            SerializedObject avSo = new SerializedObject(avatarComp);
            avSo.FindProperty("visualRoot").objectReferenceValue = visualRoot;
            avSo.FindProperty("animator").objectReferenceValue = charAnim;
            avSo.FindProperty("rifleProp").objectReferenceValue = rifleProp;
            avSo.FindProperty("overheadHealthBar").objectReferenceValue = hpBar;
            SerializedProperty tintProp = avSo.FindProperty("teamTintRenderers");
            tintProp.arraySize = tintRenderers.Length;
            for (int i = 0; i < tintRenderers.Length; i++)
                tintProp.GetArrayElementAtIndex(i).objectReferenceValue = tintRenderers[i];
            SerializedProperty hbProp = avSo.FindProperty("hitboxColliders");
            hbProp.arraySize = 2;
            hbProp.GetArrayElementAtIndex(0).objectReferenceValue = bodyCol;
            hbProp.GetArrayElementAtIndex(1).objectReferenceValue = headCol;
            avSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject avatarPrefab = PrefabUtility.SaveAsPrefabAsset(avatarTemp, avatarPath);
            Object.DestroyImmediate(avatarTemp);

            // 3. DefaultNetworkPrefabs.asset
            string listPath = "Assets/Resources/Network/DefaultNetworkPrefabs.asset";
            NetworkPrefabsList prefabsList = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(listPath);
            if (prefabsList == null)
            {
                prefabsList = ScriptableObject.CreateInstance<NetworkPrefabsList>();
                AssetDatabase.CreateAsset(prefabsList, listPath);
            }
            var existingList = new System.Collections.Generic.List<NetworkPrefab>(prefabsList.PrefabList);
            foreach (var p in existingList) prefabsList.Remove(p);
            prefabsList.Add(new NetworkPrefab { Prefab = avatarPrefab });
            prefabsList.Add(new NetworkPrefab { Prefab = syncPrefab });
            EditorUtility.SetDirty(prefabsList);

            // 4. StrikeZoneNetworkRoot.prefab in Resources/Network/
            string rootPath = "Assets/Resources/Network/StrikeZoneNetworkRoot.prefab";
            GameObject rootTemp = new GameObject("StrikeZoneNetworkRoot");
            UnityTransport utp = rootTemp.AddComponent<UnityTransport>();
            utp.UseWebSockets = true;
            utp.UseEncryption = true;
            utp.HeartbeatTimeoutMS = 1500;
            utp.ConnectTimeoutMS = 2000;
            utp.MaxConnectAttempts = 30;
            utp.DisconnectTimeoutMS = 45000;
            NetworkManager nm = rootTemp.AddComponent<NetworkManager>();
            nm.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = utp,
                PlayerPrefab = avatarPrefab,
                TickRate = 30,
                EnableSceneManagement = true,
                ForceSamePrefabs = true,
                AutoSpawnPlayerPrefabClientSide = true,
                LoadSceneTimeOut = 60
            };
            nm.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(prefabsList);

            var svc = rootTemp.AddComponent<NetworkSessionService>();
            SerializedObject svcSo = new SerializedObject(svc);
            svcSo.FindProperty("networkMatchSyncPrefab").objectReferenceValue = syncPrefab;
            svcSo.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(rootTemp, rootPath);
            Object.DestroyImmediate(rootTemp);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[NetworkSetupBuilder] Built NetworkMatchSync, NetworkPlayerAvatar, DefaultNetworkPrefabs, and StrikeZoneNetworkRoot cleanly!");
        }
    }
}
