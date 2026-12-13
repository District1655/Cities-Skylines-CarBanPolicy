using System;
using ColossalFramework;
using ICities;
using UnityEngine;

namespace CarBanPolicy
{
    internal static class BanState
    {
        internal static bool Active
        {
            get { return CarBanPolicyMod.s_cachedBanPrivateCars; }
        }
    }

    /// <summary>低频兜底清扫建筑问题与废弃建筑；日常请求由各 AI 模拟补丁在源头处理。</summary>
    public class CarBanPolicyTicker : MonoBehaviour
    {
        private int s_counter;
        private AudioSource s_audio;
        private AudioClip s_beep;
        private GUIStyle s_toastStyle;
        private Texture2D s_toastBg;

        internal void Beep(float pitch)
        {
            try
            {
                if (s_audio == null)
                {
                    s_audio = gameObject.AddComponent<AudioSource>();
                    s_audio.playOnAwake = false;
                    s_audio.spatialBlend = 0f;
                    s_audio.volume = 0.5f;
                }
                if (s_beep == null)
                {
                    int sr = 44100;
                    int len = sr / 8;
                    float[] data = new float[len];
                    for (int i = 0; i < len; i++)
                    {
                        float t = (float)i / sr;
                        float env = 1f - ((float)i / len);
                        data[i] = Mathf.Sin(2f * Mathf.PI * 660f * t) * env * 0.6f;
                    }
                    s_beep = AudioClip.Create("CarBanPolicyBeep", len, 1, sr, false);
                    s_beep.SetData(data, 0);
                }
                s_audio.pitch = pitch;
                s_audio.PlayOneShot(s_beep);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[CarBanPolicy] 提示音失败: " + e.Message);
            }
        }

        private void OnGUI()
        {
            if (CarBanPolicyMod.s_toastExpire <= Time.realtimeSinceStartup || string.IsNullOrEmpty(CarBanPolicyMod.s_toastText))
            {
                return;
            }
            if (s_toastStyle == null)
            {
                s_toastBg = new Texture2D(1, 1);
                s_toastBg.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.72f));
                s_toastBg.Apply();
                s_toastStyle = new GUIStyle();
                s_toastStyle.normal.background = s_toastBg;
                s_toastStyle.normal.textColor = Color.white;
                s_toastStyle.fontSize = 18;
                s_toastStyle.alignment = TextAnchor.MiddleCenter;
                s_toastStyle.fontStyle = FontStyle.Bold;
            }
            float w = 420f;
            float h = 40f;
            Rect r = new Rect((Screen.width - w) / 2f, 90f, w, h);
            GUI.Label(r, CarBanPolicyMod.s_toastText, s_toastStyle);
        }

        private void Update()
        {
            if (!CarBanPolicyMod.s_modEnabled) return;
            if (Input.GetKeyDown(KeyCode.F2))
            {
                CarBanPolicyMod.AddMoney(1000000);
            }
            if (Input.GetKeyDown(KeyCode.F3))
            {
                CarBanPolicyMod.ToggleBuildingAnarchy();
            }
            if (Input.GetKeyDown(KeyCode.F4))
            {
                CarBanPolicyMod.AddMoney(10000000);
            }
            CarBanPolicyMod.TickHotSettingCache();
            CarBanPolicyMod.TickPollutionCleanup();
            CarBanPolicyMod.TickAviationDiagnostics();
            CarBanPolicyMod.TickCargoDiagnostics();
            if (CarBanPolicyMod.s_householdsDirty && Singleton<SimulationManager>.exists)
            {
                CarBanPolicyMod.s_householdsDirty = false;
                Singleton<SimulationManager>.instance.AddAction(CarBanPolicyMod.RebuildResidentialUnits);
            }
            if (CarBanPolicyMod.s_unlockPending)
            {
                CarBanPolicyMod.s_unlockPending = false;
                CarBanPolicyMod.DoUnlockAllNow();
            }
            if (!Singleton<SimulationManager>.exists || Singleton<SimulationManager>.instance.SimulationPaused)
            {
                return;
            }
            s_counter++;
            if (s_counter < 300)
            {
                return;
            }
            s_counter = 0;

            // 释放建筑和修改模拟缓冲必须在模拟线程执行；这里只排队，不在 Unity 主线程直接操作。
            Singleton<SimulationManager>.instance.AddAction(CarBanPolicyMod.MaintenanceSweep);
        }
    }

    public class CarBanPolicyLoading : LoadingExtensionBase
    {
        public override void OnLevelLoaded(LoadMode mode)
        {
            CarBanPolicyMod.TryPatch();
            CarBanPolicyMod.ReapplyAll();
            CarBanPolicyMod.RequestExistingVehicleCapacityRefresh();
            CarBanPolicyMod.s_householdsDirty = CarBanPolicyMod.ResidentialEnabled != null && CarBanPolicyMod.ResidentialEnabled.value;
            if (CarBanPolicyMod.UnlockEverything != null && CarBanPolicyMod.UnlockEverything.value)
            {
                CarBanPolicyMod.DoUnlockAll();
            }

            if (CarBanPolicyMod.Ticker == null)
            {
                GameObject go = new GameObject("CarBanPolicyTicker");
                CarBanPolicyMod.Ticker = go.AddComponent<CarBanPolicyTicker>();
                UnityEngine.Object.DontDestroyOnLoad(go);
            }
        }

        public override void OnLevelUnloading()
        {
            CarBanPolicyMod.RestoreAll();
            CarBanPolicyMod.ClearVehicleRuntimeCaches();
            if (CarBanPolicyMod.Ticker != null)
            {
                UnityEngine.Object.Destroy(CarBanPolicyMod.Ticker.gameObject);
                CarBanPolicyMod.Ticker = null;
            }
        }
    }
}