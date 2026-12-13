using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;

namespace DiscoVoiceReplay;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInProcess("disco.exe")]
public sealed class Plugin : BasePlugin
{
    public const string PluginGuid = "com.discovoicereplay";
    public const string PluginName = "DiscoVoiceReplay";
    public const string PluginVersion = "1.0.0";

    internal static ManualLogSource LogSource;

    internal static ConfigEntry<bool> Enabled;
    internal static ConfigEntry<bool> DebugLog;
    internal static ConfigEntry<bool> EnableHotkey;
    internal static ConfigEntry<KeyCode> HotkeyKey;
    internal static ConfigEntry<bool> HotkeyRequireAlt;
    internal static ConfigEntry<float> ButtonOffsetX;
    internal static ConfigEntry<float> ButtonOffsetY;
    internal static ConfigEntry<float> ButtonSize;

    internal static bool IsCompatible { get; private set; }

    public override void Load()
    {
        LogSource = Log;

        Enabled = Config.Bind("General", "Enabled", true,
            "Enable the dialogue voice replay button and hotkey.");
        DebugLog = Config.Bind("Debug", "DebugLog", false,
            "Write detailed [VoiceReplay] diagnostic logs to BepInEx/LogOutput.log (useful for bug reports).");
        EnableHotkey = Config.Bind("Hotkeys", "EnableHotkey", true,
            "Allow replaying the current voice line via keyboard shortcut.");
        HotkeyKey = Config.Bind("Hotkeys", "Key", KeyCode.R,
            "Unity KeyCode name for replay shortcut during dialogue (default: R).");
        HotkeyRequireAlt = Config.Bind("Hotkeys", "RequireAlt", false,
            "Require holding Alt with the replay key (false = press R directly in dialogue; true = Alt+R).");
        ButtonOffsetX = Config.Bind("UI", "OffsetX", -68f,
            "Horizontal offset of the replay button from the top-right corner of the dialogue filmstrip.");
        ButtonOffsetY = Config.Bind("UI", "OffsetY", -22f,
            "Vertical offset of the replay button from the top-right corner of the dialogue filmstrip.");
        ButtonSize = Config.Bind("UI", "ButtonSize", 36f,
            "Width and height of the circular replay icon button in UI pixels.");

        IsCompatible = CheckCompat(out string problem);
        if (!IsCompatible)
        {
            LogSource.LogWarning($"[VoiceReplay] COMPAT_FAILED: {problem}. Mod disabled safely.");
            return;
        }

        try
        {
            var harmony = new Harmony(PluginGuid);
            harmony.PatchAll(typeof(VoiceHooks));
            AddComponent<ReplayRuntimeBehaviour>();
            LogSource.LogInfo($"[VoiceReplay] PLUGIN_LOADED v{PluginVersion} | DebugLog={DebugLog.Value} | Hotkey={(EnableHotkey.Value ? (HotkeyRequireAlt.Value ? "Alt+" : "") + HotkeyKey.Value : "Off")}");
        }
        catch (Exception ex)
        {
            IsCompatible = false;
            LogSource.LogError($"[VoiceReplay] PATCH_ERROR: {ex}");
        }
    }

    internal static void DebugInfo(string msg)
    {
        if (DebugLog != null && DebugLog.Value)
            LogSource.LogInfo($"[VoiceReplay] {msg}");
    }

    private static bool CheckCompat(out string problem)
    {
        try
        {
            var asm = Assembly.Load("Assembly-CSharp");
            var voType = asm.GetType("VOTool.VoiceOverClipsPlayer");
            var convType = asm.GetType("Sunshine.ConversationLogger");
            if (voType == null) { problem = "VOTool.VoiceOverClipsPlayer missing"; return false; }
            if (convType == null) { problem = "Sunshine.ConversationLogger missing"; return false; }
            if (AccessTools.Method(voType, "PlayVoiceClip") == null) { problem = "PlayVoiceClip missing"; return false; }
            if (AccessTools.Method(voType, "PlayAudioClipDelegate") == null) { problem = "PlayAudioClipDelegate missing"; return false; }
            if (AccessTools.Method(voType, "StopVoiceClipIfOneIsAlreadyPlaying") == null) { problem = "StopVoiceClipIfOneIsAlreadyPlaying missing"; return false; }
            problem = null;
            return true;
        }
        catch (Exception ex)
        {
            problem = ex.Message;
            return false;
        }
    }
}

public sealed class ReplayRuntimeBehaviour : MonoBehaviour
{
    public ReplayRuntimeBehaviour(IntPtr ptr) : base(ptr) { }

    private void Update()
    {
        if (!Plugin.IsCompatible || !Plugin.Enabled.Value) return;

        try
        {
            ReplayButtonUI.TickVisuals();
            ReplayButtonUI.CheckPointerClickFallback();
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogWarning($"[VoiceReplay] UI_TICK_ERROR: {ex.Message}");
        }

        if (!Plugin.EnableHotkey.Value) return;

        try
        {
            if (Input.GetKeyDown(Plugin.HotkeyKey.Value))
            {
                bool altHeld = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
                if ((!Plugin.HotkeyRequireAlt.Value || altHeld) && ReplayButtonUI.IsVisibleInHierarchy)
                {
                    VoiceReplayer.ReplayCurrentVoice("hotkey");
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogWarning($"[VoiceReplay] HOTKEY_ERROR: {ex.Message}");
        }
    }
}
