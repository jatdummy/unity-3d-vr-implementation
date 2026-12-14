using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 에디터 메뉴 [Floon > 스테이지 15개 만들기]
// Assets/Data에 Stage01~Stage15 에셋을 만들고(이미 있으면 내용을 덮어씀),
// 씬에 있는 StageManager의 Stages 목록에 순서대로 넣는다
public static class StageAssetGenerator
{
    private readonly struct Def
    {
        public readonly string Name;
        public readonly int[] Open;   // x,y 쌍을 이어서 나열
        public readonly int[] Lifts;  // 주어지는 풍선 숫자 (생성 순서: 왼쪽, 오른쪽 번갈아)
        public readonly int[] Sol;    // x,y,숫자 3개씩 이어서 나열

        public Def(string name, int[] open, int[] lifts, int[] sol)
        {
            Name = name;
            Open = open;
            Lifts = lifts;
            Sol = sol;
        }
    }

    // 난이도 순서: 한 줄 → 두 축 → 모양 → 많은 풍선과 빈칸(함정)
    private static readonly Def[] Defs =
    {
        // 01. 첫 회수 (튜토리얼(A2013 변형))
        new Def("첫 회수",
            new[] { 1,2, 2,2, 3,2 },
            new[] { 6 },
            new[] { 2,2,6 }),
        // 02. 비대칭 입문 (A0004)
        new Def("비대칭 입문",
            new[] { 0,2, 1,2, 2,2, 3,2, 4,2 },
            new[] { 2, 1 },
            new[] { 0,2,1, 3,2,2 }),
        // 03. 한 줄 대칭 (A0003)
        new Def("한 줄 대칭",
            new[] { 0,2, 1,2, 2,2, 3,2, 4,2 },
            new[] { 1, 1, 1, 2, 1 },
            new[] { 0,2,1, 1,2,1, 2,2,2, 3,2,1, 4,2,1 }),
        // 04. 빈자리 하나 (A0002)
        new Def("빈자리 하나",
            new[] { 0,2, 1,2, 2,2, 3,2, 4,2 },
            new[] { 2, 2, 1, 1 },
            new[] { 0,2,2, 1,2,1, 3,2,1, 4,2,2 }),
        // 05. 큰 풍선 하나 (A0005)
        new Def("큰 풍선 하나",
            new[] { 0,2, 1,2, 2,2, 3,2, 4,2 },
            new[] { 1, 1, 1, 3 },
            new[] { 1,2,3, 2,2,1, 3,2,1, 4,2,1 }),
        // 06. 대각 지렛대 (A2014)
        new Def("대각 지렛대",
            new[] { 4,0, 3,1, 1,3 },
            new[] { 6, 3 },
            new[] { 4,0,3, 1,3,6 }),
        // 07. 작은 깃발 (A1013)
        new Def("작은 깃발",
            new[] { 3,1, 1,2, 2,2, 3,2, 3,3 },
            new[] { 3, 1, 1, 1, 1 },
            new[] { 3,1,1, 1,2,3, 2,2,1, 3,2,1, 3,3,1 }),
        // 08. 사방 균형 (A0013)
        new Def("사방 균형",
            new[] { 0,1, 4,1, 1,2, 2,2, 3,2, 0,3, 4,3 },
            new[] { 1, 1, 1, 2, 2, 1 },
            new[] { 0,1,2, 4,1,1, 1,2,1, 3,2,1, 0,3,1, 4,3,2 }),
        // 09. 십자 (A1003)
        new Def("십자",
            new[] { 0,2, 1,2, 2,2, 3,2, 4,2, 2,0, 2,1, 2,3, 2,4 },
            new[] { 2, 2, 1, 3, 1, 1, 1, 2, 2 },
            new[] { 0,2,1, 1,2,1, 2,2,3, 3,2,1, 4,2,1, 2,0,2, 2,1,2, 2,3,2, 2,4,2 }),
        // 10. 화살표 (새 모양)
        new Def("화살표",
            new[] { 2,0, 1,1, 2,1, 3,1, 0,2, 2,2, 4,2, 2,3, 2,4 },
            new[] { 2, 2, 3, 1, 2, 1, 6 },
            new[] { 2,0,3, 1,1,2, 3,1,2, 0,2,1, 4,2,1, 2,3,6, 2,4,2 }),
        // 11. 반지 (A1010)
        new Def("반지",
            new[] { 1,1, 2,1, 3,1, 1,2, 2,2, 3,2, 1,3, 2,3, 3,3 },
            new[] { 1, 2, 3, 2, 1, 3, 2, 2 },
            new[] { 1,1,2, 2,1,3, 3,1,2, 1,2,1, 3,2,1, 1,3,2, 2,3,3, 3,3,2 }),
        // 12. T자 (A2001)
        new Def("T자",
            new[] { 0,0, 1,0, 2,0, 3,0, 4,0, 2,1, 2,2, 2,3, 2,4 },
            new[] { 1, 1, 1, 3, 3, 1, 6, 1, 6 },
            new[] { 0,0,1, 1,0,1, 2,0,3, 3,0,1, 4,0,1, 2,1,1, 2,2,6, 2,3,3, 2,4,6 }),
        // 13. ㄷ자 프레임 (A2017)
        new Def("ㄷ자 프레임",
            new[] { 1,0, 2,0, 3,0, 4,0, 1,1, 4,1, 1,2, 4,2, 1,3, 2,3, 3,3, 4,3 },
            new[] { 6, 1, 2, 2, 1, 3, 1, 1, 1, 3, 1 },
            new[] { 1,0,3, 2,0,1, 3,0,1, 1,1,1, 4,1,1, 1,2,2, 4,2,1, 1,3,6, 2,3,2, 3,3,1, 4,3,3 }),
        // 14. 하트 (직접 만든 스테이지 (Stage05))
        new Def("하트",
            new[] { 0,1, 0,2, 1,0, 1,1, 1,2, 1,3, 2,1, 2,2, 2,3, 2,4, 3,0, 3,1, 3,2, 3,3, 4,1, 4,2 },
            new[] { 1, 6, 3, 1, 1, 2, 2, 6, 3, 3, 1, 1, 2, 1, 6 },
            new[] { 0,1,1, 0,2,6, 1,0,3, 1,1,1, 1,2,1, 1,3,2, 2,2,2, 2,3,6, 2,4,3, 3,0,3, 3,1,1, 3,2,1, 3,3,2, 4,1,1, 4,2,6 }),
        // 15. 테두리 (직접 만든 스테이지 (Stage06))
        new Def("테두리",
            new[] { 0,0, 0,1, 0,2, 0,3, 0,4, 1,0, 1,4, 2,0, 2,4, 3,0, 3,4, 4,0, 4,1, 4,2, 4,3, 4,4 },
            new[] { 3, 2, 6, 1, 1, 6, 3, 2, 2, 3, 1, 6 },
            new[] { 0,0,6, 0,1,6, 0,4,1, 1,4,1, 2,4,6, 3,0,3, 3,4,2, 4,0,1, 4,1,2, 4,2,3, 4,3,2, 4,4,3 }),
    };

