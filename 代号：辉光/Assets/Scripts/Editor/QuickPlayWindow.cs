using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public class QuickPlayWindow : EditorWindow
{
    [MenuItem("辉光/快速试玩")]
    public static void Open()
    {
        QuickPlayWindow window = GetWindow<QuickPlayWindow>(true, "快速试玩");
        window.minSize = new Vector2(340, 260);
        window.Show();
    }

    private void OnEnable()
    {
        EditorApplication.update += QuickPlay.Tick;
        Application.logMessageReceived += QuickPlay.OnLog;
    }

    private void OnDisable()
    {
        EditorApplication.update -= QuickPlay.Tick;
        Application.logMessageReceived -= QuickPlay.OnLog;
    }

    private void OnDestroy()
    {
        QuickPlay.Stop("已关闭快速试玩。");
    }

    private void OnInspectorUpdate()
    {
        Repaint();
    }

    private void OnGUI()
    {
        GUILayout.Space(8);
        bool playing = EditorApplication.isPlaying;
        string title = "从主菜单开始";
        if (playing) title = "从当前进度继续";
        EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("两种模式都会快进对话和督察练习。手动核验保留你的选择，全自动按游戏判定跑到第二天结算。", MessageType.Info);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("手动核验", GUILayout.Height(32))) QuickPlay.Start(QuickPlay.Mode.ManualDecision);
        if (GUILayout.Button("全自动", GUILayout.Height(32))) QuickPlay.Start(QuickPlay.Mode.Automatic);
        EditorGUILayout.EndHorizontal();
        string mode = "自主操作";
        if (QuickPlay.CurrentMode == QuickPlay.Mode.ManualDecision) mode = "手动核验";
        if (QuickPlay.CurrentMode == QuickPlay.Mode.Automatic) mode = "全自动";
        EditorGUILayout.LabelField(mode, EditorStyles.boldLabel);
        EditorGUILayout.LabelField(QuickPlay.Status, EditorStyles.wordWrappedLabel);
        EditorGUI.BeginChangeCheck();
        float interval = EditorGUILayout.Slider("操作间隔（秒）", QuickPlay.StepSeconds, 0.08f, 1f);
        if (EditorGUI.EndChangeCheck()) QuickPlay.StepSeconds = interval;
        GUILayout.Space(6);
        using (new EditorGUI.DisabledScope(!playing))
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("接管操作", GUILayout.Height(28)))
                QuickPlay.Stop("已停止快进，游戏继续运行。");
            if (GUILayout.Button("复制现场信息", GUILayout.Height(28))) CopyContext();
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.LabelField("关闭窗口即停用辅助。检查现场可用 Unity 暂停键。", EditorStyles.wordWrappedMiniLabel);
    }

    // 只在主动点击时复制，便于把随机访客和所处台词一起贴进问题描述。
    private void CopyContext()
    {
        string text = "场景：" + SceneManager.GetActiveScene().name + "\n试玩状态：" + QuickPlay.Status;
        DialogueController dialogue = FindObjectOfType<DialogueController>();
        if (dialogue != null)
        {
            if (WorkdayProgress.IsSecondDay) text += "\n第二天";
            else text += "\n第一天";
            ScoreTracker scores = FindObjectOfType<ScoreTracker>();
            VisitorSpawner spawner = FindObjectOfType<VisitorSpawner>();
            if (scores != null) text += "，已办理 " + scores.Records.Count + " 人";
            if (dialogue.CurrentLine != null)
            {
                text += "\n台词：" + dialogue.CurrentLine.text;
                if (spawner != null && spawner.Current != null)
                {
                    VisitorData visitor = spawner.Current;
                    text += "\n访客：" + visitor.visitorName + " " + visitor.personNumber + " " + visitor.testDescription;
                }
            }
        }
        EditorGUIUtility.systemCopyBuffer = text;
        ShowNotification(new GUIContent("已复制现场信息"));
    }
}
