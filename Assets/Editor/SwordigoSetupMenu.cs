#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Swordigo.Core;

namespace Swordigo.EditorTools
{
    [InitializeOnLoad]
    public static class SwordigoSetupMenu
    {
        private const string PreviewName = "SwordigoScenePreview";

        static SwordigoSetupMenu()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (Object.FindAnyObjectByType<Swordigo.World.BakedRoomMeta>() != null) return;
                if (System.IO.File.Exists("Assets/Scenes/World/001_town_herohouse.unity")) return;
                if (GameObject.Find(PreviewName) == null)
                {
                    BuildVisibleScene(false);
                }
            };
        }

        [MenuItem("Swordigo/Build Visible Scene Now")]
        public static void BuildVisibleSceneMenu()
        {
            BuildVisibleScene(true);
        }

        [MenuItem("Swordigo/Play Swordigo (Auto-Setup)")]
        public static void PlaySwordigo()
        {
            var oldPreview = GameObject.Find(PreviewName);
            if (oldPreview != null) Object.DestroyImmediate(oldPreview);

            if (Object.FindAnyObjectByType<SwordigoBootstrap>() == null)
            {
                var root = new GameObject("SwordigoGameRoot");
                root.AddComponent<SwordigoBootstrap>();
            }
            EditorApplication.isPlaying = true;
        }

        private static void BuildVisibleScene(bool markDirty)
        {
            var existing = GameObject.Find(PreviewName);
            if (existing != null) Object.DestroyImmediate(existing);

            var root = new GameObject(PreviewName);
            var rootTr = root.transform;

            // Ensure Main Camera matches Swordigo's royal-blue sky & framing
            var cam = Camera.main;
            if (cam == null)
            {
                var cgo = new GameObject("Main Camera");
                cgo.tag = "MainCamera";
                cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.25f, 0.90f);
            cam.fieldOfView = 42f;
            cam.transform.position = new Vector3(1.5f, 2.8f, -13.5f);
            cam.transform.rotation = Quaternion.Euler(4f, 0f, 0f);

            // Ensure sun light
            var light = Object.FindAnyObjectByType<Light>();
            if (light != null)
            {
                light.intensity = 1.25f;
                light.color = new Color(1f, 0.96f, 0.88f);
                light.transform.rotation = Quaternion.Euler(32f, -24f, 0f);
            }

            var earthMat = ProceduralTextures.MakeLitMaterial(Color.white, ProceduralTextures.GetEarthRockTexture(), 0.08f, 0f, new Vector2(1.5f, 1f));
            var grassMat = ProceduralTextures.MakeLitMaterial(Color.white, ProceduralTextures.GetGrassTopTexture(), 0.12f, 0f, new Vector2(2f, 1f));
            var woodMat = ProceduralTextures.MakeLitMaterial(Color.white, ProceduralTextures.GetWoodTexture(), 0.1f);
            var stoneMat = ProceduralTextures.MakeLitMaterial(new Color(0.68f, 0.68f, 0.72f), ProceduralTextures.GetStoneFloorTexture(), 0.18f);

            // Background hills, snow peaks & clouds
            var greenHillMat = ProceduralTextures.MakeLitMaterial(new Color(0.06f, 0.48f, 0.08f), null, 0.05f);
            var whiteSnowMat = ProceduralTextures.MakeLitMaterial(new Color(0.96f, 0.98f, 1f), null, 0.05f);
            for (int i = -18; i <= 26; i += 14)
            {
                var hill = MakeBox(PrimitiveType.Sphere, "Hill", rootTr, new Vector3(i, -4f, 16f), new Vector3(16f, 18f, 6f), greenHillMat);
                Object.DestroyImmediate(hill.GetComponent<Collider>());
            }
            Vector3[] peaks = { new Vector3(-11f, 2f, 22f), new Vector3(3.5f, 3f, 22f), new Vector3(20f, 2.5f, 22f) };
            foreach (var p in peaks)
            {
                var mnt = MakeBox(PrimitiveType.Cube, "SnowPeak", rootTr, p, new Vector3(10f, 10f, 3f), whiteSnowMat);
                mnt.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
                Object.DestroyImmediate(mnt.GetComponent<Collider>());
            }

            // Grass-capped platforms (Cairnwood Forest)
            MakeGrassPlatform(rootTr, new Vector3(-10f, -2.5f, 0f), new Vector3(14f, 5f, 4f), earthMat, grassMat);
            MakeGrassPlatform(rootTr, new Vector3(5f, -2.0f, 0f), new Vector3(20f, 4.6f, 4f), earthMat, grassMat);
            MakeGrassPlatform(rootTr, new Vector3(-4.5f, 3.2f, 0f), new Vector3(12f, 1.4f, 3.6f), earthMat, grassMat);
            MakeGrassPlatform(rootTr, new Vector3(4.5f, 5.2f, 0f), new Vector3(4.2f, 1.1f, 3.0f), earthMat, grassMat);
            MakeGrassPlatform(rootTr, new Vector3(11.5f, 6.2f, 0f), new Vector3(9.0f, 1.1f, 3.2f), earthMat, grassMat);

            // Healing fountain, signpost, tree & chest
            MakeBox(PrimitiveType.Cylinder, "HealingFountain", rootTr, new Vector3(-3.8f, 4.35f, 0.4f), new Vector3(1.5f, 0.45f, 1.5f), stoneMat);
            MakeBox(PrimitiveType.Cube, "Signpost", rootTr, new Vector3(11.5f, 1.1f, 1.2f), new Vector3(1.5f, 0.65f, 0.16f), woodMat);
            MakeBox(PrimitiveType.Cylinder, "TreeTrunk", rootTr, new Vector3(-9.2f, 6.0f, -1.2f), new Vector3(0.65f, 2.1f, 0.65f), woodMat);
            MakeBox(PrimitiveType.Sphere, "TreeCrown", rootTr, new Vector3(-9.2f, 8.3f, -1.2f), new Vector3(3.2f, 2.8f, 2.6f), ProceduralTextures.MakeLitMaterial(new Color(0.14f, 0.62f, 0.12f)));
            MakeBox(PrimitiveType.Cube, "Chest", rootTr, new Vector3(11.2f, 7.15f, 0f), new Vector3(1.25f, 0.8f, 0.9f), woodMat);

            // Hero preview silhouette
            var hero = new GameObject("Hero_Preview");
            hero.transform.SetParent(rootTr, false);
            hero.transform.position = new Vector3(0.5f, 0.35f, 0f);
            MakeBox(PrimitiveType.Cube, "Tunic", hero.transform, new Vector3(0f, 0.72f, 0f), new Vector3(0.38f, 0.52f, 0.42f), ProceduralTextures.MakeLitMaterial(new Color(0.18f, 0.68f, 0.16f)));
            MakeBox(PrimitiveType.Cube, "Head", hero.transform, new Vector3(0f, 1.24f, 0f), new Vector3(0.44f, 0.44f, 0.44f), ProceduralTextures.MakeLitMaterial(new Color(0.96f, 0.80f, 0.66f)));
            MakeBox(PrimitiveType.Cube, "BlueHair", hero.transform, new Vector3(-0.08f, 1.44f, 0f), new Vector3(0.56f, 0.28f, 0.50f), ProceduralTextures.MakeLitMaterial(new Color(0.08f, 0.24f, 0.82f)));

            // Bush Beetle preview
            MakeBox(PrimitiveType.Sphere, "BushBeetle_Preview", rootTr, new Vector3(4.2f, 2.2f, 0f), new Vector3(1.55f, 1.32f, 1.25f), ProceduralTextures.MakeLitMaterial(new Color(0.54f, 0.72f, 0.36f)));

            if (markDirty)
            {
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            }
            if (SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.LookAt(new Vector3(1.5f, 2.5f, 0f), Quaternion.Euler(6f, 0f, 0f), 16f);
            }
        }

        private static void MakeGrassPlatform(Transform parent, Vector3 center, Vector3 size, Material earthMat, Material grassMat)
        {
            var rock = MakeBox(PrimitiveType.Cube, "GrassPlatform", parent, center, size, earthMat);
            var cap = MakeBox(PrimitiveType.Cube, "GrassCap", rock.transform, new Vector3(0f, 0.46f, 0f), new Vector3(1.03f, Mathf.Clamp(0.45f / size.y, 0.14f, 0.35f), 1.04f), grassMat);
            Object.DestroyImmediate(cap.GetComponent<Collider>());
        }

        private static GameObject MakeBox(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = mat;
            return go;
        }
    }
}
#endif
