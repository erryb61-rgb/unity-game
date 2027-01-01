using System;
using System.Collections.Generic;
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEngine.XR;

namespace FujiBoxing
{
    /// <summary>Scene integration for the first level. The session owns the game clock and scoring.</summary>
    public class LakesideGame : MonoBehaviour
    {
        public Camera viewCamera;
        [Range(.4f,.95f)] public float targetWidth = .7f;
        public bool haptics = true;
        public bool sound = true;
        [Header("Tracked glove fit (relative to controller grip)")]
        public Vector3 trackedGlovePositionOffset = Vector3.zero;
        public Vector3 trackedGloveRotationOffset = Vector3.zero;
        public LakeSession Session { get; private set; }
        public LakePresentation View { get; private set; }
        public bool VRMode { get; private set; }
        public bool VerificationMode { get; set; }
        public bool CaptureClock { get; set; }
        float Now { get { return CaptureClock?Time.time:Time.unscaledTime; } }
        float Step { get { return CaptureClock?Time.deltaTime:Time.unscaledDeltaTime; } }
        public string LastSavePath { get; private set; }
        public int PresentedTargets { get; private set; }
        public int FeedbackEvents { get; private set; }
        public Transform Rig { get; private set; }
        readonly Dictionary<int,GameObject> visuals = new Dictionary<int,GameObject>();
        readonly Dictionary<int,Vector3> locations = new Dictionary<int,Vector3>();
        readonly HashSet<long> contacts = new HashSet<long>();
        readonly HashSet<int> activated = new HashSet<int>();
        readonly List<Contact> sweep = new List<Contact>();
        readonly List<XRInputSubsystem> subsystems = new List<XRInputSubsystem>();
        readonly HashSet<XRInputSubsystem> subscribed = new HashSet<XRInputSubsystem>();
        readonly List<LakeBall> pendingPlacement = new List<LakeBall>();
        readonly Hand[] hands = {new Hand(),new Hand()};
        Vector3 baseCameraPosition;
        Vector3 desktopForward;
        float desktopPunchTime, feedbackUntil, resumeCountdown;
        int desktopPunchHand = -1, hitHand;
        Vector3 desktopAim;
        string notice = "红蓝球出拳击打，绿球请等待离场";
        bool wasTracked, lastMenu, lastTriggerL, lastTriggerR, saved, calibrating;
        bool lastGripBoth, focusPaused;
        readonly float[] nextFeedback={0,0},nextHoverFeedback={0,0};
        readonly Coroutine[] errorPulses=new Coroutine[2];
        readonly Ray[] menuRays=new Ray[2];
        readonly int[] menuIndices={-1,-1};
        readonly Vector3[] menuPoints=new Vector3[2];
        int menuPointerHand=1,menuFeedbackHand=-1,lastMenuFocus=-1;
        LakeInputPointer pointer;
        AudioSource audioSource;
        AudioClip hitClip, errorClip, uiClip;
        string signature;
        System.Random random=new System.Random(1401);
        bool firstHeadPose, originNeedsCalibration;
        public int RoundSeed=1401;
        [Serializable] class Record
        {
            public string levelId="lake-01", ruleVersion="1.1", levelConfigVersion="1", templatePoolVersion="1", settings;
            public int bestStars, bestScore, lastHits, lastGreenErrors, lastGreenAvoided;
        }
        Record record = new Record();
        class Hand { public GameObject model; public Vector3 previous, current; public bool valid, baseline; public float sampleAt, impactAt=-10; }
        struct Contact { public int id, hand; public float at, speed; }

