using System.Collections;
using System.Linq;
using Unity.WebRTC;
using UnityEngine;
using UnityEngine.Rendering;

namespace Unity.WebRTC.Samples
{
    /// <summary>
    /// Streams a 360° (equirectangular) or flat test video between two local peer connections and shows the received
    /// video with live statistics. Add it to an empty GameObject in an empty scene and enter Play Mode.
    /// </summary>
    /// <remarks>
    /// The source is a small scene of moving objects around the origin, rendered to a cubemap and converted to an
    /// equirectangular texture (Source = Equirectangular360), or rendered by a normal camera (Source = Flat).
    /// See the "High resolutions" documentation page for the codec and hardware limits.
    /// </remarks>
    public class HighResolutionLoopback : MonoBehaviour
    {
        public enum Size
        {
            UHD_3840x2160,
            Equirect_4096x2048,
            Equirect_5760x2880,
            Equirect_7680x3840,
            Custom,
        }

        public enum Codec
        {
            // AV1 when the GPU encodes it in hardware, otherwise WebRTC's default order (VP8 first).
            Auto,
            AV1,
            H264,
            VP9,
            VP8,
        }

        public enum Source
        {
            Equirectangular360,
            Flat,
        }

        [Header("Video")]
        public Size size = Size.Equirect_7680x3840;
        public Vector2Int customSize = new Vector2Int(5120, 2560);
        public Source source = Source.Equirectangular360;
        public Codec codec = Codec.Auto;
        [Tooltip("Cover the objects with a noise texture, so the encoder has fine detail to encode (flat colors need very few bits).")]
        public bool detailedContent = true;

        [Header("Sender parameters")]
        [Tooltip("Keep the resolution and lower the frame rate under load instead of downscaling.")]
        public bool maintainResolution = true;
        [Tooltip("Maximum bitrate in Mbps; 0 uses the package default (0.07 bits per pixel and frame).")]
        public float maxBitrateMbps = 0;
        [Tooltip("Maximum frame rate of the encoding; 0 leaves it unset (60).")]
        public int maxFramerate = 30;

        RTCPeerConnection sendPc;
        RTCPeerConnection receivePc;
        RTCRtpSender sender;
        VideoStreamTrack sendTrack;
        Texture receivedTexture;

        RenderTexture sendTexture;
        RenderTexture cubemap;
        Camera sourceCamera;
        GameObject sourceScene;
        Transform[] spinning;

        string status = "Stopped";
        string senderStats = "";
        string receiverStats = "";
        ulong lastBytesSent;
        ulong lastQpSum;
        uint lastFramesEncoded;
        long lastStatsTimestamp;
        bool running;

        void Start()
        {
            // A player built with Run In Background off pauses while its window does not have focus, for example
            // when it was started from a script or another window was clicked: no frames are rendered, so nothing
            // is captured or encoded and the stream stops until the window gets focus again.
            Application.runInBackground = true;
            StartCoroutine(WebRTC.Update());
            CreateSourceScene();
        }

        void OnDestroy()
        {
            Stop();
            if (sourceScene != null)
                Destroy(sourceScene);
            if (cubemap != null)
                cubemap.Release();
        }

        Vector2Int ResolveSize()
        {
            switch (size)
            {
                case Size.UHD_3840x2160: return new Vector2Int(3840, 2160);
                case Size.Equirect_4096x2048: return new Vector2Int(4096, 2048);
                case Size.Equirect_5760x2880: return new Vector2Int(5760, 2880);
                case Size.Equirect_7680x3840: return new Vector2Int(7680, 3840);
                default: return customSize;
            }
        }

        // Colored, moving objects all around the origin, so that every direction of the 360° video shows something.
        void CreateSourceScene()
        {
            sourceScene = new GameObject("HighResolutionSource");
            var cameraObject = new GameObject("SourceCamera");
            cameraObject.transform.SetParent(sourceScene.transform, false);
            sourceCamera = cameraObject.AddComponent<Camera>();
            sourceCamera.enabled = false; // rendered manually
            sourceCamera.clearFlags = CameraClearFlags.SolidColor;
            sourceCamera.backgroundColor = new Color(0.1f, 0.12f, 0.16f);

            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(sourceScene.transform, false);
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50, -30, 0);

