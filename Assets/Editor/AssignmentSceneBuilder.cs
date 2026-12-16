using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SimulationCourse.EditorTools
{
    /// <summary>
    /// Собирает сцену и префабы для задания «Пушка и мишени».
    /// Запуск из редактора: SimulationCourse → Build Assignment Scene.
    /// Запуск из консоли: Unity.exe -batchmode -projectPath ... -executeMethod SimulationCourse.EditorTools.AssignmentSceneBuilder.Build -quit
    /// </summary>
    public static class AssignmentSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/01-CannonAndTargets.unity";
        private const string ProjectilePrefabPath = "Assets/Prefabs/Projectile.prefab";
        private const string TargetPrefabPath = "Assets/Prefabs/Target.prefab";
        private const int ProjectileLayer = 6;
        private const int TargetLayer = 7;

        [MenuItem("SimulationCourse/Build Assignment Scene")]
        public static void Build()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory("Assets/Prefabs");
            Directory.CreateDirectory("Assets/Materials");
            Directory.CreateDirectory("Assets/Scripts");
            Directory.CreateDirectory("Assets/Editor");

            EnsureLayer(ProjectileLayer, "Projectile");
            EnsureLayer(TargetLayer, "Target");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Material groundMat = CreateMaterial("Assets/Materials/Ground.mat", "Standard", new Color(0.33f, 0.42f, 0.30f), 0.05f, 0f);
            Material cannonMat = CreateMaterial("Assets/Materials/Cannon.mat", "Standard", new Color(0.20f, 0.24f, 0.32f), 0.45f, 0.55f);
            Material barrelMat = CreateMaterial("Assets/Materials/Barrel.mat", "Standard", new Color(0.55f, 0.60f, 0.70f), 0.55f, 0.7f);
            Material projectileMat = CreateMaterial("Assets/Materials/Projectile.mat", "Standard", new Color(1.0f, 0.82f, 0.15f), 0.25f, 0.2f);
            Material targetMat = CreateMaterial("Assets/Materials/Target.mat", "Standard", new Color(0.95f, 0.30f, 0.18f), 0.2f, 0.1f);
            Material lineMat = CreateMaterial("Assets/Materials/TrajectoryLine.mat", "Sprites/Default", new Color(1.0f, 0.92f, 0.3f), 0f, 0f);

            GameObject targetPrefabAsset = CreateTargetPrefab(targetMat);
            GameObject projectilePrefab = CreateProjectilePrefab(projectileMat);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Камера: видит пушку внизу кадра и зону мишеней в 40 м впереди.
            GameObject cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            cameraGo.transform.position = new Vector3(0f, 7f, -16f);
            cameraGo.transform.rotation = Quaternion.Euler(4.2f, 0f, 0f);
            Camera camera = cameraGo.AddComponent<Camera>();
            camera.fieldOfView = 50f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 500f;
            cameraGo.AddComponent<AudioListener>();

            // Свет
            GameObject lightGo = new GameObject("Directional Light");
            lightGo.transform.position = new Vector3(0f, 10f, 0f);
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;

            // Земля: Plane 10x10 единиц = 300x300 м (масштаб 30), чтобы тяжёлые ядра
            // не улетали за край плоскости. Коллайдер остаётся.
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(30f, 1f, 30f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = groundMat;

            // ---- Пушка ----
            GameObject cannon = new GameObject("CannonRoot");
            cannon.transform.position = Vector3.zero;

            LineRenderer line = cannon.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.alignment = LineAlignment.View;
            line.textureMode = LineTextureMode.Stretch;
            line.startWidth = 0.05f;
            line.endWidth = 0.05f;
            line.numCapVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.sharedMaterial = lineMat;
            line.startColor = new Color(1f, 0.92f, 0.3f, 1f);
            line.endColor = new Color(1f, 0.55f, 0.1f, 0.9f);

            TrajectoryRenderer trajectory = cannon.AddComponent<TrajectoryRenderer>();
            SerializedObject trajectorySo = new SerializedObject(trajectory);
            trajectorySo.FindProperty("_pointsCount").intValue = 400;
            trajectorySo.FindProperty("_widthLine").floatValue = 0.05f;
            trajectorySo.FindProperty("_dragCoefficient").floatValue = 0.47f;
            trajectorySo.FindProperty("_airDensity").floatValue = 1.225f;
            trajectorySo.FindProperty("_wind").vector3Value = Vector3.zero;
            trajectorySo.FindProperty("_obstacleMask").intValue = ~(1 << ProjectileLayer);
            trajectorySo.ApplyModifiedPropertiesWithoutUndo();

            // Основание пушки (без коллайдеров, чтобы SphereCast превью не цеплялся за пушку).
            CreateVisualPrimitive(PrimitiveType.Cylinder, "Base", cannon.transform,
                new Vector3(0f, 0.3f, 0f), Quaternion.identity, new Vector3(1.1f, 0.3f, 1.1f), cannonMat);
            CreateVisualPrimitive(PrimitiveType.Cylinder, "Support", cannon.transform,
                new Vector3(0f, 0.72f, -0.1f), Quaternion.identity, new Vector3(0.4f, 0.18f, 0.4f), cannonMat);
            CreateVisualPrimitive(PrimitiveType.Sphere, "Joint", cannon.transform,
                new Vector3(0f, 1.0f, 0f), Quaternion.identity, new Vector3(0.52f, 0.52f, 0.52f), cannonMat);

            // Ствол смотрит вверх под углом muzzlePitchDegrees (forward = направление выстрела).
            // 25° даёт дугу, которая на дистанции мишеней (37–43 м) проходит на высоте ~4.5–12 м
            // для всех случайных масс/радиусов — как раз в зоне мишеней. При 45° снаряд
            // улетал бы намного выше мишеней.
            const float pivotHeight = 1f;
            const float muzzlePitchDegrees = 25f;
            Quaternion barrelPitch = Quaternion.Euler(-muzzlePitchDegrees, 0f, 0f);
            Vector3 shotDirection = barrelPitch * Vector3.forward;
            float barrelLength = 0.9f;

            // Цилиндр вытянут вдоль локальной оси Y. Чтобы ось Y совпала с направлением
            // выстрела, его нужно повернуть на (90° - угол) вокруг X.
            CreateVisualPrimitive(PrimitiveType.Cylinder, "Barrel", cannon.transform,
                new Vector3(0f, pivotHeight, 0f) + shotDirection * (barrelLength * 0.5f),
                Quaternion.Euler(90f - muzzlePitchDegrees, 0f, 0f),
                new Vector3(0.18f, barrelLength * 0.5f, 0.18f), barrelMat);

            // Дуло — отдельный дочерний объект Muzzle.
            GameObject muzzleGo = new GameObject("Muzzle");
            muzzleGo.transform.SetParent(cannon.transform, false);
            muzzleGo.transform.localPosition = new Vector3(0f, pivotHeight, 0f) + shotDirection * (barrelLength + 0.02f);
            muzzleGo.transform.localRotation = barrelPitch;

            CannonController cannonController = cannon.AddComponent<CannonController>();
            SerializedObject cannonSo = new SerializedObject(cannonController);
            cannonSo.FindProperty("_muzzle").objectReferenceValue = muzzleGo.transform;
            cannonSo.FindProperty("_trajectory").objectReferenceValue = trajectory;
            cannonSo.FindProperty("_projectilePrefab").objectReferenceValue = projectilePrefab;
            cannonSo.FindProperty("_moveSpeed").floatValue = 6f;
            cannonSo.FindProperty("_turnSpeed").floatValue = 90f;
            cannonSo.FindProperty("_muzzleSpeed").floatValue = 35f;
            cannonSo.FindProperty("_massMin").floatValue = 2f;
            cannonSo.FindProperty("_massMax").floatValue = 6f;
            cannonSo.FindProperty("_radiusMin").floatValue = 0.1f;
            cannonSo.FindProperty("_radiusMax").floatValue = 0.2f;
            cannonSo.ApplyModifiedPropertiesWithoutUndo();

            // ---- Спавнер мишеней ----
            GameObject spawnerGo = new GameObject("TargetSpawner");
            spawnerGo.transform.position = new Vector3(0f, 8f, 40f);
            TargetSpawner spawner = spawnerGo.AddComponent<TargetSpawner>();
            SerializedObject spawnerSo = new SerializedObject(spawner);
            spawnerSo.FindProperty("_targetPrefab").objectReferenceValue = targetPrefabAsset;
            // Высота зоны 4–12 м: перекрывает высоту дуги на 37–43 м для всех случайных масс/радиусов.
            spawnerSo.FindProperty("_spawnHalfExtents").vector3Value = new Vector3(16f, 4f, 3f);
            spawnerSo.FindProperty("_maxAlive").intValue = 4;
            spawnerSo.FindProperty("_initialCount").intValue = 2;
            spawnerSo.FindProperty("_spawnInterval").floatValue = 1.5f;
            spawnerSo.FindProperty("_massMin").floatValue = 1f;
            spawnerSo.FindProperty("_massMax").floatValue = 5f;
            spawnerSo.FindProperty("_radiusMin").floatValue = 0.4f;
            spawnerSo.FindProperty("_radiusMax").floatValue = 1f;
            spawnerSo.FindProperty("_speedMin").floatValue = 2f;
            spawnerSo.FindProperty("_speedMax").floatValue = 5f;
            spawnerSo.FindProperty("_lifetimeMin").floatValue = 7f;
            spawnerSo.FindProperty("_lifetimeMax").floatValue = 11f;
            spawnerSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            Debug.Log("[AssignmentBuilder] scene saved=" + saved + " path=" + ScenePath +
                      " projectilePrefab=" + (projectilePrefab != null) +
                      " targetPrefab=" + (targetPrefabAsset != null) +
                      " muzzleForward=" + muzzleGo.transform.forward +
                      " muzzlePos=" + muzzleGo.transform.position);
        }

        private static GameObject CreateProjectilePrefab(Material material)
        {
            GameObject projectile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            projectile.name = "Projectile";
            projectile.layer = ProjectileLayer;
            projectile.GetComponent<MeshRenderer>().sharedMaterial = material;
            projectile.transform.localScale = Vector3.one;

            Rigidbody rb = projectile.AddComponent<Rigidbody>();
            rb.mass = 3f;
            rb.useGravity = true;
            rb.linearDamping = 0f;
            rb.angularDamping = 0.05f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            projectile.AddComponent<QuadraticDrag>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(projectile, ProjectilePrefabPath);
            Object.DestroyImmediate(projectile);
            if (prefab == null) throw new System.Exception("Failed to save projectile prefab");
            return prefab;
        }

        private static GameObject CreateTargetPrefab(Material material)
        {
            GameObject target = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            target.name = "Target";
            target.layer = TargetLayer;
            target.GetComponent<MeshRenderer>().sharedMaterial = material;
            target.transform.localScale = Vector3.one;

            Rigidbody rb = target.AddComponent<Rigidbody>();
            rb.mass = 3f;
            rb.useGravity = false;
            rb.linearDamping = 0f;
            rb.angularDamping = 0f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            target.AddComponent<FlyingTarget>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(target, TargetPrefabPath);
            Object.DestroyImmediate(target);
            if (prefab == null) throw new System.Exception("Failed to save target prefab");
            return prefab;
        }

        private static GameObject CreateVisualPrimitive(PrimitiveType type, string name, Transform parent,
            Vector3 localPosition, Quaternion localRotation, Vector3 localScale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;

            Collider collider = go.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);

            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation;
            go.transform.localScale = localScale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            go.layer = 0;
            return go;
        }

        private static Material CreateMaterial(string path, string shaderName, Color color, float smoothness, float metallic)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) throw new System.Exception("Shader not found: " + shaderName);

            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }

            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void EnsureLayer(int index, string layerName)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0) return;

            SerializedObject tagManager = new SerializedObject(assets[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            if (layers == null || index >= layers.arraySize) return;

            SerializedProperty layer = layers.GetArrayElementAtIndex(index);
            if (string.IsNullOrEmpty(layer.stringValue))
            {
                layer.stringValue = layerName;
                tagManager.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
