#if UNITY_EDITOR
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;

// Trailer (só Editor, nunca entra em build): grava a Game view em MP4 H.264 1920x1080 a 60 fps com o som do
// jogo, usando o Unity Recorder. Frame rate travado: o vídeo sai liso mesmo se o PC engasgar (o jogo anda em
// passos fixos de 1/60 s enquanto grava). A câmera Pixel Perfect renderiza 640x360 → 1080p é 3x exato, sem borrão.
public static class TrailerCapture
{
    private static RecorderController controller;

    public static bool IsRecording => controller != null && controller.IsRecording();

    // outputPathNoExt: caminho sem extensão (o Recorder põe .mp4).
    public static void Start(string outputPathNoExt, int width = 1920, int height = 1080, float fps = 60f)
    {
        Stop();
        var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
        movie.name = "Trailer Clip";
        movie.Enabled = true;
        movie.EncoderSettings = new CoreEncoderSettings
        {
            Codec = CoreEncoderSettings.OutputCodec.MP4,
            // Custom a 60 Mb/s, perfil High: o "High" pronto sai a ~8 Mb/s e borra as cenas cheias (horda + efeitos).
            // Estas gravações são o material bruto; o trailer final é recodificado pelo FFmpeg.
            EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.Custom,
            TargetBitRate = 60f,
            EncodingProfile = CoreEncoderSettings.H264EncodingProfile.High,
            GopSize = 30,
        };
        movie.CaptureAudio = true;
        movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = width, OutputHeight = height };
        movie.OutputFile = outputPathNoExt;

        var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
        settings.AddRecorderSettings(movie);
        settings.SetRecordModeToManual();
        settings.FrameRatePlayback = FrameRatePlayback.Constant;
        settings.FrameRate = fps;
        settings.CapFrameRate = true;

        controller = new RecorderController(settings);
        controller.PrepareRecording();
        controller.StartRecording();
    }

    public static void Stop()
    {
        if (controller == null) return;
        if (controller.IsRecording()) controller.StopRecording();
        controller = null;
    }
}
#endif