        void Awake()
        {
            if (!viewCamera) viewCamera=Camera.main;
            if (!viewCamera) { enabled=false; return; }
            Application.runInBackground=true;
            baseCameraPosition=viewCamera.transform.position;
            desktopForward=Vector3.ProjectOnPlane(viewCamera.transform.forward,Vector3.up).normalized;
            if(desktopForward.sqrMagnitude<.5f)desktopForward=Vector3.forward;
            foreach(var walk in FindObjectsOfType<SceneWalkController>())
            { walk.enabled=false; var cc=walk.GetComponent<CharacterController>();if(cc)cc.enabled=false; }
            Rig=new GameObject("Lake XR Origin").transform;
            Rig.position=baseCameraPosition-Vector3.up*1.65f;
            Rig.rotation=Quaternion.LookRotation(desktopForward);
            viewCamera.transform.SetParent(Rig,true);
            View=new GameObject("湖畔训练面板").AddComponent<LakePresentation>();
            View.gameObject.layer=5;
            View.Build();View.ButtonPressed+=Button;
            pointer=new GameObject("Lake input pointer").AddComponent<LakeInputPointer>();pointer.Build();
            for(int i=0;i<2;i++){hands[i].model=View.CreateGlove(i==0);foreach(var t in hands[i].model.GetComponentsInChildren<Transform>(true))t.gameObject.layer=5;}
            if(!viewCamera.GetComponent<LakeSceneLook>())viewCamera.gameObject.AddComponent<LakeSceneLook>();
            audioSource=gameObject.AddComponent<AudioSource>();audioSource.spatialBlend=0;audioSource.volume=.25f;
            hitClip=MakeSound("Soft impact",.10f,95f);errorClip=MakeSound("Soft warning",.18f,230f);uiClip=MakeSound("Button tap",.04f,450f);
            Session=new LakeSession();Session.Spawned+=Spawn;Session.Resolved+=Resolved;Session.PhaseChanged+=PhaseChanged;
            VRMode=LakeXRInput.HeadsetActive;
            SetupTracking();
            ApplyHead();Calibrate();LoadRecord();UpdateDisplay();
            Cursor.lockState=CursorLockMode.None;Cursor.visible=!VRMode;
        }
        void OnEnable() { Application.onBeforeRender+=ApplyHead; }
        void OnDisable() { Application.onBeforeRender-=ApplyHead;StopFeedback();if(pointer)pointer.Hide();Cursor.visible=true;foreach(var s in subscribed)s.trackingOriginUpdated-=OriginChanged;subscribed.Clear(); }
        void SetupTracking(){SubsystemManager.GetInstances(subsystems);foreach(var s in subsystems)if(s.running){if(subscribed.Add(s))s.trackingOriginUpdated+=OriginChanged;s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);}}
        void OriginChanged(XRInputSubsystem subsystem)
        {
            ResetSamples();ApplyHead();if(Session==null)return;
            if(Session.Phase==LakePhase.Playing||Session.Phase==LakePhase.Countdown||Session.Phase==LakePhase.Paused){originNeedsCalibration=true;notice="站位原点已变化，请返回准备重新校准";Session.Pause();}
            else if(Session.Phase==LakePhase.Ready)Calibrate();
        }

