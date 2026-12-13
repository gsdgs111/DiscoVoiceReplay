using System;
using PixelCrushers.DialogueSystem;
using UnityEngine;
using VOTool;

namespace DiscoVoiceReplay;

internal static class VoiceReplayer
{
    private const float DebounceSeconds = 0.22f;

    internal static DialogueEntry CurrentEntry { get; private set; }
    internal static string CurrentSpeaker { get; private set; } = "";
    internal static bool IsReplaying { get; private set; }

    private static VoiceOverClipsPlayer _player;
    private static AudioClip _savedClip;
    private static float _savedStartTime;
    private static float _savedStopTime;
    private static float _lastReplayRealtime = -10f;

    internal static bool HasReplayableVoice => CurrentEntry != null || _savedClip != null;

    internal static void OnConversationStart()
    {
        ClearTarget();
    }

    internal static void OnConversationEnd()
    {
        ClearTarget();
    }

    internal static void ClearTarget()
    {
        CurrentEntry = null;
        CurrentSpeaker = "";
        _savedClip = null;
        _savedStartTime = 0f;
        _savedStopTime = 0f;
        IsReplaying = false;
    }

    internal static void OnNewNonPlayerLine(DialogueEntry entry, string speaker)
    {
        if (entry == null) return;

        // If PlayVoiceClip already fired for this exact entry before OnConversationLine, keep it.
        if (CurrentEntry != null && CurrentEntry.conversationID == entry.conversationID && CurrentEntry.id == entry.id)
        {
            if (!string.IsNullOrEmpty(speaker)) CurrentSpeaker = speaker;
            return;
        }

        // Check if this new line has a voice clip; if not, dim the replay button so stale audio isn't replayed.
        bool hasVo = false;
        try
        {
            hasVo = VoiceOverClipsPlayer.HaveVoiceClip(entry);
        }
        catch { /* best effort */ }

        if (!hasVo)
        {
            Plugin.DebugInfo($"LINE_NO_VOICE speaker=\"{speaker}\" entry={VoiceHooks.FormatEntry(entry)}");
            ClearTarget();
            CurrentSpeaker = speaker ?? "";
        }
        else
        {
            CurrentSpeaker = speaker ?? "";
        }
    }

    internal static void OnVoiceClipRequested(VoiceOverClipsPlayer player, DialogueEntry entry)
    {
        _player = player;
        CurrentEntry = entry;

        try
        {
            var db = DialogueBridgePixelCrushers.DialogueSystem?.masterDatabase;
            var actor = db?.GetActor(entry.ActorID);
            string actorName = actor?.LookupValue("Name");
            if (!string.IsNullOrEmpty(actorName))
                CurrentSpeaker = actorName;
        }
        catch { /* fallback to existing speaker name */ }
    }

    internal static void OnVoiceAudioStarted(VoiceOverClipsPlayer player)
    {
        if (player == null) return;
        _player = player;

        var src = player.audioSource;
        var clip = src != null ? src.clip : null;
        _savedClip = clip;
        _savedStartTime = player.startTime;
        _savedStopTime = player.stopTime;

        if (CurrentEntry == null && VoiceOverClipsPlayer.lastEntry != null)
            CurrentEntry = VoiceOverClipsPlayer.lastEntry;

        string clipInfo = clip != null
            ? $"\"{clip.name}\" len={clip.length:F2}s state={clip.loadState}"
            : "<null>";
        Plugin.DebugInfo($"VOICE_CAPTURED speaker=\"{CurrentSpeaker}\" entry={VoiceHooks.FormatEntry(CurrentEntry)} clip={clipInfo} start={_savedStartTime:F2} stop={_savedStopTime:F2}");
    }

