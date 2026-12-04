#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using RPG.Pet;
using RPG.Enemy;

namespace RPG.EditorTools
{
    public class SetupBossEggSystem
    {
        [MenuItem("Tools/Complete Boss Egg & Pet System Setup")]
        public static void ExecuteSetup()
        {
            // 1. Tạo các thư mục nếu chưa tồn tại
            EnsureFolder("Assets/Database/Pet/Eggs");
            EnsureFolder("Assets/Prefabs/TuitenDu/Pets/Eggs");

            // 2. Tìm 4 PetData có sẵn
            string[] petGuids = AssetDatabase.FindAssets("t:PetData");
            List<PetData> petDatas = new List<PetData>();
            foreach (string guid in petGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                PetData data = AssetDatabase.LoadAssetAtPath<PetData>(path);
                if (data != null && !petDatas.Contains(data))
                {
                    petDatas.Add(data);
                }
            }

            // 3. Tạo Data Trứng Boss (SO_PetEgg_Boss.asset) tại Assets/Database/Pet/Eggs/
            string eggDataPath = "Assets/Database/Pet/Eggs/SO_PetEgg_Boss.asset";
            PetEggData eggData = AssetDatabase.LoadAssetAtPath<PetEggData>(eggDataPath);
            if (eggData == null)
            {
                eggData = ScriptableObject.CreateInstance<PetEggData>();
                AssetDatabase.CreateAsset(eggData, eggDataPath);
            }

            SerializedObject eggSO = new SerializedObject(eggData);
            eggSO.FindProperty("eggName").stringValue = "Trứng Linh Thú Cổ Đại";
            eggSO.FindProperty("description").stringValue = "Trứng rớt ra từ Boss. Có thể ấp trong máy ấp để ngẫu nhiên nhận được Linh Thú (Rùa, Hổ, Rồng, Phượng).";
            eggSO.FindProperty("incubationTimeSeconds").floatValue = 30f;

            SerializedProperty poolProp = eggSO.FindProperty("hatchPool");
            SerializedProperty weightsProp = eggSO.FindProperty("hatchWeights");
            poolProp.ClearArray();
            weightsProp.ClearArray();

            for (int i = 0; i < petDatas.Count; i++)
            {
                poolProp.InsertArrayElementAtIndex(i);
                poolProp.GetArrayElementAtIndex(i).objectReferenceValue = petDatas[i];

                weightsProp.InsertArrayElementAtIndex(i);
                weightsProp.GetArrayElementAtIndex(i).floatValue = 25f;
            }
            eggSO.ApplyModifiedProperties();
            EditorUtility.SetDirty(eggData);

            // 4. Tạo Prefab Trứng Rớt (PF_PetEggItem.prefab) tại Assets/Prefabs/TuitenDu/Pets/Eggs/
            string eggPrefabPath = "Assets/Prefabs/TuitenDu/Pets/Eggs/PF_PetEggItem.prefab";
            GameObject eggPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(eggPrefabPath);
            if (eggPrefab == null)
            {
                GameObject tempGO = new GameObject("PF_PetEggItem", typeof(SpriteRenderer), typeof(CircleCollider2D), typeof(Rigidbody2D), typeof(PetEggItem));

                // CircleCollider2D
                CircleCollider2D col = tempGO.GetComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.35f;

                // Rigidbody2D
                Rigidbody2D rb = tempGO.GetComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.gravityScale = 0f;
                rb.linearDamping = 3f;

                // PetEggItem
                PetEggItem eggItem = tempGO.GetComponent<PetEggItem>();
                SerializedObject itemSO = new SerializedObject(eggItem);
                itemSO.FindProperty("eggData").objectReferenceValue = eggData;
                itemSO.ApplyModifiedProperties();

                eggPrefab = PrefabUtility.SaveAsPrefabAsset(tempGO, eggPrefabPath);
                Object.DestroyImmediate(tempGO);
            }
            else
            {
                PetEggItem eggItem = eggPrefab.GetComponent<PetEggItem>();
                if (eggItem != null)
                {
                    SerializedObject itemSO = new SerializedObject(eggItem);
                    itemSO.FindProperty("eggData").objectReferenceValue = eggData;
                    itemSO.ApplyModifiedProperties();
                    EditorUtility.SetDirty(eggPrefab);
                }
            }

            // 5. Gắn BossEggDropper vào 2 Prefab Boss
            string[] bossPaths = new string[]
            {
                "Assets/Prefabs/TuitenDu/EnemyBoss/Boss_MaCay_Map_1/Boss_MaCay.prefab",
                "Assets/Prefabs/TuitenDu/EnemyBoss/Boss_Vampiers/Boss_Vampiers.prefab"
            };

            foreach (string bossPath in bossPaths)
            {
                GameObject bossGO = AssetDatabase.LoadAssetAtPath<GameObject>(bossPath);
                if (bossGO != null)
                {
                    BossEggDropper dropper = bossGO.GetComponent<BossEggDropper>();
                    if (dropper == null)
                    {
                        dropper = bossGO.AddComponent<BossEggDropper>();
                    }

                    SerializedObject dropperSO = new SerializedObject(dropper);
                    dropperSO.FindProperty("dropChance").floatValue = 1.0f; // 100% rớt trứng khi test
                    dropperSO.FindProperty("eggData").objectReferenceValue = eggData;
                    dropperSO.FindProperty("eggPrefab").objectReferenceValue = eggPrefab;
                    dropperSO.ApplyModifiedProperties();

                    EditorUtility.SetDirty(bossGO);
                    Debug.Log($"✅ [SetupBossEggSystem] Đã gắn BossEggDropper vào Boss Prefab: {bossGO.name}");
                }
            }

            // 6. Gắn PetManager & PetEggInventory vào Scene nếu đang mở
            PetManager petManager = Object.FindFirstObjectByType<PetManager>();
            if (petManager == null)
            {
                GameObject gm = GameObject.Find("GameManager") ?? new GameObject("GameManager");
                petManager = gm.AddComponent<PetManager>();
            }
            if (petManager != null)
            {
                SerializedObject pmSO = new SerializedObject(petManager);
                SerializedProperty availableProp = pmSO.FindProperty("availablePetDatas");
                availableProp.ClearArray();
                for (int i = 0; i < petDatas.Count; i++)
                {
                    availableProp.InsertArrayElementAtIndex(i);
                    availableProp.GetArrayElementAtIndex(i).objectReferenceValue = petDatas[i];
                }
                pmSO.ApplyModifiedProperties();
                EditorUtility.SetDirty(petManager);
            }

            PetEggInventory eggInv = Object.FindFirstObjectByType<PetEggInventory>();
            if (eggInv == null)
            {
                GameObject gm = GameObject.Find("GameManager") ?? new GameObject("GameManager");
                eggInv = gm.AddComponent<PetEggInventory>();
            }
            if (eggInv != null)
            {
                SerializedObject invSO = new SerializedObject(eggInv);
                SerializedProperty regProp = invSO.FindProperty("registeredEggDatas");
                bool exists = false;
                for (int i = 0; i < regProp.arraySize; i++)
                {
                    if (regProp.GetArrayElementAtIndex(i).objectReferenceValue == eggData)
                    {
                        exists = true; break;
                    }
                }
                if (!exists)
                {
                    regProp.InsertArrayElementAtIndex(regProp.arraySize);
                    regProp.GetArrayElementAtIndex(regProp.arraySize - 1).objectReferenceValue = eggData;
                }
                invSO.ApplyModifiedProperties();
                EditorUtility.SetDirty(eggInv);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"🎉 [SetupBossEggSystem] HOÀN TẤT SETUP!\n" +
                      $"1. Data Trứng Boss: {eggDataPath}\n" +
                      $"2. Prefab Trứng Rớt: {eggPrefabPath}\n" +
                      $"3. Đã gắn BossEggDropper cho các Boss Prefab!");

            EditorUtility.DisplayDialog("✅ Setup Hoàn Tất", 
                "Đã tạo Data Trứng Boss tại Assets/Database/Pet/Eggs/SO_PetEgg_Boss.asset\n\n" +
                "Đã tạo Prefab Trứng Rớt tại Assets/Prefabs/TuitenDu/Pets/Eggs/PF_PetEggItem.prefab\n\n" +
                "Đã tự động gắn BossEggDropper (100% rớt) cho các Boss Ma Cây và Vampire!", "OK");
        }

        private static void EnsureFolder(string path)
        {
            string[] folders = path.Split('/');
            string currentPath = folders[0];
            for (int i = 1; i < folders.Length; i++)
            {
                string nextPath = currentPath + "/" + folders[i];
                if (!AssetDatabase.IsValidFolder(nextPath))
                {
                    AssetDatabase.CreateFolder(currentPath, folders[i]);
                }
                currentPath = nextPath;
            }
        }
    }
}
#endif
