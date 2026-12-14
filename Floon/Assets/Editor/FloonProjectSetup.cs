using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// 9~10단계(최적화·빌드 준비)를 메뉴 한 번으로 적용하는 에디터 도구.
// 각 메뉴는 결과를 프로젝트 폴더의 Logs/Floon*.txt 로도 남긴다 (Logs는 .gitignore 대상)
public static class FloonProjectSetup
{
    private const string ScenePath = "Assets/Scenes/PuzzleScene.unity";
    private const string SimulatorSettingsPath = "Assets/XRI/Settings/Resources/XRDeviceSimulatorSettings.asset";
    private const string LightingAssetPath = "Assets/Settings/PuzzleLighting.lighting";

    // VR에서 멀미·흐림을 일으키거나 눈마다 다르게 보이는 화면 효과
    private static readonly string[] VrUnfriendlyEffects =
    {
        "Vignette", "MotionBlur", "FilmGrain", "ChromaticAberration", "LensDistortion", "DepthOfField", "PaniniProjection"
    };

    // ───────────────────────── 9단계: 설정 적용 ─────────────────────────
    [MenuItem("Floon/9단계 설정 적용")]
    private static void ApplyStep9()
    {
        StringBuilder report = new StringBuilder("[Floon] 9단계 설정 적용 결과\n");

        if (!EnsurePuzzleSceneOpen(report)) { WriteReport("FloonSetup.txt", report); return; }

        ApplyRenderPipeline(report);
        ApplyVolumes(report);
        ApplyStaticFlags(report);
        ApplyLights(report);
        ApplyLightProbes(report);
        ApplyBuildScenes(report);
        ApplyPlayerSettings(report);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        report.AppendLine("씬과 에셋 저장 완료");
        WriteReport("FloonSetup.txt", report);
    }

    private static bool EnsurePuzzleSceneOpen(StringBuilder report)
    {
        if (EditorSceneManager.GetActiveScene().path == ScenePath) return true;

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            report.AppendLine("중단: 지금 열린 씬 저장이 취소돼서 PuzzleScene을 열지 못했어요");
            return false;
        }

