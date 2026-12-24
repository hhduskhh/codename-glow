using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using static PlayCheckTools;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class MerchantPlayCheck
{
    private const string Key = "Glow.MerchantCheck";
    private const string Dir = "Logs/MerchantVideoFinal";
    private static int lastFrame, imageIndex;
    private static float nextImage, nextAction;
    private static bool scanned, decided, sawOffer, sawGlow, sawCg, sawMerchant, sawCompleted;
    private static bool rejectChosen, sawWithdraw, rejectRetried; private static int previousBalance;
    private static DialogueLine oldLine;
    private static double deadline;

    static MerchantPlayCheck() { EditorApplication.update += Tick; }

    public static void Run()
    {
        DialogueImporter.Import();
        StageTenProperties.Run();
        var day = AssetDatabase.LoadAssetAtPath<WorkdayData>("Assets/Data/Workdays/DayFour.asset");
        using (var queue = new VisitorQueue(day, 42))
        {
            var roster = queue.Create(null);
            Require(roster[1].storyGroup == "WM" && roster[1].visitorName == "魏无忌", "merchant rank");
            Require(!roster[1].isImpostor && InspectionEvaluator.Evaluate(roster[1], day.rules).ExpectedDecision == InspectionDecision.Approve, "merchant identity");
            if(roster[1].backPlaceholder != null) Require(roster[1].backPlaceholder.name == "VeiledTravelerBack", "merchant back"); else Debug.LogWarning("MERCHANT REAR PNG PENDING - fallback test only");
        }
        foreach (InspectionDecision decision in Enum.GetValues(typeof(InspectionDecision)))
        {
            WorkdayProgress.NewGame();
            WorkdayProgress.GoHome("test", new[]{new InspectionRecord { storyGroup = "WM", decision = decision }});
            Require(WorkdayProgress.HasMerchantBlackCard == (decision == InspectionDecision.Approve), "card decision");
        }
        WorkdayProgress.NewGame();
        Require(!WorkdayProgress.HasMerchantBlackCard, "card reset");
        Require(WorkdayStory.ReadPages("D4A").Count > 0, "D4A missing");
        Debug.Log("MERCHANT DATA PASS");
        SessionState.SetBool(Key, true);
        QuickPlay.StepSeconds = .045f;
        QuickPlay.Start(QuickPlay.Mode.Automatic);
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying || (!SessionState.GetBool(Key,false) && !SessionState.GetBool(RearKey,false)) || lastFrame==Time.frameCount) return;
        lastFrame=Time.frameCount;
        try
        {
            if(SessionState.GetBool(RearKey,false)){RearTick(); return;} if (deadline==0) deadline=EditorApplication.timeSinceStartup+340;
            Require(EditorApplication.timeSinceStartup<deadline, "Merchant check timeout " + QuickPlay.Status);
            string scene=SceneManager.GetActiveScene().name;
            int day=WorkdayProgress.DayNumber;
            var story=StoryTransition.Current;
            bool cg=day==4 && sawCompleted && story!=null;
            if(cg)
            {
                var text=story.transform.Find("StoryBody").GetComponent<Text>();
                if(text.text.Length>0)
                {
                    if (!sawCg) { sawCg=true; nextAction=Time.unscaledTime+2.25f; Debug.Log("MERCHANT D4A CG RENDER PASS"); }
                    Record("StoryBody");
                    if(Time.unscaledTime<nextAction) return;
                    // 每一游戏帧不重复打印验收信息。
                }
                QuickPlay.Tick();
                return;
            }
            if(scene=="Home" && day==4 && sawCompleted)
            {
                Require(sawMerchant && sawOffer && sawGlow && scanned && decided && sawCg, "missing merchant evidence");
                Require(WorkdayProgress.HasMerchantBlackCard && WorkdayProgress.RecordsFor(4).Count==8 && WorkdayProgress.RecordsFor(2).Count==8, "committed ledger/card");
                Require(WorkdayProgress.HasMaleLoverEntered, "male flag remains until Day5");
                Debug.Log("MERCHANT PLAY PASS frames="+imageIndex+" counts 8/8 card="+WorkdayProgress.HasMerchantBlackCard);
                SessionState.SetBool(Key,false);
                EditorApplication.Exit(0); return;
            }
            if(day==4 && scene=="CheckPoint" && GameObject.Find("SettlementPanel")!=null)
            {
                if (!rejectRetried)
                {
                    Require(rejectChosen && sawWithdraw && !WorkdayProgress.HasMerchantBlackCard &&
                        WorkdayProgress.RecordsFor(4).Count==0 && WorkdayProgress.Balance==previousBalance, "reject/card/uncommitted day");
                    rejectRetried=true; Click("RestartDayButton");
                    Debug.Log("MERCHANT REJECT AND RETRY PASS");
                    return;
                }
                Require(!WorkdayProgress.HasMerchantBlackCard && WorkdayProgress.RecordsFor(4).Count==0, "approve must await commit"); sawCompleted=true;
            }
            var spawner=Object.FindObjectOfType<VisitorSpawner>();
            var current=spawner!=null ? spawner.Current : null;
            if(current!=null && current.storyGroup!="WM" && scene=="CheckPoint")
            {
                var image=GameObject.Find("VisitorPhoto");
                var photo=image!=null?image.GetComponent<Image>():null;
                if(photo!=null && photo.enabled && photo.sprite!=null)
                    Require(!photo.sprite.name.StartsWith("VeiledTraveler"), "merchant pose leaked into another visitor");
            }
            if(day==4 && current!=null && current.storyGroup=="WM" && !sawCompleted)
            {
                if(!rejectRetried)
                {
                    var rejectionLine=Object.FindObjectOfType<DialogueController>().CurrentLine;
                    if(rejectionLine!=null && rejectionLine.text.Contains("收回黑卡")) sawWithdraw=true;
                    var check=Object.FindObjectOfType<InspectionController>();
                    if(!rejectChosen && check.QuickPlayResult!=null)
                    {
                        previousBalance=WorkdayProgress.Balance; rejectChosen=true;
                        Click("RejectButton"); return;
                    }
                    QuickPlay.Tick(); return;
                }
                sawMerchant=true;
                var dialogue=Object.FindObjectOfType<DialogueController>();
                var line=dialogue.CurrentLine;
                if(line==null) { QuickPlay.Tick(); return; }
                if(line!=oldLine)
                {
                    oldLine=line;
                    var portrait=GameObject.Find("VisitorPhoto").GetComponent<Image>().sprite;
                    if (portrait != null) {
                        sawOffer |= portrait.name=="VeiledTravelerOffering";
                        sawGlow |= portrait.name=="VeiledTravelerGlowingEyes";
                    }
                    Debug.Log($"MERCHANT LINE {line.sequence} {line.text} pose={portrait?.name}");
                    CheckBubbles(line);
                    nextAction=Time.unscaledTime+.4f;
                    if(line.sequence==14 || line.sequence==18 || line.sequence==8) nextAction=Time.unscaledTime+.9f;
                }
                Record("ApproveButton");
                if(Time.unscaledTime<nextAction)return;
                var inspection=Object.FindObjectOfType<InspectionController>();
                if(!decided && inspection.QuickPlayResult!=null)
                {
                    if(!scanned) {
                        Click("InfraredButton"); CheckHeatSources(false); scanned=true; nextAction=Time.unscaledTime+1.1f; return;
                    }
                    var back=GameObject.Find("MonitorSilhouette").GetComponent<Image>();
                    if(back.enabled){ Click("InfraredButton"); if (current.backPlaceholder != null) CheckMonitorPose(current); nextAction=Time.unscaledTime+.65f; return; }
                    decided=true; Click("ApproveButton"); nextAction=Time.unscaledTime+.4f; return;
                }
                QuickPlay.Tick(); return;
            }
            QuickPlay.Tick();
        }
        catch(Exception e){ Debug.LogException(e); EditorApplication.Exit(1);}
    }


    private const string RearKey = "Glow.MerchantRearCheck";
    private static int rearPhase;
    private static bool seededRear, oldRearVerified;
    private static float phaseEnd;

    // 使用前几天的最小测试进度进入真正的 Day4 场景：只检查监控，不重新跑全部结局。
    public static void RunRear()
    {
        var day = AssetDatabase.LoadAssetAtPath<WorkdayData>("Assets/Data/Workdays/DayFour.asset");
        using (var queue = new VisitorQueue(day, 42))
        {
            var merchant = queue.Create(null)[1];
            Require(merchant.storyGroup == "WM" && merchant.backPlaceholder != null &&
                merchant.backPlaceholder.name == "VeiledTravelerBack", "merchant rear binding");
            Require(!merchant.isImpostor && InspectionEvaluator.Evaluate(merchant, day.rules).ExpectedDecision == InspectionDecision.Approve,
                "merchant approval unchanged");
        }
        SessionState.SetBool(RearKey, true);
        QuickPlay.StepSeconds = .045f;
        QuickPlay.Start(QuickPlay.Mode.Automatic);
    }

    private static void RearTick()
    {
        if (deadline == 0) deadline = EditorApplication.timeSinceStartup + 120;
        Require(EditorApplication.timeSinceStartup < deadline, "rear focused check timeout " + QuickPlay.Status);
        if (!seededRear && SceneManager.GetActiveScene().name == "MainMenu")
        {
            seededRear = true;
            WorkdayProgress.NewGame();
            for (int day = 1; day <= 3; day++)
            {
                WorkdayProgress.GoHome("test", Array.Empty<InspectionRecord>());
                WorkdayProgress.StartNextDay();
            }
            Require(WorkdayProgress.DayNumber == 4, "test setup day4");
            SceneManager.LoadScene("CheckPoint");
            return;
        }
        var spawner = Object.FindObjectOfType<VisitorSpawner>();
        var current = spawner != null ? spawner.Current : null;
        var inspection = Object.FindObjectOfType<InspectionController>();
        if (current == null || inspection == null)
        {
            QuickPlay.Tick(); return;
        }
        if (current.storyGroup != "WM")
        {
            if (!oldRearVerified && inspection.QuickPlayResult != null)
            {
                CheckMonitorPose(current);
                Require(current.backPlaceholder.name != "VeiledTravelerBack", "merchant back leaked to regular visitor");
                oldRearVerified = true;
                Debug.Log("REAR ORIGINAL VISITOR PASS");
            }
            if (rearPhase > 0)
            {
                Require(oldRearVerified && imageIndex >= 25, "rear evidence insufficient");
                Debug.Log("MERCHANT REAR LIVE PASS frames=" + imageIndex);
                SessionState.SetBool(RearKey, false);
                EditorApplication.Exit(0); return;
            }
            QuickPlay.Tick(); return;
        }
        if (inspection.QuickPlayResult == null) { QuickPlay.Tick(); return; }
        Image back = GameObject.Find("MonitorBack").GetComponent<Image>();
        Image ir = GameObject.Find("MonitorSilhouette").GetComponent<Image>();
        if (rearPhase == 0)
        {
            CheckMonitorPose(current);
            Require(back.sprite.name == "VeiledTravelerBack" && back.enabled && !ir.enabled, "normal back");
            rearPhase = 1;
            phaseEnd = Time.unscaledTime + 2.2f;
            Debug.Log("MERCHANT REAL REAR NORMAL PASS");
        }
        Record("ApproveButton");
        if (Time.unscaledTime < phaseEnd) return;
        if (rearPhase == 1)
        {
            Click("InfraredButton");
            CheckHeatSources(false);
            Require(ir.sprite == current.backPlaceholder && ir.enabled && !back.enabled, "IR same real back");
            Require(inspection.QuickPlayHasScanned, "IR scan flag");
            phaseEnd = Time.unscaledTime + 2.5f;
            rearPhase = 2;
            Debug.Log("MERCHANT REAL REAR IR SINGLE PASS");
        }
        else if (rearPhase == 2)
        {
            Click("InfraredButton");
            CheckMonitorPose(current);
            Require(back.sprite == current.backPlaceholder && !ir.enabled, "restore normal back");
            phaseEnd = Time.unscaledTime + 2.2f;
            rearPhase = 3;
        }
        else if (rearPhase == 3)
        {
            Require(oldRearVerified && imageIndex >= 25, "rear evidence insufficient");
            Debug.Log("MERCHANT REAR LIVE PASS frames=" + imageIndex);
            SessionState.SetBool(RearKey, false);
            EditorApplication.Exit(0);
        }
    }

    private static void Record(string anchor)
    {
        if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null || Time.unscaledTime<nextImage)return;
        nextImage=Time.unscaledTime+.10f;
        var item=GameObject.Find(anchor);
        if(item==null)return;
        var canvas=item.GetComponentInParent<Canvas>().rootCanvas;
        var scaler=canvas.GetComponent<CanvasScaler>();
        var camera=new GameObject("MerchantEvidenceCamera").AddComponent<Camera>();
        camera.orthographic=true; camera.enabled=false;
        var target=RenderTexture.GetTemporary(1920,1080,24);
        var prior=RenderTexture.active;
        var pixels=new Texture2D(1920,1080,TextureFormat.RGB24,false);
        float scale=canvas.scaleFactor;
        var oldmode=canvas.renderMode;
        var oldcamera=canvas.worldCamera;
        bool wasEnabled=scaler!=null&&scaler.enabled;
        try{
            camera.targetTexture=target; canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=camera;
            if(scaler!=null)scaler.enabled=false; canvas.scaleFactor=1;
            Canvas.ForceUpdateCanvases(); camera.Render();
            RenderTexture.active=target; pixels.ReadPixels(new Rect(0,0,1920,1080),0,0); pixels.Apply();
            string output = SessionState.GetBool(RearKey,false) ? "Logs/MerchantRearVideo" : Dir; Directory.CreateDirectory(output); File.WriteAllBytes(Path.Combine(output,$"{imageIndex++:D05}.jpg"),pixels.EncodeToJPG(75));
        }finally{
            RenderTexture.active=prior; canvas.renderMode=oldmode; canvas.worldCamera=oldcamera; canvas.scaleFactor=scale;
            if(scaler!=null)scaler.enabled=wasEnabled;
            camera.targetTexture=null; RenderTexture.ReleaseTemporary(target); Object.Destroy(pixels); Object.Destroy(camera.gameObject);
            Canvas.ForceUpdateCanvases();
        }
    }
}