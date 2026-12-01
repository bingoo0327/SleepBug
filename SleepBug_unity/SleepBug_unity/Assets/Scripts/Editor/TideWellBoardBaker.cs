#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// 潮涌井「玩法板」Prefab 生成器。
/// 把背板 + 左右墙 + 顶墙(隐藏碰撞) + 28 根柱 一次性烘焙成
/// Assets/Resources/TideWell/TideWellBoard.prefab，每根柱挂 TidePegMarker。
/// 之后用户可在编辑器里直接拖柱子位置、改材质、换围墙 mesh，无需再改代码。
/// 布局常量必须与 TideWellPreview 的设计常量保持一致（见下方注释）。
/// 用法：Unity 菜单 SleepBug/潮涌井/生成玩法板Prefab。
/// </summary>
public class TideWellBoardBaker : Editor
{
    // —— 以下常量须与 TideWellPreview 的 DesignBoardW / y0 / yStep / ColsPerRow 一致 ——
    const float BoardW   = 5.84f;   // = TideWellPreview.DesignBoardW（真机 1080x1920、系数 0.88 下的值）
    const float CylR     = 0.065f;
    const float CylLen   = 0.28f;
    const float ScoreWallY = 9.2f;
    const float BoardH   = 7.6f;
    const float y0       = 2.4f;    // 第一行 Y 基准（整场上移后）
    const float yStep    = 1.0f;
    static readonly int[] ColsPerRow = { 6, 5, 6, 5, 6 };   // 5 排 28 柱

    const string OutPath = "Assets/Resources/TideWell/TideWellBoard.prefab";

    [MenuItem("SleepBug/潮涌井/生成玩法板Prefab")]
    public static void Bake()
    {
        var root = new GameObject("TideWellBoard");

        // 半透明玩法底板
        var board = GameObject.CreatePrimitive(PrimitiveType.Quad);
        board.name = "Backdrop";
        board.transform.SetParent(root.transform, false);
        board.transform.localPosition = new Vector3(0f, BoardH * 0.5f, 0.55f);
        board.transform.localScale = new Vector3(BoardW + 0.6f, ScoreWallY + 0.8f, 1f);

        // 围墙
        float wallH = ScoreWallY + 0.5f;
        float wallX = BoardW * 0.5f + 0.1f;
        MakeWall(root.transform, "WallL", new Vector3(-wallX, wallH * 0.5f, 0f), new Vector3(0.22f, wallH, 0.55f), true);
        MakeWall(root.transform, "WallR", new Vector3( wallX, wallH * 0.5f, 0f), new Vector3(0.22f, wallH, 0.55f), true);
        MakeWall(root.transform, "ScoreWall", new Vector3(0f, ScoreWallY, 0f),
            new Vector3(BoardW + 0.4f, 0.2f, 0.5f), false);

        // 28 根柱（行优先，与 TideWellPreview.PegIndex 顺序一致）
        var pegsRoot = new GameObject("Pegs");
        pegsRoot.transform.SetParent(root.transform, false);
        for (int row = 0; row < ColsPerRow.Length; row++)
        {
            int cols = ColsPerRow[row];
            float y = y0 + row * yStep;
            for (int c = 0; c < cols; c++)
            {
                float t = (c + 1f) / (cols + 1f);
                float x = (t - 0.5f) * BoardW;
                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = "Peg";
                go.transform.SetParent(pegsRoot.transform, false);
                go.transform.localPosition = new Vector3(x, y, 0f);
                go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                go.transform.localScale = new Vector3(CylR * 2f, CylLen, CylR * 2f);
                go.AddComponent<TidePegMarker>();
            }
        }

        // 开局 3 根教学技能柱（与 SpawnInitialSkillPegs 的行列索引一致）
        SetSkill(pegsRoot.transform, PegIndex(0, 2), PegSkill.Drop);      // 琥珀：最下排偏左内
        SetSkill(pegsRoot.transform, PegIndex(1, 3), PegSkill.Split);    // 分裂：第 2 排偏右
        SetSkill(pegsRoot.transform, PegIndex(2, 1), PegSkill.Explosion); // 爆炸：第 3 排偏左外

        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(OutPath));
        PrefabUtility.SaveAsPrefabAsset(root, OutPath);
        DestroyImmediate(root);
        Debug.Log("[TideWellBoardBaker] 已生成 " + OutPath + "（板宽 " + BoardW + "，28 柱，3 根技能柱已标记）");
    }

    static int PegIndex(int row, int col)
    {
        if (row < 0 || row >= ColsPerRow.Length || col < 0 || col >= ColsPerRow[row]) return -1;
        int idx = 0;
        for (int r = 0; r < row; r++) idx += ColsPerRow[r];
        return idx + col;
    }

    static void SetSkill(Transform pegsRoot, int idx, PegSkill sk)
    {
        if (idx < 0) return;
        var markers = pegsRoot.GetComponentsInChildren<TidePegMarker>();
        if (idx < markers.Length) markers[idx].skill = sk;
    }

    static void MakeWall(Transform parent, string name, Vector3 pos, Vector3 scale, bool visible)
    {
        var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
        w.name = name;
        w.transform.SetParent(parent, false);
        w.transform.localPosition = pos;
        w.transform.localScale = scale;
        var mr = w.GetComponent<MeshRenderer>();
        if (mr != null) mr.enabled = visible;
    }
}
#endif
