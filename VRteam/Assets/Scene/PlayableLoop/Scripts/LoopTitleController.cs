using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class LoopTitleController : MonoBehaviour
{
    [SerializeField] private string battleScene;
    [SerializeField] private Transform head;
    [SerializeField] private Button startButton;
    [SerializeField] private Text desktopHint;
    [Header("Punch to start")]
    [SerializeField, Min(.1f)] private float punchSpeed=1.2f;
    [SerializeField, Min(.05f)] private float punchDistance=.16f;
    [SerializeField, Range(5,45)] private float punchAngle=25f;
    private readonly SwingGestureRecognizer[] gestures={new SwingGestureRecognizer(),new SwingGestureRecognizer()};
    private readonly bool[] tracked=new bool[2];
    private bool released, loading;
    private float readyAt;
    private void Start(){readyAt=Time.unscaledTime+1f;if(startButton!=null)startButton.onClick.AddListener(StartBattle);}
    private void OnDestroy(){if(startButton!=null)startButton.onClick.RemoveListener(StartBattle);}
    private void Update()
    {
        bool pressed=Pressed(XRNode.LeftHand)||Pressed(XRNode.RightHand);
        if(!pressed)released=true;
        if(loading)return;
        if(Time.unscaledTime<readyAt){tracked[0]=tracked[1]=false;return;}
        if(released&&pressed){StartBattle();return;}
        for(int i=0;i<2;i++)
        {
            var device=InputDevices.GetDeviceAtXRNode(i==0?XRNode.LeftHand:XRNode.RightHand);
            bool valid=device.isValid&&device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked,out bool isTracked)&&isTracked;
            if(!valid||!device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition,out Vector3 position)){tracked[i]=false;continue;}
            if(!tracked[i]){gestures[i].Reset(position);tracked[i]=true;continue;}
            Vector3 forward=Vector3.ProjectOnPlane(head.forward,Vector3.up).normalized;
            if(head.parent!=null)forward=head.parent.InverseTransformDirection(forward);
            if(SamplePunch(i,position,Time.unscaledTime,Time.unscaledDeltaTime,forward)){StartBattle();return;}
        }
#if UNITY_EDITOR
        if(Keyboard.current!=null){if(Keyboard.current.enterKey.wasPressedThisFrame)StartBattle();else if(Keyboard.current.spaceKey.wasPressedThisFrame)PreviewPunch();}
#endif
    }
    public bool SamplePunch(int hand,Vector3 position,float now,float dt,Vector3 forward)
    {
        return gestures[hand].Sample(position,now,dt,false,true,forward,Vector3.up,hand==0,punchSpeed,punchDistance,.35f,punchAngle,out _,out _,out _);
    }
    // The desktop test feeds the same recognizer used by tracked controllers.
    public void PreviewPunch()
    {
        gestures[0].Reset(Vector3.zero);
        for(int i=1;i<=12;i++)if(SamplePunch(0,Vector3.forward*(i*.02f),Time.unscaledTime+i/90f,1f/90f,Vector3.forward)){StartBattle();break;}
    }
    private void LateUpdate()
    {
#if UNITY_EDITOR
        bool desktop=!XRSettings.isDeviceActive;
        if(desktopHint!=null)desktopHint.gameObject.SetActive(desktop);
        if(desktop&&head!=null){head.parent.localPosition=Vector3.zero;head.localPosition=new Vector3(0,1.65f,0);head.localRotation=Quaternion.identity;}
#else
        if(desktopHint!=null)desktopHint.gameObject.SetActive(false);
#endif
    }
    private static bool Pressed(XRNode hand)
    {
        var device=InputDevices.GetDeviceAtXRNode(hand);
        return (device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton,out bool a)&&a)
            ||(device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton,out bool trigger)&&trigger);
    }
    public void StartBattle()
    {
        if(loading||Time.unscaledTime<readyAt)return;
        if(!Application.CanStreamedLevelBeLoaded(battleScene)){Debug.LogError("Battle scene missing: "+battleScene);return;}
        loading=true;if(startButton!=null)startButton.interactable=false;
        SceneManager.LoadSceneAsync(battleScene,LoadSceneMode.Single);
    }
}
