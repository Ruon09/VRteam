using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.InputSystem;

public sealed class LoopResultUI : MonoBehaviour
{
    [SerializeField] private Text title;
    [SerializeField] private Transform panel;
    [SerializeField] private string titleScene;
    [SerializeField] private string battleScene;
    [Header("Result fields")]
    [SerializeField] private Text rankLabel, timeLabel, damageLabel, accuracyLabel, totalLabel, scoreBreakdown;
    [SerializeField] private Image scoreFill;
    private bool released, loading;
    public void SetResult(BattleResultData result)
    {
        if(result==null){if(title!=null)title.text="NO BATTLE DATA";return;}
        title.text=result.victory?"VICTORY!":"DEFEAT";
        title.color=result.victory?new Color(1f,.85f,.45f):new Color(.95f,.55f,.4f);
        int seconds=Mathf.FloorToInt(result.elapsedSeconds);
        timeLabel.text=$"{seconds/60:00}:{seconds%60:00}";
        damageLabel.text=$"{result.damageCount} HITS";
        accuracyLabel.text=result.skillsUsed==0?"NOT USED":$"{result.Accuracy*100:0}%  ({result.skillsHit}/{result.skillsUsed})";
        rankLabel.text=result.Rank;
        rankLabel.fontSize=result.victory?48:20;
        totalLabel.text=result.victory?$"{result.TotalPoints}<size=25> / 100</size>":"TRY AGAIN";
        scoreBreakdown.text=result.victory?$"TIME {result.timePoints}/30    SURVIVAL {result.damagePoints}/30    SKILL {result.accuracyPoints}/40":"Your battle record — challenge again.";
        if(scoreFill!=null) { float fraction=result.victory?result.TotalPoints/100f:0f; scoreFill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,600*fraction); scoreFill.rectTransform.anchoredPosition=new Vector2(-140+300*fraction,-204); }
    }
    private float readyAt;
    private IEnumerator Start()
    {
        var recorder = FindFirstObjectByType<BattleResultRecorder>();
        while (recorder != null && recorder.HasFinished && !recorder.IsFinalized)
            yield return null;
#if UNITY_EDITOR
        if (recorder == null)
        {
            // Standalone editor preview only. Real battles always use their recorder.
            if (Camera.main == null)
            {
                var cameraObject = new GameObject("Result Preview Camera");
                SceneManager.MoveGameObjectToScene(cameraObject, gameObject.scene);
                cameraObject.tag = "MainCamera";
                var previewCamera = cameraObject.AddComponent<Camera>();
                previewCamera.clearFlags = CameraClearFlags.SolidColor;
                previewCamera.backgroundColor = new Color(.015f, .02f, .035f);
                previewCamera.nearClipPlane = .01f;
                previewCamera.fieldOfView = 35f;
                previewCamera.transform.position = new Vector3(0, 1.65f, 0);
            }
            SetResult(BattleResultData.Create(true, 85f, 1, 10, 8));
            title.text = "VICTORY! <size=18>PREVIEW</size>";
            Debug.Log("Standalone result preview: sample results, not a real battle score.");
        }
        else SetResult(recorder.IsFinalized ? recorder.Result : null);
#else
        SetResult(recorder != null && recorder.IsFinalized ? recorder.Result : null);
#endif
        readyAt = Time.unscaledTime + .5f;
    }
    private void LateUpdate()
    {
        var camera = Camera.main;
        if (camera != null && panel != null) panel.SetPositionAndRotation(camera.transform.TransformPoint(new Vector3(0,0,1.8f)), camera.transform.rotation);
    }
    private void Update()
    {
        var device = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out bool primary);
        device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out bool secondary);
        if (!primary && !secondary) released = true;
        if (Time.unscaledTime < readyAt) return;
        if (released && primary) ReturnToTitle();
        else if (released && secondary) Replay();
#if UNITY_EDITOR
        if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame) ReturnToTitle();
        else if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) Replay();
#endif
    }
    public void ReturnToTitle() => Load(titleScene);
    public void Replay() => Load(battleScene);
    private void Load(string scene)
    {
        if (loading) return;
        if (!Application.CanStreamedLevelBeLoaded(scene)) { Debug.LogError("Scene missing: " + scene); return; }
        loading = true;
        SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
    }
}
