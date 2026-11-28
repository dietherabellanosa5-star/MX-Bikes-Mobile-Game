using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MXBikesMobile
{
    /// <summary>Attach to a Canvas controls root. Wire UI zones in Inspector.</summary>
    public sealed class ErgonomicTouchInput : MonoBehaviour
    {
        [Serializable] public class HudElement
        {
            public string id;
            public RectTransform rect;
            [Range(0.2f, 1f)] public float opacity = 0.8f;
            public Vector2 size = new Vector2(150, 150);
        }
        [Serializable] class HudLayout { public List<HudItem> items = new List<HudItem>(); }
        [Serializable] class HudItem { public string id; public Vector2 anchoredPosition; public Vector2 size; public float opacity; }

        [Header("Control zones")]
        public RectTransform throttleZone, frontBrakeZone, rearBrakeZone, clutchZone;
        public RectTransform stickZone, stickKnob;
        public Image throttleFill, frontBrakeFill, rearBrakeFill;
        public List<HudElement> editableHud = new List<HudElement>();
        [Header("Input tuning")]
        [Range(0f, .3f)] public float stickDeadzone = 0.03f;
        [Range(0.01f, 1f)] public float slideSensitivity = 0.9f;
        public bool leftHanded;
        public bool useGyroscope;
        [Range(0f, 1f)] public float gyroBlend = 0.25f;
        [Header("Haptics")]
        public bool haptics = true;

        public float Throttle { get; private set; }
        public float FrontBrake { get; private set; }
        public float RearBrake { get; private set; }
        public float Clutch { get; private set; }
        public Vector2 Stick { get; private set; }
        public float GyroSteer { get; private set; }

        readonly Dictionary<int, string> fingers = new Dictionary<int, string>();
        readonly Dictionary<string, float> pressure = new Dictionary<string, float>();
        Vector2 stickOrigin;
        const string LayoutKey = "MXBikesMobile.HUDLayout";

        void OnEnable()
        {
            Input.multiTouchEnabled = true;
            if (useGyroscope) Input.gyro.enabled = true;
            LoadHudLayout();
        }

        void Update()
        {
            ReadTouches();
            Throttle = pressure.GetValueOrDefault("gas");
            FrontBrake = pressure.GetValueOrDefault("front");
            RearBrake = pressure.GetValueOrDefault("rear");
            Clutch = pressure.GetValueOrDefault("clutch");
            if (useGyroscope)
            {
                float raw = Mathf.Clamp(Input.acceleration.x * 1.8f, -1f, 1f);
                GyroSteer = Mathf.Lerp(GyroSteer, raw, Time.deltaTime * 5f);
                Stick = Vector2.Lerp(Stick, new Vector2(Mathf.Lerp(Stick.x, GyroSteer, gyroBlend), Stick.y), Time.deltaTime * 5f);
            }
            SetFill(throttleFill, Throttle); SetFill(frontBrakeFill, FrontBrake); SetFill(rearBrakeFill, RearBrake);
        }

        void ReadTouches()
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began)
                {
                    string zone = HitZone(t.position);
                    if (!string.IsNullOrEmpty(zone)) { fingers[t.fingerId] = zone; HapticClick(); }
                }
                if (!fingers.TryGetValue(t.fingerId, out string activeZone)) continue;
                if (activeZone == "stick") UpdateStick(t.position);
                else
                {
                    RectTransform r = ZoneRect(activeZone);
                    float value = r ? Mathf.Clamp01(1f - Mathf.InverseLerp(r.position.y - r.rect.height * r.lossyScale.y * .5f, r.position.y + r.rect.height * r.lossyScale.y * .5f, t.position.y)) : 1f;
                    pressure[activeZone] = Mathf.Clamp01(value * slideSensitivity + (1f - slideSensitivity));
                }
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    fingers.Remove(t.fingerId);
                    if (activeZone == "stick") Stick = Vector2.zero; else pressure[activeZone] = 0f;
                }
            }
        }

        string HitZone(Vector2 p)
        {
            if (Contains(throttleZone,p)) return "gas";
            if (Contains(frontBrakeZone,p)) return "front";
            if (Contains(rearBrakeZone,p)) return "rear";
            if (Contains(clutchZone,p)) return "clutch";
            if (Contains(stickZone,p)) { stickOrigin = p; return "stick"; }
            return null;
        }
        RectTransform ZoneRect(string id) => id=="gas"?throttleZone:id=="front"?frontBrakeZone:id=="rear"?rearBrakeZone:id=="clutch"?clutchZone:null;
        static bool Contains(RectTransform r, Vector2 p) => r && RectTransformUtility.RectangleContainsScreenPoint(r,p,null);
        void UpdateStick(Vector2 p)
        {
            if (!stickZone) return;
            Vector2 delta = (p-stickOrigin) / Mathf.Max(1f, Mathf.Min(stickZone.rect.width,stickZone.rect.height)*stickZone.lossyScale.x*.5f);
            Stick = Vector2.ClampMagnitude(delta,1f);
            if (Stick.magnitude < stickDeadzone) Stick = Vector2.zero;
            if (stickKnob) stickKnob.anchoredPosition = Stick * Mathf.Min(stickZone.rect.width,stickZone.rect.height)*.35f;
        }
        static void SetFill(Image img,float v) { if(img) img.fillAmount=v; }

        public void SaveHudLayout()
        {
            HudLayout data = new HudLayout();
            foreach (var e in editableHud) if(e!=null && e.rect)
                data.items.Add(new HudItem { id=e.id, anchoredPosition=e.rect.anchoredPosition, size=e.rect.sizeDelta, opacity=e.opacity });
            PlayerPrefs.SetString(LayoutKey, JsonUtility.ToJson(data)); PlayerPrefs.Save();
        }
        public void LoadHudLayout()
        {
            if(!PlayerPrefs.HasKey(LayoutKey)) return;
            HudLayout data=JsonUtility.FromJson<HudLayout>(PlayerPrefs.GetString(LayoutKey));
            if(data==null || data.items==null) return;
            foreach(var item in data.items) foreach(var e in editableHud)
                if(e!=null && e.rect && e.id==item.id)
                { e.rect.anchoredPosition=item.anchoredPosition; e.rect.sizeDelta=item.size; e.opacity=item.opacity; var g=e.rect.GetComponent<CanvasGroup>(); if(g) g.alpha=e.opacity; }
        }
        public void SetLeftHanded(bool value) { leftHanded=value; SaveHudLayout(); }

        void HapticClick()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if(!haptics) return;
            try { using(AndroidJavaClass unityPlayer=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using(AndroidJavaObject activity=unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using(AndroidJavaObject view=activity.Call<AndroidJavaObject>("getWindow").Call<AndroidJavaObject>("getDecorView"))
                { view.Call<bool>("performHapticFeedback",1); } }
            catch(Exception) { Handheld.Vibrate(); }
#else
            if(haptics) Handheld.Vibrate();
#endif
        }
    }
}