            const int count = 24;
            spinning = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                var primitive = GameObject.CreatePrimitive(i % 2 == 0 ? PrimitiveType.Cube : PrimitiveType.Sphere);
                primitive.transform.SetParent(sourceScene.transform, false);
                float angle = i * 360f / count;
                float elevation = (i % 3 - 1) * 25f;
                primitive.transform.localPosition = Quaternion.Euler(-elevation, angle, 0) * Vector3.forward * 6f;
                primitive.transform.localScale = Vector3.one * 1.2f;
                var renderer = primitive.GetComponent<Renderer>();
                // The pipeline's default material, tinted (works in the built-in pipeline, URP and HDRP).
                renderer.material.color = Color.HSVToRGB((float)i / count, 0.8f, 1f);
                if (detailedContent)
                    renderer.material.mainTexture = NoiseTexture();
                spinning[i] = primitive.transform;
            }
        }

        Texture2D noise;

        Texture2D NoiseTexture()
        {
            if (noise != null)
                return noise;
            const int noiseSize = 512;
            noise = new Texture2D(noiseSize, noiseSize, TextureFormat.RGBA32, true);
            var pixels = new Color32[noiseSize * noiseSize];
            var random = new System.Random(1);
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32((byte)random.Next(64, 256), (byte)random.Next(64, 256), (byte)random.Next(64, 256), 255);
            noise.SetPixels32(pixels);
            noise.Apply();
            return noise;
        }

        void Update()
        {
            for (int i = 0; i < spinning.Length; i++)
                spinning[i].Rotate(Vector3.up, (30f + 10f * (i % 4)) * Time.deltaTime, Space.Self);

            if (!running || sendTexture == null)
                return;

            if (source == Source.Equirectangular360)
            {
                sourceCamera.RenderToCubemap(cubemap, 63);
                cubemap.ConvertToEquirect(sendTexture, Camera.MonoOrStereoscopicEye.Mono);
            }
            else
            {
                // Equirectangular mode renders to the cubemap instead.
                sourceCamera.targetTexture = sendTexture;
                sourceCamera.transform.rotation = Quaternion.Euler(0, Time.time * 20f, 0);
                sourceCamera.Render();
            }
        }

        void StartLoopback()
        {
            Stop();
            Vector2Int resolution = ResolveSize();
            if (Mathf.Max(resolution.x, resolution.y) > SystemInfo.maxTextureSize)
            {
                status = $"{resolution.x}x{resolution.y} is larger than this GPU's maximum texture size ({SystemInfo.maxTextureSize}).";
                return;
            }

            var format = WebRTC.GetSupportedRenderTextureFormat(SystemInfo.graphicsDeviceType);
            sendTexture = new RenderTexture(resolution.x, resolution.y, 24, format);
            sendTexture.Create();
            if (source == Source.Equirectangular360)
            {
                // A cube face of a quarter of the equirectangular width keeps roughly the same detail.
                int face = Mathf.ClosestPowerOfTwo(Mathf.Max(256, resolution.x / 4));
                cubemap = new RenderTexture(face, face, 24, format) { dimension = TextureDimension.Cube };
                cubemap.Create();
            }

            sendTrack = new VideoStreamTrack(sendTexture);

            sendPc = new RTCPeerConnection();
            receivePc = new RTCPeerConnection();
            sendPc.OnIceCandidate = candidate => receivePc.AddIceCandidate(candidate);
            receivePc.OnIceCandidate = candidate => sendPc.AddIceCandidate(candidate);
            receivePc.OnTrack = e =>
            {
                if (e.Track is VideoStreamTrack track)
                    track.OnVideoReceived += texture => receivedTexture = texture;
            };

            sender = sendPc.AddTrack(sendTrack);
            ApplyCodecPreference(sendPc.GetTransceivers().First(t => t.Sender == sender));
            ApplySenderParameters();

            running = true;
            StartCoroutine(Negotiate());
            StartCoroutine(UpdateStats());
        }

        void ApplyCodecPreference(RTCRtpTransceiver transceiver)
        {
            var codecs = RTCRtpSender.GetCapabilities(TrackKind.Video).codecs;
            bool hardwareAV1 = codecs.Any(c => c.mimeType == "video/AV1" &&
                c.sdpFmtpLine != null && c.sdpFmtpLine.Contains("implementation_name=NvCodec"));

            string mimeType;
            switch (codec)
            {
                case Codec.Auto:
                    if (!hardwareAV1)
                    {
                        status = "No hardware AV1 encoder: using WebRTC's default codec order.";
                        return;
                    }
                    mimeType = "video/AV1";
                    break;
                case Codec.AV1: mimeType = "video/AV1"; break;
                case Codec.H264: mimeType = "video/H264"; break;
                case Codec.VP9: mimeType = "video/VP9"; break;
                default: mimeType = "video/VP8"; break;
            }

            // Only the chosen codec (plus RTX/RED/FEC), so that the test really uses it.
            var preferred = codecs.Where(c => c.mimeType == mimeType).ToArray();
            if (preferred.Length == 0)
            {
                status = $"{mimeType} is not supported on this device.";
                return;
            }
            var helpers = codecs.Where(c => c.mimeType == "video/rtx" || c.mimeType == "video/red" || c.mimeType == "video/ulpfec");
            var error = transceiver.SetCodecPreferences(preferred.Concat(helpers).ToArray());
            status = error == RTCErrorType.None ? $"Preferring {mimeType}" : $"SetCodecPreferences failed: {error}";
        }

        void ApplySenderParameters()
        {
            var parameters = sender.GetParameters();
            if (maintainResolution)
                parameters.degradationPreference = RTCDegradationPreference.MaintainResolution;
            foreach (var encoding in parameters.encodings)
            {
                if (maxFramerate > 0)
                    encoding.maxFramerate = (uint)maxFramerate;
                // null restores the package default for the (new) frame rate.
                encoding.maxBitrate = maxBitrateMbps > 0 ? (ulong)(maxBitrateMbps * 1_000_000) : (ulong?)null;
            }
            var result = sender.SetParameters(parameters);
            if (result.errorType != RTCErrorType.None)
                status = $"SetParameters failed: {result.errorType} {result.message}";
        }

        IEnumerator Negotiate()
        {
            var offer = sendPc.CreateOffer();
            yield return offer;
            var offerDesc = offer.Desc;
            yield return sendPc.SetLocalDescription(ref offerDesc);
            yield return receivePc.SetRemoteDescription(ref offerDesc);
            var answer = receivePc.CreateAnswer();
            yield return answer;
            var answerDesc = answer.Desc;
            yield return receivePc.SetLocalDescription(ref answerDesc);
            yield return sendPc.SetRemoteDescription(ref answerDesc);
        }

        IEnumerator UpdateStats()
        {
            while (running)
            {
                yield return new WaitForSeconds(1f);
                if (!running)
                    yield break;

                var sendOp = sender.GetStats();
                yield return sendOp;
                if (!sendOp.IsError)
                {
                    var report = sendOp.Value;
                    var outbound = report.Stats.Values.OfType<RTCOutboundRTPStreamStats>().FirstOrDefault();
                    if (outbound != null)
                    {
                        var codecStats = report.Stats.Values.OfType<RTCCodecStats>().FirstOrDefault(c => c.Id == outbound.codecId);
                        double seconds = lastStatsTimestamp > 0 ? (outbound.Timestamp - lastStatsTimestamp) / 1e6 : 0;
                        double mbps = seconds > 0 ? (outbound.bytesSent - lastBytesSent) * 8 / seconds / 1e6 : 0;
                        lastBytesSent = outbound.bytesSent;
                        uint frames = outbound.framesEncoded - lastFramesEncoded;
                        string qp = frames > 0 && outbound.qpSum > 0
                            ? $"{(double)(outbound.qpSum - lastQpSum) / frames:0.#}" : "n/a";
                        lastQpSum = outbound.qpSum;
                        lastFramesEncoded = outbound.framesEncoded;
                        lastStatsTimestamp = outbound.Timestamp;
                        senderStats =
                            $"Codec: {codecStats?.mimeType}  Encoder: {outbound.encoderImplementation}\n" +
                            $"Sent: {outbound.frameWidth}x{outbound.frameHeight}  {outbound.framesPerSecond:0.#} fps  " +
                            $"{mbps:0.0} Mbps (target {outbound.targetBitrate / 1e6:0.0} Mbps)\n" +
                            $"Frames encoded: {outbound.framesEncoded}  Avg QP: {qp}  Limited by: {outbound.qualityLimitationReason}";
                    }
                    report.Dispose();
                }

                var receiveOp = receivePc.GetStats();
                yield return receiveOp;
                if (!receiveOp.IsError)
                {
                    var report = receiveOp.Value;
                    var inbound = report.Stats.Values.OfType<RTCInboundRTPStreamStats>().FirstOrDefault(s => s.frameWidth > 0);
                    if (inbound != null)
                    {
                        receiverStats =
                            $"Received: {inbound.frameWidth}x{inbound.frameHeight}  {inbound.framesPerSecond:0.#} fps\n" +
                            $"Decoder: {inbound.decoderImplementation}  Frames decoded: {inbound.framesDecoded}  Dropped: {inbound.framesDropped}";
                    }
                    report.Dispose();
                }
            }
        }

        void Stop()
        {
            running = false;
            receivedTexture = null;
            senderStats = receiverStats = "";
            lastBytesSent = 0;
            lastQpSum = 0;
            lastFramesEncoded = 0;
            lastStatsTimestamp = 0;
            sendTrack?.Dispose();
            sendTrack = null;
            sendPc?.Close();
            sendPc?.Dispose();
            sendPc = null;
            receivePc?.Close();
            receivePc?.Dispose();
            receivePc = null;
            sender = null;
            if (sendTexture != null)
            {
                if (sourceCamera != null)
                    sourceCamera.targetTexture = null;
                sendTexture.Release();
                sendTexture = null;
            }
            if (cubemap != null)
            {
                cubemap.Release();
                cubemap = null;
            }
            status = "Stopped";
        }

        void OnGUI()
        {
            const int panelWidth = 520;
            GUILayout.BeginArea(new Rect(10, 10, panelWidth, Screen.height - 20));
            Vector2Int resolution = ResolveSize();
            GUILayout.Label($"{resolution.x}x{resolution.y}  {source}  codec: {codec}  " +
                $"{(maintainResolution ? "MaintainResolution" : "default degradation")}");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(running ? "Restart" : "Start", GUILayout.Width(120)))
                StartLoopback();
            if (running && GUILayout.Button("Stop", GUILayout.Width(120)))
                Stop();
            GUILayout.EndHorizontal();
            GUILayout.Label(status);
            GUILayout.Label(senderStats);
            GUILayout.Label(receiverStats);
            GUILayout.Label($"Graphics API: {SystemInfo.graphicsDeviceType}  GPU: {SystemInfo.graphicsDeviceName}");
            GUILayout.EndArea();

            if (receivedTexture != null)
            {
                float aspect = (float)receivedTexture.width / receivedTexture.height;
                float width = Screen.width - 20;
                float height = Mathf.Min(width / aspect, Screen.height - 200);
                width = height * aspect;
                GUI.DrawTexture(new Rect(10, Screen.height - height - 10, width, height), receivedTexture, ScaleMode.ScaleToFit);
            }
        }
    }
}
