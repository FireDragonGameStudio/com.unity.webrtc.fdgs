# High resolutions

Video tracks are not limited to a fixed resolution. Whether a size can be streamed depends on the codec that is negotiated and on the hardware. This page explains the limits, the bitrate and how to keep the resolution, for example for 4K, cubemap or 360° video.

## Size limits

[`WebRTC.enableLimitTextureSize`](../api/Unity.WebRTC.WebRTC.html#Unity_WebRTC_WebRTC_enableLimitTextureSize) (enabled by default) only rejects textures larger than [`SystemInfo.maxTextureSize`](https://docs.unity3d.com/ScriptReference/SystemInfo-maxTextureSize.html) and smaller than the minimum sizes some encoders and devices need. The encoder checks every other limit when it is initialized. If it cannot encode the size, it logs why, and WebRTC switches to the next codec that was negotiated with the remote peer.

| Codec | Encoder | Maximum size |
| ----- | ------- | ------------ |
| H.264 | NVIDIA hardware encoder (Windows, Linux) | H.264 level 5.2: 36,864 macroblocks of 16x16 pixels per frame, e.g. 3840x2160 or 4096x2304, and at most 4096 pixels per side. |
| H.264 | VideoToolbox (macOS, iOS), MediaCodec (Android) | H.264 level 5.2 as above; the hardware of the device may support less. |
| VP8 | Software (libvpx) | 16383 pixels per side. Encoding above 1080p needs a fast CPU. |
| VP9 | Software (libvpx) | 65535 pixels per side. Encoding above 1080p needs a fast CPU. |
| AV1 | NVIDIA hardware encoder (Windows, Linux), GeForce RTX 40 series (Ada Lovelace) and newer | 8192x8192. |
| AV1 | Software (libaom) | 65535 pixels per side. The most CPU intensive of the codecs. |

The receiver needs a decoder for the size, too. The NVIDIA hardware decoder handles H.264 up to 4096x4096; the software decoders for VP8, VP9 and AV1 (dav1d) have no practical limit, but decoding 8K in software needs a fast CPU. Browsers decode H.264 up to level 5.2. Chrome, Edge and Firefox decode AV1; Safari only on devices with an AV1 hardware decoder (Apple M3, A17 Pro and newer).

## Above 4096 pixels per side

For 360° or cubemap video above H.264's limits, use AV1. When the GPU can encode AV1 in hardware, the package encodes AV1 with NVENC automatically, and [`RTCRtpSender.GetCapabilities`](../api/Unity.WebRTC.RTCRtpSender.html#Unity_WebRTC_RTCRtpSender_GetCapabilities_Unity_WebRTC_TrackKind_) lists an AV1 codec whose `sdpFmtpLine` contains `implementation_name=NvCodec`. Put AV1 first with [`RTCRtpTransceiver.SetCodecPreferences`](../api/Unity.WebRTC.RTCRtpTransceiver.html#Unity_WebRTC_RTCRtpTransceiver_SetCodecPreferences_Unity_WebRTC_RTCRtpCodecCapability___):

```CSharp
var codecs = RTCRtpSender.GetCapabilities(TrackKind.Video).codecs;
bool hardwareAV1 = codecs.Any(c => c.mimeType == "video/AV1" &&
    c.sdpFmtpLine != null && c.sdpFmtpLine.Contains("implementation_name=NvCodec"));
if (hardwareAV1)
{
    // AV1 first; the other codecs stay available for receivers without AV1.
    var av1 = codecs.Where(c => c.mimeType == "video/AV1");
    transceiver.SetCodecPreferences(av1.Concat(codecs.Except(av1)).ToArray());
}
```

To try it, import the package samples and add the `HighResolutionLoopback` component (sample folder `HighResolution`) to a GameObject in an empty scene. It streams a 360° test scene between two local peer connections and shows the codec, encoder, resolution, frame rate and bitrate. Press **Start** to begin.

![The HighResolution sample streaming 7680x3840 with the NVIDIA AV1 encoder](images/sample_highresolution.png)

Without a hardware AV1 encoder, VP9 or AV1 in software can encode these sizes, but rarely in real time.

## Bitrate

A video encoding without [`maxBitrate`](../api/Unity.WebRTC.RTCRtpEncodingParameters.html#Unity_WebRTC_RTCRtpEncodingParameters_maxBitrate) gets a default based on the track size: 0.07 bits per pixel and frame at the encoding's `maxFramerate` (60 if not set), at most 100 Mbps. For example:

| Size | 30 fps | 60 fps |
| ---- | ------ | ------ |
| 1920x1080 | 4.4 Mbps | 8.7 Mbps |
| 3840x2160 | 17.4 Mbps | 34.8 Mbps |
| 4096x2048 | 17.6 Mbps | 35.2 Mbps |

Small tracks keep WebRTC's own default (at most 2.5 Mbps). The default is a maximum: the actual bitrate follows the bandwidth WebRTC measures between the peers. To use another maximum, set `maxBitrate` yourself; the package never replaces a bitrate set by the application.

```CSharp
var parameters = sender.GetParameters();
foreach (var encoding in parameters.encodings)
{
    encoding.maxBitrate = 40_000_000; // 40 Mbps
    encoding.maxFramerate = 30;
}
sender.SetParameters(parameters);
```

## Keeping the resolution

When the CPU or the network cannot keep up, WebRTC lowers the resolution of a video track by default. For cubemaps and 360° video, a lower frame rate is usually better than a lower resolution. Set [`RTCRtpSendParameters.degradationPreference`](../api/Unity.WebRTC.RTCRtpSendParameters.html#Unity_WebRTC_RTCRtpSendParameters_degradationPreference) to `MaintainResolution`:

```CSharp
var parameters = sender.GetParameters();
parameters.degradationPreference = RTCDegradationPreference.MaintainResolution;
sender.SetParameters(parameters);
```

`MaintainResolution` also keeps WebRTC from starting with a downscaled stream while the bandwidth estimate ramps up after connecting.

## Streaming without window focus

A player built with **Run In Background** off (the default in **Player Settings > Resolution and Presentation**) pauses while its window does not have focus. This happens when another window is clicked, the window is minimized, or the player is started from a script and its window never gets focus. A paused player renders no frames, so video tracks send nothing, and the stream stops until the window gets focus again. The process keeps running and responds, so this can look like a hang. It does not depend on the graphics API or the resolution.

For a player that streams, for example a spectator server or an automated test, enable **Run In Background** or set it from a script:

```CSharp
Application.runInBackground = true;
```

The `HighResolutionLoopback` sample sets it when it starts.

High resolutions also keep the GPU busy: rendering the source, copying every frame, and encoding 8K at 30 fps load it continuously, and the receiver decodes in software. On notebooks, cap the frame rate (`maxFramerate`, [`Application.targetFrameRate`](https://docs.unity3d.com/ScriptReference/Application-targetFrameRate.html)) for long test runs.

## Layouts for 360° and cubemap video

Pick a layout that fits the limits of the codec you need. For H.264, which every browser can decode, the frame must stay within 36,864 macroblocks and 4096 pixels per side:

| Layout | Example size | Fits H.264 level 5.2 |
| ------ | ------------ | -------------------- |
| Equirectangular, 2:1 | 4096x2048 | Yes |
| Equirectangular stereo, top-bottom 1:1 | 2880x2880 | Yes |
| Equirectangular stereo, top-bottom 1:1 | 4096x4096 | No, use AV1 |
| Cubemap, 3x2 faces of 1216x1216 | 3648x2432 | Yes |
| Cubemap, 3x2 faces of 1280x1280 | 3840x2560 | No (38,400 macroblocks) |
| Equirectangular, 2:1 | 5760x2880 or 7680x3840 | No, use AV1 |
