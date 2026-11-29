#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;
using Salinlahi.Core;

namespace Salinlahi.EditorTools
{
    /// Records the full afternoon QA walk to an MP4 (1920x1080, 30 fps constant, with game audio)
    /// using Unity Recorder. Editor-only; output goes to <project>/QA/video, outside Assets.
    public static class SalinlahiRecord
    {
        static RecorderController _rc;
        public static string LastFile;

        [MenuItem("Salinlahi/QA/Record Full Afternoon (play mode)")]
        public static void RecordFull()
        {
            if (!Application.isPlaying || !GameFlow.I) { Debug.LogWarning("[Record] enter play mode first"); return; }
            Directory.CreateDirectory("QA/video");
            var cs = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            var m = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            m.name = "Salinlahi Playthrough";
            m.Enabled = true;
            m.EncoderSettings = new CoreEncoderSettings
            {
                Codec = CoreEncoderSettings.OutputCodec.MP4,
                EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High
            };
            m.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1920, OutputHeight = 1080 };
            m.AudioInputSettings.PreserveAudio = true;
            LastFile = Path.GetFullPath("QA/video/Salinlahi_playthrough_v0.9.1");
            m.OutputFile = LastFile;
            cs.AddRecorderSettings(m);
            cs.SetRecordModeToManual();
            cs.FrameRatePlayback = FrameRatePlayback.Constant;
            cs.FrameRate = 30f;
            cs.CapFrameRate = true;
            _rc = new RecorderController(cs);
            _rc.PrepareRecording();
            _rc.StartRecording();
            SalinlahiQA.Recording = true;
            SalinlahiQA.RunFull();
            GameFlow.I.StartCoroutine(StopWhenDone());
            Debug.Log("[Record] recording to " + LastFile + ".mp4");
        }

        static IEnumerator StopWhenDone()
        {
            yield return null;
            while (SalinlahiQA.Running) yield return null;
            yield return new WaitForSeconds(2f);
            Stop();
        }

        public static void Stop()
        {
            if (_rc != null && _rc.IsRecording()) _rc.StopRecording();
            _rc = null;
            SalinlahiQA.Recording = false;
            Debug.Log("[Record] stopped: " + LastFile + ".mp4");
        }
    }
}
#endif