        EditorSceneManager.OpenScene(ScenePath);
        report.AppendLine("PuzzleScene 열기");
        return true;
    }

    // 품질 단계 중 실제로 PC에서 쓰는 URP 에셋(PC_RPAsset)을 고친다
    private static void ApplyRenderPipeline(StringBuilder report)
    {
        string[] guids = AssetDatabase.FindAssets("PC_RPAsset t:RenderPipelineAsset");
        if (guids.Length == 0)
        {
            report.AppendLine("경고: PC_RPAsset을 찾지 못했어요");
            return;
        }

        RenderPipelineAsset asset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
        SerializedObject so = new SerializedObject(asset);
        SetInt(so, "m_MSAA", 4, report);              // VR은 계단 현상이 크게 보여서 MSAA 4x
        SetBool(so, "m_SupportsHDR", false, report);  // 눈 두 개를 그리는 VR에서 HDR은 비용 대비 효과가 작다
        SetFloat(so, "m_ShadowDistance", 6f, report); // 작업대 주변만 보이니 그림자 거리를 짧게 → 그림자 해상도 상승
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(asset);
        report.AppendLine($"URP({asset.name}): MSAA 4x, HDR 끔, 그림자 거리 6m");
    }

    private static void ApplyVolumes(StringBuilder report)
    {
        Volume[] volumes = Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        HashSet<VolumeProfile> done = new HashSet<VolumeProfile>();

        foreach (Volume volume in volumes)
        {
            VolumeProfile profile = volume.sharedProfile;
            if (profile == null || !done.Add(profile)) continue;

            List<string> turnedOff = new List<string>();
            foreach (VolumeComponent component in profile.components)
            {
                if (VrUnfriendlyEffects.Contains(component.GetType().Name) && component.active)
                {
                    component.active = false;
                    EditorUtility.SetDirty(component);
                    turnedOff.Add(component.GetType().Name);
                }
            }

            EditorUtility.SetDirty(profile);
            report.AppendLine($"Volume 프로필 {profile.name}: 끈 효과 = {(turnedOff.Count > 0 ? string.Join(", ", turnedOff) : "없음(이미 꺼져 있음)")}");
        }

        if (volumes.Length == 0) report.AppendLine("Volume 없음 (건너뜀)");
    }

    // 움직이지 않는 바닥과 작업대만 static → 라이트맵을 받고, 배칭으로 드로우콜 감소
    private static void ApplyStaticFlags(StringBuilder report)
    {
        foreach (string name in new[] { "Floor", "Workbench" })
        {
            GameObject go = FindInScene(name);
            if (go == null)
            {
                report.AppendLine($"경고: {name} 오브젝트가 없어요");
                continue;
            }

            // 원래 켜져 있던 다른 Static 항목(Occluder 등)은 유지하고 두 개만 더한다
            StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(go) | StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic;
            GameObjectUtility.SetStaticEditorFlags(go, flags);
            report.AppendLine($"{name}: Static(Contribute GI, Batching) 설정");
        }
    }

    // 정적인 배경은 구운 빛, 풍선·판처럼 움직이는 것은 실시간 그림자를 받도록 Mixed
    private static void ApplyLights(StringBuilder report)
    {
        foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (light.type != LightType.Directional) continue;
            light.lightmapBakeType = LightmapBakeType.Mixed;
            EditorUtility.SetDirty(light);
            report.AppendLine($"{light.name}: Mode = Mixed");
        }
    }

    // 움직이는 풍선과 판이 구운 간접광을 받을 수 있게 작업대 주변에 3×3×3 프로브
    private static void ApplyLightProbes(StringBuilder report)
    {
        // 꺼져 있는 그룹도 찾아서 다시 실행해도 두 개가 생기지 않게
        LightProbeGroup group = Object.FindFirstObjectByType<LightProbeGroup>(FindObjectsInactive.Include);
        if (group == null)
        {
            GameObject go = new GameObject("Light Probes");
            go.transform.position = new Vector3(0f, 0f, 0.6f);
            group = go.AddComponent<LightProbeGroup>();
            Undo.RegisterCreatedObjectUndo(go, "Create Light Probes");
        }

        List<Vector3> positions = new List<Vector3>();
        foreach (float x in new[] { -1f, 0f, 1f })
        foreach (float y in new[] { 0.3f, 1.0f, 1.7f })
        foreach (float z in new[] { -0.8f, 0f, 0.8f })
        {
            positions.Add(new Vector3(x, y, z));
        }

        group.probePositions = positions.ToArray();
        EditorUtility.SetDirty(group);
        report.AppendLine($"Light Probe Group: 프로브 {positions.Count}개");
    }

    private static void ApplyBuildScenes(StringBuilder report)
    {
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        report.AppendLine("Build Profiles 씬 목록: PuzzleScene 하나만");
    }

    // 헤드셋 없이 실행해도 데스크톱 창이 너무 크게 뜨지 않도록 창 모드 1280×720
    private static void ApplyPlayerSettings(StringBuilder report)
    {
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true; // 헤드셋을 쓰면 PC 창 포커스가 빠지기 쉬워서 멈추지 않게
        report.AppendLine("Player: 창 모드 1280×720, 창 크기 조절 허용, Run In Background 켬");
    }

    // ───────────────────────── 조명 굽기 ─────────────────────────
    [MenuItem("Floon/조명 굽기")]
    private static void BakeLighting()
    {
        StringBuilder report = new StringBuilder("[Floon] 조명 굽기\n");
        if (!EnsurePuzzleSceneOpen(report)) { WriteReport("FloonBake.txt", report); return; }

        LightingSettings settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(LightingAssetPath);
        if (settings == null)
        {
            settings = new LightingSettings { name = "PuzzleLighting" };
            AssetDatabase.CreateAsset(settings, LightingAssetPath);
        }

        settings.bakedGI = true;
        settings.realtimeGI = false;
        settings.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
        settings.lightmapResolution = 20;
        settings.mixedBakeMode = MixedLightingMode.IndirectOnly; // 그림자는 실시간 → 풍선 그림자가 판 위에 보임
        EditorUtility.SetDirty(settings);
        Lightmapping.lightingSettings = settings;

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();

        Lightmapping.bakeCompleted -= OnBakeCompleted;
        Lightmapping.bakeCompleted += OnBakeCompleted;
        bool started = Lightmapping.BakeAsync();
        report.AppendLine(started ? "굽기 시작 (끝나면 FloonBake.txt에 완료가 추가돼요)" : "굽기를 시작하지 못했어요");
        WriteReport("FloonBake.txt", report);
    }

    private static void OnBakeCompleted()
    {
        Lightmapping.bakeCompleted -= OnBakeCompleted;
        EditorSceneManager.SaveOpenScenes();
        File.AppendAllText(ReportPath("FloonBake.txt"), $"굽기 완료, 씬 저장 ({System.DateTime.Now:HH:mm:ss})\n");
    }

    // ───────────────────────── Windows 빌드 ─────────────────────────
    [MenuItem("Floon/Windows 빌드")]
    private static void BuildWindows()
    {
        StringBuilder report = new StringBuilder("[Floon] Windows 빌드\n");
        EditorSceneManager.SaveOpenScenes();

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = "Builds/Floon.exe", // 프로젝트 폴더 기준, .gitignore 대상
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildReport result = BuildPipeline.BuildPlayer(options);
        report.AppendLine($"결과: {result.summary.result}, 오류 {result.summary.totalErrors}개, 경고 {result.summary.totalWarnings}개");
        report.AppendLine($"크기: {result.summary.totalSize / (1024f * 1024f):0.0} MB, 시간: {result.summary.totalTime}");

        foreach (BuildStep step in result.steps)
        foreach (BuildStepMessage message in step.messages)
        {
            if (message.type == LogType.Error || message.type == LogType.Exception)
            {
                report.AppendLine($"오류: {message.content}");
            }
        }

        WriteReport("FloonBuild.txt", report);
    }

    // ───────────────────────── 시뮬레이터 ↔ 헤드셋 ─────────────────────────
    [MenuItem("Floon/시뮬레이터 모드")]
    private static void SimulatorMode() => SetSimulator(true);

    [MenuItem("Floon/헤드셋 테스트 모드")]
    private static void HeadsetMode() => SetSimulator(false);

    // Project Settings > XR Plug-in Management > XR Interaction Toolkit의
    // "Use XR Interaction Simulator in scenes" 체크와 같은 값
    private static void SetSimulator(bool on)
    {
        Object settings = AssetDatabase.LoadMainAssetAtPath(SimulatorSettingsPath);
        if (settings == null)
        {
            Debug.LogWarning($"[Floon] {SimulatorSettingsPath}가 없어요");
            return;
        }

        SerializedObject so = new SerializedObject(settings);
        SerializedProperty auto = so.FindProperty("m_AutomaticallyInstantiateSimulatorPrefab");
        if (auto == null)
        {
            Debug.LogWarning("[Floon] 시뮬레이터 설정 항목을 찾지 못했어요 (XRI 버전 확인)");
            return;
        }
        auto.boolValue = on;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
        Debug.Log(on ? "[Floon] 시뮬레이터 모드: Play하면 XR Interaction Simulator가 켜져요"
                     : "[Floon] 헤드셋 테스트 모드: 시뮬레이터 없이 Quest 3(Link)로 Play해요");
    }

    // ───────────────────────── 검사 ─────────────────────────
    [MenuItem("Floon/검사")]
    private static void Validate()
    {
        StringBuilder report = new StringBuilder("[Floon] 검사\n");
        int problems = 0;

        StageManager manager = Object.FindFirstObjectByType<StageManager>();
        if (manager == null)
        {
            report.AppendLine("문제: 씬에 StageManager가 없어요");
            WriteReport("FloonCheck.txt", report);
            return;
        }

        // StageManager의 연결 칸이 비어 있지 않은지
        SerializedObject so = new SerializedObject(manager);
        SerializedProperty prop = so.GetIterator();
        while (prop.NextVisible(true))
        {
            if (prop.propertyType == SerializedPropertyType.ObjectReference && prop.objectReferenceValue == null && prop.name != "m_Script")
            {
                report.AppendLine($"문제: StageManager.{prop.propertyPath}가 비어 있어요");
                problems++;
            }
        }

        SerializedProperty list = so.FindProperty("stages");
        report.AppendLine($"스테이지 수: {list.arraySize}");

        for (int i = 0; i < list.arraySize; i++)
        {
            StageData stage = list.GetArrayElementAtIndex(i).objectReferenceValue as StageData;
            if (stage == null) continue;

            string issue = CheckStage(stage);
            if (issue != null) problems++;
            report.AppendLine($"{i + 1:00}. {stage.stageName} (풍선 {stage.balloonLifts.Length}개, 목표 {stage.RequiredLift}, 열린 칸 {stage.openCells.Length}) → {issue ?? "정상"}");
        }

        // 판의 칸이 25개이고 좌표가 모두 다른지
        BalanceSlot[] slots = Object.FindObjectsByType<BalanceSlot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int distinct = slots.Select(s => s.GridPos).Distinct().Count();
        report.AppendLine($"BalanceSlot: {slots.Length}개, 서로 다른 좌표 {distinct}개");
        if (slots.Length != 25 || distinct != 25) problems++;

        report.AppendLine($"빌드 씬: {string.Join(", ", EditorBuildSettings.scenes.Select(s => s.path))}");

        Object simAsset = AssetDatabase.LoadMainAssetAtPath(SimulatorSettingsPath);
        if (simAsset != null)
        {
            SerializedObject sim = new SerializedObject(simAsset);
            SerializedProperty auto = sim.FindProperty("m_AutomaticallyInstantiateSimulatorPrefab");
            report.AppendLine($"시뮬레이터 자동 생성: {(auto != null ? auto.boolValue.ToString() : "항목 없음")}");
        }

        report.AppendLine(problems == 0 ? "결과: 문제 없음" : $"결과: 문제 {problems}개");
        WriteReport("FloonCheck.txt", report);
    }

    // 문제 없으면 null, 있으면 설명
    private static string CheckStage(StageData stage)
    {
        Vector2Int center = new Vector2Int(2, 2);
        int sum = 0;
        Vector2Int torque = Vector2Int.zero;

        foreach (StageData.Placement p in stage.solution)
        {
            if (p.cell.x < 0 || p.cell.x > 4 || p.cell.y < 0 || p.cell.y > 4) return $"정답 칸 {p.cell}이 판 밖";
            if (System.Array.IndexOf(stage.openCells, p.cell) < 0) return $"정답 칸 {p.cell}이 닫혀 있음";
            sum += p.lift;
            torque += (p.cell - center) * p.lift;
        }

        if (stage.solution.Select(p => p.cell).Distinct().Count() != stage.solution.Length) return "정답에 같은 칸이 두 번";
        if (stage.openCells.Distinct().Count() != stage.openCells.Length) return "열린 칸 중복";

        // 정답에 쓰인 풍선 숫자들이 주어진 풍선과 정확히 같은지 (개수까지)
        string given = string.Join(",", stage.balloonLifts.OrderBy(v => v));
        string used = string.Join(",", stage.solution.Select(p => p.lift).OrderBy(v => v));
        if (given != used) return $"주어진 풍선({given})과 정답 풍선({used})이 다름";

        if (sum != stage.RequiredLift) return $"합 {sum} ≠ 목표 {stage.RequiredLift}";
        if (torque != Vector2Int.zero) return $"토크 {torque} ≠ 0";
        return null;
    }

    // ───────────────────────── 공통 ─────────────────────────
    private static GameObject FindInScene(string name)
    {
        foreach (GameObject root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
        {
            Transform found = root.name == name ? root.transform : FindChild(root.transform, name);
            if (found != null) return found.gameObject;
        }
        return null;
    }

    private static Transform FindChild(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;
            Transform deeper = FindChild(child, name);
            if (deeper != null) return deeper;
        }
        return null;
    }

    private static void SetInt(SerializedObject so, string field, int value, StringBuilder report)
    {
        SerializedProperty p = so.FindProperty(field);
        if (p == null) report.AppendLine($"경고: {field} 필드가 없어요"); else p.intValue = value;
    }

    private static void SetBool(SerializedObject so, string field, bool value, StringBuilder report)
    {
        SerializedProperty p = so.FindProperty(field);
        if (p == null) report.AppendLine($"경고: {field} 필드가 없어요"); else p.boolValue = value;
    }

    private static void SetFloat(SerializedObject so, string field, float value, StringBuilder report)
    {
        SerializedProperty p = so.FindProperty(field);
        if (p == null) report.AppendLine($"경고: {field} 필드가 없어요"); else p.floatValue = value;
    }

    private static string ReportPath(string file)
    {
        string dir = Path.Combine(Directory.GetCurrentDirectory(), "Logs");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, file);
    }

    private static void WriteReport(string file, StringBuilder report)
    {
        report.AppendLine($"({System.DateTime.Now:yyyy-MM-dd HH:mm:ss})");
        File.WriteAllText(ReportPath(file), report.ToString(), new UTF8Encoding(true));
        Debug.Log(report.ToString());
    }
}