    internal static void ReplayCurrentVoice(string trigger)
    {
        if (!Plugin.Enabled.Value) return;

        float now = Time.realtimeSinceStartup;
        if (now - _lastReplayRealtime < DebounceSeconds)
        {
            Plugin.DebugInfo($"REPLAY_DEBOUNCED trigger={trigger}");
            return;
        }

        bool convActive = false;
        try { convActive = DialogueManager.isConversationActive; } catch { }
        if (!convActive)
        {
            Plugin.DebugInfo($"REPLAY_IGNORED_NO_CONV trigger={trigger}");
            return;
        }

        if (!HasReplayableVoice)
        {
            Plugin.DebugInfo($"REPLAY_IGNORED_NO_VOICE trigger={trigger}");
            return;
        }

        _lastReplayRealtime = now;

        try
        {
            var player = _player != null ? _player : VoiceOverClipsPlayer.Singleton;
            if (player == null)
            {
                Plugin.LogSource.LogWarning("[VoiceReplay] REPLAY_FAIL: VoiceOverClipsPlayer.Singleton is null");
                return;
            }

            var src = player.audioSource;
            bool wasPlaying = src != null && src.isPlaying;
            bool srcClipAlive = src != null && src.clip != null;
            string srcClipState = srcClipAlive ? src.clip.loadState.ToString() : "None";
            bool dscPlaying = false;
            try
            {
                var dsc = DialogSoundController.Singleton;
                dscPlaying = dsc != null && dsc.voiceOverAudioSource != null && dsc.voiceOverAudioSource.isPlaying;
            }
            catch { }

            int oneTimeListeners = 0;
            try
            {
                if (VoiceOverClipsPlayer.OneTimeAfterVOPlayed != null)
                    oneTimeListeners = VoiceOverClipsPlayer.OneTimeAfterVOPlayed.GetPersistentEventCount();
            }
            catch { }

            Plugin.DebugInfo($"REPLAY_TRIGGERED trigger={trigger} speaker=\"{CurrentSpeaker}\" entry={VoiceHooks.FormatEntry(CurrentEntry)} wasPlaying={wasPlaying} srcClipAlive={srcClipAlive}({srcClipState}) dscPlaying={dscPlaying} oneTimeListeners={oneTimeListeners}");

            // Stop any currently playing voice and its StopTime coroutine cleanly first.
            VoiceOverClipsPlayer.StopVoiceClipIfOneIsAlreadyPlaying();

            // Primary path: invoke game's native PlayVoiceClip(CurrentEntry) so Addressables reload & StopTime lifecycle work seamlessly.
            if (CurrentEntry != null)
            {
                IsReplaying = true;
                bool started;
                try
                {
                    started = VoiceOverClipsPlayer.PlayVoiceClip(CurrentEntry);
                }
                finally
                {
                    IsReplaying = false;
                }

                if (started)
                {
                    ReplayButtonUI.PulseFeedback();
                    Plugin.DebugInfo($"REPLAY_OK path=PlayVoiceClip entry={VoiceHooks.FormatEntry(CurrentEntry)}");
                    return;
                }
                Plugin.DebugInfo("REPLAY_FALLBACK PlayVoiceClip returned false, trying direct AudioSource replay");
            }

            // Fallback path: directly replay the cached AudioClip from the beginning on the voice AudioSource.
            if (src != null && _savedClip != null && _savedClip.loadState == AudioDataLoadState.Loaded)
            {
                src.Stop();
                src.clip = _savedClip;
                src.time = 0f;
                src.Play();
                ReplayButtonUI.PulseFeedback();
                Plugin.DebugInfo($"REPLAY_OK path=DirectAudioSource clip=\"{_savedClip.name}\" len={_savedClip.length:F2}s");
            }
            else
            {
                Plugin.LogSource.LogWarning("[VoiceReplay] REPLAY_FAIL: Neither PlayVoiceClip nor direct AudioSource replay succeeded.");
            }
        }
        catch (Exception ex)
        {
            IsReplaying = false;
            Plugin.LogSource.LogError($"[VoiceReplay] REPLAY_ERROR: {ex}");
        }
    }
}