        void ApplyHead()
        {
            if(!viewCamera||!Rig||!VRMode)return;
            var head=InputDevices.GetDeviceAtXRNode(XRNode.Head);
            Vector3 p;Quaternion q;
            if(head.TryGetFeatureValue(CommonUsages.devicePosition,out p))viewCamera.transform.localPosition=p+TrackingOffset();
            if(head.TryGetFeatureValue(CommonUsages.deviceRotation,out q))viewCamera.transform.localRotation=q;
        }
        Vector3 TrackingOffset()
        {
            foreach(var sub in subsystems)if(sub.running && sub.GetTrackingOriginMode()==TrackingOriginModeFlags.Floor)return Vector3.zero;
            return Vector3.up*1.65f;
        }
        public void Calibrate()
        {
            if(Session!=null && (Session.Phase==LakePhase.Playing||Session.Phase==LakePhase.Countdown))return;
            Vector3 hp;Quaternion hq;if(VRMode&&!LakeXRInput.TryHead(out hp,out hq)){notice="等待头显有效追踪后定位面板";return;}
            firstHeadPose=VRMode;originNeedsCalibration=false;
            var forward=Vector3.ProjectOnPlane(viewCamera.transform.forward,Vector3.up).normalized;
            if(forward.sqrMagnitude<.5f)forward=desktopForward;
            View.transform.rotation=Quaternion.LookRotation(forward);
            View.transform.position=viewCamera.transform.position+forward*(VRMode?.64f:1.15f)-Vector3.up*(VRMode?.10f:0f);
            calibrating=false;contacts.Clear();ResetSamples();
            notice=VRMode?"双手舒适展开，双握持键按住后松开可记录范围":"鼠标瞄准球体，左键/右键分别模拟左右手出拳";
            feedbackUntil=Now+8;
        }
        void LoadRecord()
        {
            signature="w"+Mathf.RoundToInt(targetWidth*100)+"-p"+Mathf.RoundToInt(Session.PunchThreshold*100)+"-"+(VRMode?"vive":"mouse");
            LastSavePath=Path.Combine(Application.persistentDataPath,"bitting-lake-01-v1-"+signature+".json");
            record=new Record { settings=signature };
            foreach(string file in new[]{LastSavePath,LastSavePath+".bak"})
                try { if(File.Exists(file)){var r=JsonUtility.FromJson<Record>(File.ReadAllText(file));if(r!=null&&r.settings==signature&&r.bestStars>=0&&r.bestStars<=3){record=r;break;}} }
                catch(Exception) { /* Invalid records fall back to the backup or clean defaults. */ }
        }
        void SaveRecord()
        {
            if(saved||VerificationMode)return;saved=true;
            record.bestStars=Mathf.Max(record.bestStars,Session.Stars);record.bestScore=Mathf.Max(record.bestScore,Session.Score);
            record.lastHits=Session.Hits;record.lastGreenErrors=Session.GreenErrors;record.lastGreenAvoided=Session.GreenAvoided;
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(LastSavePath));
                string temp=LastSavePath+".tmp";File.WriteAllText(temp,JsonUtility.ToJson(record,true));
                if(File.Exists(LastSavePath))File.Replace(temp,LastSavePath,LastSavePath+".bak");else File.Move(temp,LastSavePath);
            }catch(Exception e){notice="成绩暂未保存，可继续重试";Debug.LogWarning("Lake save: "+e.Message);}
        }
        public void BeginRound()
        {
            if(originNeedsCalibration)Calibrate();focusPaused=false;
            ClearTargets();saved=false;PresentedTargets=0;FeedbackEvents=0;contacts.Clear();activated.Clear();ResetSamples();
            notice="";feedbackUntil=0;lastMenuFocus=-1;
            if(!VerificationMode)RoundSeed++;random=new System.Random(RoundSeed);
            LoadRecord();Session.Start();
        }
        public bool VerificationPunch(int targetId,bool left)
        {
            if(!VerificationMode||VRMode||Session.Phase!=LakePhase.Playing||!locations.ContainsKey(targetId))return false;
            desktopAim=View.transform.TransformPoint(locations[targetId]);desktopPunchTime=Now;desktopPunchHand=left?0:1;return true;
        }
        public void ReturnToReady()
        { ClearTargets();contacts.Clear();ResetSamples();Session.Reset();resumeCountdown=0;notice="红蓝球出拳击打，绿球请等待离场"; }
        void ClearTargets()
        { StopFeedback();if(audioSource)audioSource.Stop();foreach(var v in visuals.Values)if(v)v.SetActive(false);locations.Clear();activated.Clear();pendingPlacement.Clear();if(View)View.ClearEffects(); }
        void ResetSamples(){foreach(var h in hands){h.baseline=false;h.sampleAt=0;}desktopPunchHand=-1;contacts.Clear();}
        void PhaseChanged()
        {
            if(Session.Phase==LakePhase.Paused){StopFeedback();audioSource.Stop();View.ClearEffects();resumeCountdown=0;ResetSamples();}
            if(Session.Phase==LakePhase.Results){StopFeedback();View.ClearEffects();notice="本轮结束，可以再玩或返回准备";SaveRecord();if(Session.Stars>0){View.Burst(View.transform.position+Vector3.up*.24f,Color.Lerp(Color.white,new Color(1,.76f,.25f),.5f),false);Play(uiClip);if(haptics){LakeXRInput.Pulse(true,.15f,.08f);LakeXRInput.Pulse(false,.15f,.08f);}}}
            UpdateDisplay();
        }
        void Button(int n)
        {
            View.FlashButton(n);
            if(VRMode&&haptics&&menuFeedbackHand>=0)LakeXRInput.Pulse(menuFeedbackHand==0,.11f,.025f);
            Play(uiClip);
            switch(Session.Phase)
            {
                case LakePhase.Ready:
                    if(n==0){if(VRMode&&!BothTracked()){notice="等待头显与双手有效追踪";break;}BeginRound();}else if(n==1){Calibrate();calibrating=VRMode;}else CycleFeedback();break;
                case LakePhase.Playing: if(n==0)Session.Pause();break;
                case LakePhase.Paused:
                    if(n==0){if(originNeedsCalibration){ReturnToReady();Calibrate();notice="请重新确认站位，再开始挑战";break;}if(!PlacePending())break;if(HandsClear() && (!VRMode||BothTracked())){resumeCountdown=3;notice="保持站位，准备继续";}else notice="先移开双手，确认追踪正常";}
                    else if(n==1)BeginRound();else ReturnToReady();break;
                case LakePhase.Results: if(n==0)BeginRound();else if(n==1)ReturnToReady();else CycleFeedback();break;
            }
            UpdateDisplay();
        }
        bool BothTracked(){Vector3 p;Quaternion q;return hands[0].valid&&hands[1].valid&&LakeXRInput.HeadsetActive&&LakeXRInput.TryHead(out p,out q);}
        bool HandsClear()
        {
            if(!VRMode)return true;
            foreach(var ball in Session.Balls)if(ball.Active&&!ball.Resolved&&locations.ContainsKey(ball.Id))
                foreach(var h in hands)if(Vector3.Distance(h.current,View.transform.TransformPoint(locations[ball.Id]))<.18f)return false;
            return true;
        }
        void OnApplicationFocus(bool focus)
        { if(!focus&&!Application.isEditor&&!Application.isBatchMode&&Session!=null&&Session.Phase==LakePhase.Playing){focusPaused=true;Session.Pause();} }
        void OnApplicationPause(bool paused){if(paused&&Session!=null&&(Session.Phase==LakePhase.Playing||Session.Phase==LakePhase.Countdown))Session.Pause();}
        void Update()
        {
            if(Session==null)return;
            if(!VRMode&&LakeXRInput.HeadsetActive&&(Session.Phase==LakePhase.Ready||Session.Phase==LakePhase.Results))
            {VRMode=true;SetupTracking();ApplyHead();Calibrate();LoadRecord();}
            ApplyHead();ReadHands();
            Vector3 hp;Quaternion hq;if(VRMode&&!firstHeadPose&&LakeXRInput.TryHead(out hp,out hq)){Calibrate();LoadRecord();}
            if(VRMode && !BothTracked() && (Session.Phase==LakePhase.Playing||Session.Phase==LakePhase.Countdown))
            {notice="追踪中断，检查头显和双手后继续";Session.Pause();}
            if(resumeCountdown>0)
            {
                if(!HandsClear()||(VRMode&&!BothTracked()))resumeCountdown=0;
                else {resumeCountdown-=Step;if(resumeCountdown<=0){ResetSamples();Session.Resume();focusPaused=false;}}
            }
            ReadActions();
            Session.Tick(Step);
            if(Session.Phase==LakePhase.Playing)ResolveContacts();else contacts.Clear();
            foreach(var ball in Session.Balls)
            {
                GameObject v;if(!visuals.TryGetValue(ball.Id,out v)||!v)continue;
                bool visible=ball.Spawned&&!ball.Resolved;
                v.SetActive(visible);
                if(visible)View.TargetProgress(v,Mathf.Clamp01((ball.ExpiresAt-Session.Time)/2.4f),!ball.Active,ball.Touched,Session.Phase==LakePhase.Playing?Step:0);
            }
            UpdateDisplay();
        }
        void ReadHands()
        {
            if(VRMode)
            {
                for(int i=0;i<2;i++)
                {
                    LakeXRInput.HandSample s;bool valid=LakeXRInput.TryHand(i==0,out s)&&s.tracked;
                    var h=hands[i];h.valid=valid;h.model.SetActive(valid);
                    h.model.GetComponent<LakeGloveVisualPose>().SetPunchReach(0,viewCamera.transform.right,false);
                    if(valid)
                    {
                        var gripRotation=Rig.rotation*s.rotation;
                        var offset=trackedGlovePositionOffset;if(i==0)offset.x=-offset.x;
                        var angles=trackedGloveRotationOffset;if(i==0){angles.y=-angles.y;angles.z=-angles.z;}
                        h.model.transform.SetPositionAndRotation(Rig.TransformPoint(s.position+TrackingOffset())+gripRotation*offset,gripRotation*Quaternion.Euler(angles));
                        h.current=h.model.transform.TransformPoint(new Vector3(0,0,.06f));
                    }
                    else h.baseline=false;
                }
            }
            else
            {
                for(int i=0;i<2;i++)
                {
                    var h=hands[i];h.valid=true;
                    Vector3 rest=viewCamera.transform.position+viewCamera.transform.right*(i==0?-.36f:.36f)-Vector3.up*.28f+viewCamera.transform.forward*.55f;
                    rest+=Vector3.up*(Mathf.Sin(Now*1.8f+i*.6f)*.004f);
                    Vector3 pose=rest;float reach=0;
                    if(desktopPunchHand==i)
                    {
                        float t=Now-desktopPunchTime;
                        Vector3 wind=rest-viewCamera.transform.forward*.055f-Vector3.up*.012f;
                        if(t<.045f)pose=Vector3.Lerp(rest,wind,Mathf.SmoothStep(0,1,t/.045f));
                        else if(t<.165f){float u=(t-.045f)/.12f;reach=1-Mathf.Pow(1-u,3);pose=Vector3.Lerp(wind,desktopAim,reach)+Vector3.up*(Mathf.Sin(u*Mathf.PI)*.035f);}
                        else if(t<.205f){reach=1;pose=desktopAim;}
                        else if(t<.425f){reach=1-Mathf.SmoothStep(0,1,(t-.205f)/.22f);pose=Vector3.Lerp(rest,desktopAim,reach);}
                        else desktopPunchHand=-1;
                    }
                    h.current=pose;
                    Quaternion guard=viewCamera.transform.rotation*Quaternion.Euler(-5,i==0?8:-8,i==0?-12:12);
                    Quaternion punching=Quaternion.LookRotation((desktopAim-rest).sqrMagnitude>.01f?(desktopAim-rest).normalized:viewCamera.transform.forward,Vector3.up)*Quaternion.Euler(0,0,i==0?-7:7);
                    h.model.transform.SetPositionAndRotation(h.current,Quaternion.Slerp(guard,punching,reach));
                    h.model.GetComponent<LakeGloveVisualPose>().SetPunchReach(reach,viewCamera.transform.right);
                }
            }
            foreach(var h in hands)
            {
                float t=Now-h.impactAt;
                float squash=t<.18f?Mathf.Sin(Mathf.Clamp01(t/.18f)*Mathf.PI)*.045f:0;
                float width=VRMode?1f:1.25f;
                h.model.transform.localScale=new Vector3(width*(1+squash),width*(1+squash*.6f),1-squash);
            }
        }
        void ReadActions()
        {
            if(!VRMode)
            {
                bool primary=Input.GetMouseButtonDown(0),secondary=Input.GetMouseButtonDown(1);
                Ray ray=viewCamera.ScreenPointToRay(Input.mousePosition);
                bool over=View.TryRay(ray,primary);
                bool aiming=false;
                if(Session.Phase==LakePhase.Playing)
                {
                    float distance;var aimingPlane=new Plane(-View.transform.forward,View.transform.position);
                    if(aimingPlane.Raycast(ray,out distance))
                    {
                        Vector3 point=ray.GetPoint(distance),local=View.transform.InverseTransformPoint(point);
                        aiming=Mathf.Abs(local.x)<.90f&&local.y>-.29f&&local.y<.29f;
                        if(aiming)pointer.Show(ray.origin,point,View.transform.forward,false,false);
                    }
                }
                if(!aiming)pointer.Hide();Cursor.visible=!aiming;
                if((primary||secondary)&&!over&&Session.Phase==LakePhase.Playing)
                {
                    float d;var plane=new Plane(-View.transform.forward,View.transform.position);
                    if(plane.Raycast(ray,out d)){desktopAim=ray.GetPoint(d);desktopPunchTime=Now;desktopPunchHand=primary?0:1;}
                }
                if(Input.GetKeyDown(KeyCode.Space)&&(Session.Phase==LakePhase.Ready||Session.Phase==LakePhase.Results))BeginRound();
                if(Input.GetKeyDown(KeyCode.R))BeginRound();
                if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.P)){if(Session.Phase==LakePhase.Playing||Session.Phase==LakePhase.Countdown)Session.Pause();else if(Session.Phase==LakePhase.Paused)Button(0);}
                return;
            }
            LakeXRInput.HandSample left,right;LakeXRInput.TryHand(true,out left);LakeXRInput.TryHand(false,out right);
            bool menu=left.menu||right.menu;
            if(menu&&!lastMenu){if(Session.Phase==LakePhase.Playing||Session.Phase==LakePhase.Countdown)Session.Pause();else if(Session.Phase==LakePhase.Paused)Button(0);}lastMenu=menu;
            for(int i=0;i<2;i++)
            {
                menuIndices[i]=-1;
                if(!hands[i].valid)continue;
                menuRays[i]=new Ray(hands[i].model.transform.position,hands[i].model.transform.forward);
                View.RaycastButton(menuRays[i],out menuIndices[i],out menuPoints[i]);
            }
            bool leftPress=left.trigger&&!lastTriggerL,rightPress=right.trigger&&!lastTriggerR;
            int selected=SelectMenuHand(menuPointerHand,menuIndices[0],menuIndices[1],leftPress,rightPress);
            int focus=selected>=0?menuIndices[selected]:-1;View.FocusButton(focus);
            if(selected>=0)
            {
                bool changed=menuPointerHand!=selected||lastMenuFocus!=focus;
                menuPointerHand=selected;
                pointer.Show(hands[selected].model.transform.TransformPoint(new Vector3(0,0,.14f)),menuPoints[selected],View.transform.forward,true,true);
                if(changed&&haptics&&Now>=nextHoverFeedback[selected]){LakeXRInput.Pulse(selected==0,.055f,.018f);nextHoverFeedback[selected]=Now+.15f;}
                menuFeedbackHand=selected;
                if(selected==0?leftPress:rightPress)View.TryRay(menuRays[selected],true);
            }
            else if(Session.Phase!=LakePhase.Playing&&Session.Phase!=LakePhase.Countdown)
            {
                int hand=hands[menuPointerHand].valid?menuPointerHand:(hands[0].valid?0:1);
                float distance;var plane=new Plane(-View.transform.forward,View.transform.position);
                if(hands[hand].valid&&plane.Raycast(menuRays[hand],out distance)&&distance<2f)
                    pointer.Show(hands[hand].model.transform.TransformPoint(new Vector3(0,0,.14f)),menuRays[hand].GetPoint(distance),View.transform.forward,true,false);
                else pointer.Hide();
            }
            else pointer.Hide();
            lastMenuFocus=focus;
            for(int i=0;i<2;i++)if(hands[i].valid){menuFeedbackHand=i;View.TouchButton(hands[i].current,i==0,Now);}
            menuFeedbackHand=-1;
            lastTriggerL=left.trigger;lastTriggerR=right.trigger;
            bool both=left.grip&&right.grip;
            if(Session.Phase==LakePhase.Ready && calibrating && lastGripBoth&&!both&&BothTracked())
            {
                var a=View.transform.InverseTransformPoint(hands[0].current);var b=View.transform.InverseTransformPoint(hands[1].current);
                targetWidth=Mathf.Clamp(Mathf.Abs(a.x-b.x)-.1f,.4f,.95f);calibrating=false;notice="触达范围已记录，按开始进入挑战";LoadRecord();
            }
            lastGripBoth=both;
        }
        public static int SelectMenuHand(int previous,int leftIndex,int rightIndex,bool leftPressed,bool rightPressed)
        {
            if(leftPressed&&leftIndex>=0)return 0;if(rightPressed&&rightIndex>=0)return 1;
            if(previous==0&&leftIndex>=0)return 0;if(previous==1&&rightIndex>=0)return 1;
            return leftIndex>=0?0:rightIndex>=0?1:-1;
        }
        void Spawn(LakeBall ball)
        {
            if(ball.Kind!=BallKind.Green)ball.Kind=random.Next(2)==0?BallKind.Red:BallKind.Blue;
            if(!PlaceBall(ball)){pendingPlacement.Add(ball);notice="出球区被占用，移开双手后继续";Session.Pause();}
        }
        bool PlacePending(){for(int i=pendingPlacement.Count-1;i>=0;i--){if(!PlaceBall(pendingPlacement[i])){notice="先移开双手，让出球体空间";return false;}pendingPlacement.RemoveAt(i);}return true;}
        bool PlaceBall(LakeBall ball)
        {
            Vector3 local=Vector3.zero;bool found=false;int offset=random.Next(9);
            for(int attempt=0;attempt<9;attempt++)
            {
                int point=(attempt+offset)%9;local=new Vector3((point%3-1)*targetWidth*.46f,(point/3-1)*.19f,0);
                if(point==4&&ball.Kind!=BallKind.Green)continue;
                bool blocked=false;Vector3 world=View.transform.TransformPoint(local);
                foreach(var h in hands)if(h.valid&&Vector3.Distance(h.current,world)<.19f)blocked=true;
                foreach(var other in Session.Balls)if(other.Id!=ball.Id&&!other.Resolved&&locations.ContainsKey(other.Id)&&Mathf.Abs(other.SpawnTime-ball.SpawnTime)<2.8f&&Vector3.Distance(local,locations[other.Id])<.30f)blocked=true;
                if(!blocked){found=true;break;}
            }
            if(!found)return false;
            locations[ball.Id]=local;GameObject target;
            if(!visuals.TryGetValue(ball.Id,out target)||!target){target=View.CreateTarget(ball.Kind,ball.Id);visuals[ball.Id]=target;}
            else{target.SetActive(true);View.RecolorTarget(target,ball.Kind);}
            target.transform.localPosition=local;PresentedTargets++;return true;
        }
        void ResolveContacts()
        {
            sweep.Clear();float now=Now;
            foreach(var ball in Session.Balls)if(ball.Active&&!ball.Resolved&&!activated.Contains(ball.Id)&&locations.ContainsKey(ball.Id))
            {
                Vector3 center=View.transform.TransformPoint(locations[ball.Id]);
                foreach(var h in hands)if(h.valid&&Vector3.Distance(h.current,center)<.15f)
                {notice="目标区域被占用，移开双手后继续";Session.Pause();return;}
                activated.Add(ball.Id);
            }
            for(int hi=0;hi<2;hi++)
            {
                var hand=hands[hi];if(!hand.valid)continue;
                if(!hand.baseline){hand.previous=hand.current;hand.sampleAt=now;hand.baseline=true;continue;}
                float dt=now-hand.sampleAt;float speed=dt>0?Vector3.Distance(hand.previous,hand.current)/dt:0;
                foreach(var ball in Session.Balls)
                {
                    if(!ball.Active||ball.Resolved||!locations.ContainsKey(ball.Id))continue;
                    Vector3 center=View.transform.TransformPoint(locations[ball.Id]);long key=(long)ball.Id*2+hi;
                    float at;bool crossed=SweepSphere(hand.previous,hand.current,center,.15f,out at);
                    bool inside=Vector3.Distance(hand.current,center)<.15f;
                    if(crossed&&!contacts.Contains(key))sweep.Add(new Contact{id=ball.Id,hand=hi,at=at,speed=speed});
                    if(inside)contacts.Add(key);else contacts.Remove(key);
                }
                hand.previous=hand.current;hand.sampleAt=now;
            }
            sweep.Sort((a,b)=>{int t=a.at.CompareTo(b.at);if(t!=0)return t;var aa=FindBall(a.id);var bb=FindBall(b.id);if(aa.Kind!=bb.Kind){if(aa.Kind==BallKind.Green)return -1;if(bb.Kind==BallKind.Green)return 1;}return a.hand.CompareTo(b.hand);});
            foreach(var c in sweep)
            {
                hitHand=c.hand;
                if(!Session.Hit(c.id,c.speed)){var ball=FindBall(c.id);if(ball.Active&&!ball.Resolved&&ball.Kind!=BallKind.Green&&c.speed<Session.PunchThreshold){notice="轻触不会消除，请明确出拳";feedbackUntil=Now+1;}}
            }
        }
        LakeBall FindBall(int id){foreach(var b in Session.Balls)if(b.Id==id)return b;return null;}
        public static bool SweepSphere(Vector3 a,Vector3 b,Vector3 center,float radius,out float at)
        {
            Vector3 delta=b-a,offset=a-center;float dd=Vector3.Dot(delta,delta);at=0;
            if(offset.sqrMagnitude<=radius*radius)return true;
            if(dd<.0000001f)return false;
            float proj=Vector3.Dot(offset,delta),disc=proj*proj-dd*(offset.sqrMagnitude-radius*radius);
            if(disc<0)return false;at=(-proj-Mathf.Sqrt(disc))/dd;return at>=0&&at<=1;
        }
        void Resolved(LakeBall ball,string result)
        {
            if(result=="hit"||result=="green-error")
            {
                FeedbackEvents++;bool error=result=="green-error";Color c=error?new Color(1,.65f,.20f):ball.Kind==BallKind.Red?new Color(1,.22f,.3f):new Color(.16f,.5f,1);
                hands[hitHand].impactAt=Now;
                if(!error&&visuals.TryGetValue(ball.Id,out var struckTarget)&&struckTarget)struckTarget.SetActive(false);
                if(locations.ContainsKey(ball.Id))
                {
                    Vector3 point=View.transform.TransformPoint(locations[ball.Id]);View.Burst(point,error?c:(ball.Kind==BallKind.Red?LakePresentation.Red:LakePresentation.Blue),error,Session.Combo,hitHand==0);
                    View.ImpactNumber(point,error?"误触  −50":"+"+(100*(1+Mathf.Min(Session.Combo/10,5)*.1f)).ToString("0"),c);
                }
                notice=error?"误触绿球  −50  · 连击归零":"命中  +"+(100*(1+Mathf.Min(Session.Combo/10,5)*.1f)).ToString("0");
                feedbackUntil=Now+1;Play(error?errorClip:hitClip);
                if(haptics&&(error||Now>=nextFeedback[hitHand]))
                {
                    if(error){if(errorPulses[hitHand]!=null)StopCoroutine(errorPulses[hitHand]);errorPulses[hitHand]=StartCoroutine(ErrorPulse(hitHand==0));}
                    else LakeXRInput.Pulse(hitHand==0,.16f,.045f);
                    nextFeedback[hitHand]=Now+.12f;
                }
            }
            else if(result=="miss"){notice="漏击：看准球体，明确出拳";feedbackUntil=Now+1;}
        }
        void UpdateDisplay()
        {
            string state="",center="",a="",b="",c="";bool A=true,B=false,C=false;
            switch(Session.Phase)
            {
                case LakePhase.Ready:
                    state=VRMode?"VIVE 双手模式":"桌面试玩";
                    center=calibrating?"双手舒适展开\n按住两个握持键，松开记录宽度":"红 / 蓝：出拳击打\n绿色 ×：请勿触碰\n60秒内命中16球，绿球误触不超过2次";
                    a="开始挑战";b="校准面板";c=FeedbackLabel();B=C=true;break;
                case LakePhase.Countdown:state="准备开始";center=Mathf.CeilToInt(Session.CountdownRemaining).ToString();A=false;break;
                case LakePhase.Playing:state="";A=false;break;
                case LakePhase.Paused:
                    state="已暂停，计时与判定已冻结";center=resumeCountdown>0?"准备继续  "+Mathf.CeilToInt(resumeCountdown):"双手移出目标后继续\n"+(focusPaused?"窗口失去焦点，已为你暂停":"可随时重试或返回准备");
                    a="继续";b="重新挑战";c="返回准备";B=C=true;break;
                case LakePhase.Results:
                    state=Session.Stars>0?"湖畔初练 · 已通关":"本轮结束 · 再试一次";
                    center=(Session.Stars>0?new string('★',Session.Stars)+new string('☆',3-Session.Stars):"目标尚未达成")+"\n命中 "+Session.Hits+" / 20    误触 "+Session.GreenErrors+" / 8\n"+(Session.Stars>0?"已解锁樱花连线（待后续制作）":"还需命中 "+Mathf.Max(0,16-Session.Hits)+" 球；绿球误触需 ≤2");
                    a="再来一次";b="返回准备";c=FeedbackLabel();B=C=true;break;
            }
            if(calibrating&&Session.Phase==LakePhase.Ready)state="校准：按舒适范围，不必过伸";
            string tip=Now<feedbackUntil||Session.Phase!=LakePhase.Playing?notice:"红蓝可打   × 绿色勿碰";
            if(!VRMode&&Session.Phase==LakePhase.Ready)tip="左 / 右键出拳   SPACE 开始   P 暂停   R 重试";
            View.Display("湖畔初练",state,"得分 "+Session.Score+"   连击 "+Session.Combo,
                "命中 "+Session.Hits+"/20  误触 "+Session.GreenErrors+"   剩余 "+Mathf.CeilToInt(Mathf.Max(0,60-Session.Time)).ToString("00")+"秒",tip,a,b,c);
            View.SetCenterText(center);View.ShowButtons(A,B,C);
        }
        AudioClip MakeSound(string name,float duration,float frequency)
        {
            int rate=22050;var data=new float[(int)(rate*duration)];var random=new System.Random(34);
            for(int i=0;i<data.Length;i++){float t=(float)i/rate;data[i]=((float)(random.NextDouble()*2-1)*.4f+Mathf.Sin(t*frequency*Mathf.PI*2)*.25f)*Mathf.Exp(-t/duration*8);}
            var clip=AudioClip.Create(name,data.Length,1,rate,false);clip.SetData(data,0);return clip;
        }
        void Play(AudioClip clip){if(sound&&clip)audioSource.PlayOneShot(clip);}
        string FeedbackLabel(){return "声音"+(sound?"开":"关")+"  振动"+(haptics?"开":"关");}
        void StopFeedback(){StopAllCoroutines();for(int i=0;i<2;i++)errorPulses[i]=null;LakeXRInput.StopHaptics();}
        void CycleFeedback(){if(haptics&&sound)haptics=false;else if(sound)sound=false;else if(!haptics)haptics=true;else sound=true;StopFeedback();}
        IEnumerator ErrorPulse(bool left){LakeXRInput.StopHaptics(left);LakeXRInput.Pulse(left,.19f,.035f);yield return new WaitForSecondsRealtime(.10f);if(Session.Phase==LakePhase.Playing&&haptics)LakeXRInput.Pulse(left,.19f,.09f);errorPulses[left?0:1]=null;}
        void OnDestroy(){foreach(var h in hands)if(h.model)Destroy(h.model);if(pointer)Destroy(pointer.gameObject);if(View)Destroy(View.gameObject);if(hitClip)Destroy(hitClip);if(errorClip)Destroy(errorClip);if(uiClip)Destroy(uiClip);}
    }
}
