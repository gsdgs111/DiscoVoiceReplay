using System;
using HarmonyLib;
using PixelCrushers.DialogueSystem;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;
using VOTool;
using ConversationLogger = Sunshine.ConversationLogger;

namespace DiscoVoiceReplay;

internal static class VoiceHooks
{
    [HarmonyPatch(typeof(ConversationLogger), nameof(ConversationLogger.OnConversationStart))]
    [HarmonyPostfix]
    private static void OnConversationStart(ConversationLogger __instance)
    {
        try
        {
            Plugin.DebugInfo($"CONVERSATION_START conv=\"{DialogueManager.lastConversationStarted}\"");
            VoiceReplayer.OnConversationStart();
            ReplayButtonUI.EnsureAttached(__instance);
            ReplayButtonUI.SetVisible(true);
            ReplayButtonUI.RefreshInteractable();
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogWarning($"[VoiceReplay] OnConversationStart error: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(ConversationLogger), nameof(ConversationLogger.OnConversationEnd))]
    [HarmonyPostfix]
    private static void OnConversationEnd()
    {
        try
        {
            Plugin.DebugInfo("CONVERSATION_END");
            VoiceReplayer.OnConversationEnd();
            ReplayButtonUI.SetVisible(false);
            ReplayButtonUI.RefreshInteractable();
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogWarning($"[VoiceReplay] OnConversationEnd error: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(ConversationLogger), nameof(ConversationLogger.ShowInterface))]
    [HarmonyPostfix]
    private static void OnShowInterface(ConversationLogger __instance)
    {
        try
        {
            ReplayButtonUI.EnsureAttached(__instance);
            ReplayButtonUI.SetVisible(true);
            ReplayButtonUI.RefreshInteractable();
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogWarning($"[VoiceReplay] ShowInterface error: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(ConversationLogger), nameof(ConversationLogger.HideInterface))]
    [HarmonyPostfix]
    private static void OnHideInterface()
    {
        try
        {
            ReplayButtonUI.SetVisible(false);
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogWarning($"[VoiceReplay] HideInterface error: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(ConversationLogger), nameof(ConversationLogger.OnConversationLine))]
    [HarmonyPostfix]
    private static void OnConversationLine(ConversationLogger __instance, Subtitle subtitle)
    {
        try
        {
            ReplayButtonUI.EnsureAttached(__instance);
            if (subtitle == null) return;

            bool isPlayer = subtitle.speakerInfo != null && subtitle.speakerInfo.isPlayer;
            string speaker = subtitle.speakerInfo?.Name ?? "";
            var entry = subtitle.dialogueEntry;

            if (isPlayer)
            {
                Plugin.DebugInfo($"LINE_SKIPPED_PLAYER speaker=\"{speaker}\" entry={FormatEntry(entry)}");
                return;
            }

            VoiceReplayer.OnNewNonPlayerLine(entry, speaker);
            ReplayButtonUI.RefreshInteractable();
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogWarning($"[VoiceReplay] OnConversationLine error: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(VoiceOverClipsPlayer), nameof(VoiceOverClipsPlayer.PlayVoiceClip))]
    [HarmonyPostfix]
    private static void OnPlayVoiceClip(DialogueEntry entry, bool __result)
    {
        try
        {
            Plugin.DebugInfo($"PLAY_VOICE_CLIP entry={FormatEntry(entry)} result={__result} isReplay={VoiceReplayer.IsReplaying}");
            if (__result && entry != null)
            {
                VoiceReplayer.OnVoiceClipRequested(VoiceOverClipsPlayer.Singleton, entry);
                ReplayButtonUI.RefreshInteractable();
            }
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogWarning($"[VoiceReplay] PlayVoiceClip hook error: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(VoiceOverClipsPlayer), nameof(VoiceOverClipsPlayer.PlayAudioClipDelegate))]
    [HarmonyPostfix]
    private static void OnPlayAudioClipDelegate(VoiceOverClipsPlayer __instance, AsyncOperationHandle<AudioClip> handle)
    {
        try
        {
            VoiceReplayer.OnVoiceAudioStarted(__instance);
            ReplayButtonUI.RefreshInteractable();
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogWarning($"[VoiceReplay] PlayAudioClipDelegate hook error: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(LogRenderer), nameof(LogRenderer.OnLanguageChanged))]
    [HarmonyPostfix]
    private static void OnLanguageChanged()
    {
        try
        {
            Plugin.DebugInfo($"LANG_SWITCHED currentEntry={FormatEntry(VoiceReplayer.CurrentEntry)} hasVoice={VoiceReplayer.HasReplayableVoice} buttonAlive={ReplayButtonUI.IsButtonAlive}");
            ReplayButtonUI.RefreshInteractable();
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogWarning($"[VoiceReplay] OnLanguageChanged hook error: {ex.Message}");
        }
    }

    internal static string FormatEntry(DialogueEntry e)
    {
        if (e == null) return "<null>";
        string title = e.Title ?? "";
        if (title.Length > 48) title = title.Substring(0, 48) + "...";
        return $"#{e.conversationID}:{e.id} \"{title.Replace("\n", " ")}\"";
    }
}