    [MenuItem("Floon/스테이지 15개 만들기")]
    private static void CreateStages()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Data"))
        {
            AssetDatabase.CreateFolder("Assets", "Data");
        }

        StageData[] created = new StageData[Defs.Length];

        for (int i = 0; i < Defs.Length; i++)
        {
            Def def = Defs[i];
            string path = $"Assets/Data/Stage{i + 1:00}.asset";

            // 이미 있으면 그 파일을 고쳐 쓴다 (GUID가 유지돼서 다른 곳의 연결이 끊기지 않음)
            StageData data = AssetDatabase.LoadAssetAtPath<StageData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<StageData>();
                AssetDatabase.CreateAsset(data, path);
            }

            data.stageName = def.Name;
            data.openCells = ToCells(def.Open);
            data.balloonLifts = (int[])def.Lifts.Clone();
            data.solution = ToPlacements(def.Sol);
            EditorUtility.SetDirty(data);
            created[i] = data;
        }

        AssetDatabase.SaveAssets();
        AssignToStageManager(created);
        Debug.Log($"[StageAssetGenerator] 스테이지 {created.Length}개를 만들었어요 (Assets/Data)");
    }

    private static void AssignToStageManager(StageData[] stages)
    {
        StageManager manager = Object.FindFirstObjectByType<StageManager>();
        if (manager == null)
        {
            Debug.LogWarning("[StageAssetGenerator] 열린 씬에 StageManager가 없어서 목록 연결은 건너뛰었어요");
            return;
        }

        // private 필드(stages)를 에디터에서 안전하게 바꾸는 방법: SerializedObject
        SerializedObject serialized = new SerializedObject(manager);
        SerializedProperty list = serialized.FindProperty("stages");
        list.arraySize = stages.Length;
        for (int i = 0; i < stages.Length; i++)
        {
            list.GetArrayElementAtIndex(i).objectReferenceValue = stages[i];
        }

        serialized.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
    }

    private static Vector2Int[] ToCells(int[] pairs)
    {
        Vector2Int[] cells = new Vector2Int[pairs.Length / 2];
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i] = new Vector2Int(pairs[i * 2], pairs[i * 2 + 1]);
        }
        return cells;
    }

    private static StageData.Placement[] ToPlacements(int[] triples)
    {
        StageData.Placement[] placements = new StageData.Placement[triples.Length / 3];
        for (int i = 0; i < placements.Length; i++)
        {
            placements[i].cell = new Vector2Int(triples[i * 3], triples[i * 3 + 1]);
            placements[i].lift = triples[i * 3 + 2];
        }
        return placements;
    }
}
