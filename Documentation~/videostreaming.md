# Video streaming

You can send the image of any `Camera` or `RenderTexture` and show received video in a texture.

> [!NOTE]
> The **PeerConnection**, **VideoReceive** and **ReplaceTrack** [samples](sample.md) show video streaming. For 4K and more, see [High resolutions](highresolution.md).

## Run WebRTC.Update

Whenever you send video, start the [`WebRTC.Update`](../api/Unity.WebRTC.WebRTC.html#Unity_WebRTC_WebRTC_Update) coroutine once. It hands the textures of all video tracks to the encoders every frame:

```csharp
void Start()
{
    StartCoroutine(WebRTC.Update());
}
```

## Send video

Create a [`VideoStreamTrack`](../api/Unity.WebRTC.VideoStreamTrack.html) and add it to the peer connection.

From a camera (the camera then renders into the track's texture instead of the screen):

```csharp
var track = streamCamera.CaptureStreamTrack(1280, 720);
var sender = peerConnection.AddTrack(track);
```

From a `RenderTexture` you render yourself (use a format the platform supports):

```csharp
var format = WebRTC.GetSupportedRenderTextureFormat(SystemInfo.graphicsDeviceType);
var renderTexture = new RenderTexture(1920, 1080, 0, format);
renderTexture.Create();
var track = new VideoStreamTrack(renderTexture);
var sender = peerConnection.AddTrack(track);
```

Add tracks before you create the offer. To send more than one video, add more tracks.

To stop sending, remove the track and dispose it:

```csharp
peerConnection.RemoveTrack(sender);
track.Dispose();
```

To switch to another camera without a new negotiation, use `sender.ReplaceTrack(otherTrack)` (see the **ReplaceTrack** sample).

## Receive video

Received video arrives in [`OnTrack`](../api/Unity.WebRTC.RTCPeerConnection.html#Unity_WebRTC_RTCPeerConnection_OnTrack). [`OnVideoReceived`](../api/Unity.WebRTC.VideoStreamTrack.html#Unity_WebRTC_VideoStreamTrack_OnVideoReceived) gives you the texture when the first frame has arrived, and again whenever the size changes.

This component shows received video on a `RawImage`:

```csharp
using Unity.WebRTC;
using UnityEngine;
using UnityEngine.UI;

public class ShowReceivedVideo : MonoBehaviour
{
    [SerializeField] RawImage display;

    public void Listen(RTCPeerConnection peerConnection)
    {
        peerConnection.OnTrack = e =>
        {
            if (e.Track is VideoStreamTrack track)
                track.OnVideoReceived += texture => display.texture = texture;
        };
    }
}
```

The receiving side also needs `WebRTC.Update` running. To receive without sending, add a receive-only transceiver before the offer is created:

```csharp
peerConnection.AddTransceiver(TrackKind.Video, new RTCRtpTransceiverInit
{
    direction = RTCRtpTransceiverDirection.RecvOnly,
});
```

## Bitrate, frame rate and resolution

Change the encoding of a track at any time with [`GetParameters`](../api/Unity.WebRTC.RTCRtpSender.html#Unity_WebRTC_RTCRtpSender_GetParameters) and [`SetParameters`](../api/Unity.WebRTC.RTCRtpSender.html#Unity_WebRTC_RTCRtpSender_SetParameters_) of its sender:

```csharp
var parameters = sender.GetParameters();
foreach (var encoding in parameters.encodings)
{
    encoding.maxBitrate = 6_000_000;      // bits per second
    encoding.maxFramerate = 30;           // frames per second
    encoding.scaleResolutionDownBy = 2.0; // half width and height
}
var error = sender.SetParameters(parameters);
if (error.errorType != RTCErrorType.None)
    Debug.LogError($"SetParameters failed: {error.message}");
```

- **`maxBitrate`**: the upper limit; the actual bitrate follows the bandwidth WebRTC measures. Without it, larger tracks get a default based on their size (about 8.7 Mbps for 1080p60, 35 Mbps for 4K60); see [High resolutions](highresolution.md#bitrate).
- **`maxFramerate`**: keep it at or below the frame rate of your application.
- **`scaleResolutionDownBy`**: `2.0` sends a quarter of the pixels.
- **`degradationPreference`** (on `parameters`, not on an encoding): what WebRTC lowers first when the CPU or the network cannot keep up, the resolution (default) or the frame rate (`RTCDegradationPreference.MaintainResolution`).

The **Bandwidth** sample lets you try these settings.

## Codecs

Both peers must support a codec to use it. WebRTC picks the first codec in the offer that both sides support.

| Codec | Encoded by | Notes |
| ----- | ---------- | ----- |
| VP8 | Software | Supported everywhere, the default. |
| VP9 | Software | Better compression than VP8, more CPU. |
| H.264 | Hardware: NVIDIA (Windows, Linux), VideoToolbox (macOS, iOS), MediaCodec (Android) | Low CPU use, supported by every browser. Up to 4096 pixels per side. |
| AV1 | Hardware: NVIDIA RTX 40 series and newer; software elsewhere | Best compression, up to 8K in hardware. |

To choose a codec, list the codecs with [`RTCRtpSender.GetCapabilities`](../api/Unity.WebRTC.RTCRtpSender.html#Unity_WebRTC_RTCRtpSender_GetCapabilities_Unity_WebRTC_TrackKind_), put the ones you want first, and pass them to [`SetCodecPreferences`](../api/Unity.WebRTC.RTCRtpTransceiver.html#Unity_WebRTC_RTCRtpTransceiver_SetCodecPreferences_Unity_WebRTC_RTCRtpCodecCapability___) of the track's transceiver before you create the offer:

```csharp
var sender = peerConnection.AddTrack(track);
var transceiver = peerConnection.GetTransceivers().First(t => t.Sender == sender);

var codecs = RTCRtpSender.GetCapabilities(TrackKind.Video).codecs;
var h264 = codecs.Where(c => c.mimeType == "video/H264");
// H.264 first, the others as fallback for receivers without H.264.
var error = transceiver.SetCodecPreferences(h264.Concat(codecs.Except(h264)).ToArray());
if (error != RTCErrorType.None)
    Debug.LogError($"SetCodecPreferences failed: {error}");
```

(This needs `using System.Linq;`.) The **ChangeCodecs** sample shows the available codecs and lets you switch between them.

If an encoder cannot encode the size of a track, for example H.264 above 4096 pixels, WebRTC switches to the next codec in the list automatically.

## Hardware encoders and decoders

| Platform | Graphics API | Hardware encoding and decoding |
| -------- | ------------ | ------------------------------ |
| Windows | Direct3D 11, Direct3D 12, Vulkan | NVIDIA: H.264, and AV1 encoding on RTX 40 series and newer |
| Linux | OpenGL Core, Vulkan | NVIDIA: H.264, and AV1 encoding on RTX 40 series and newer |
| macOS, iOS | Metal | VideoToolbox: H.264 |
| Android | Vulkan, OpenGL ES | MediaCodec: H.264 (depends on the device) |

The NVIDIA encoder needs a recent driver (see [Requirements](requirements.md#video-codecs)). Consumer GeForce GPUs can run a limited number of encoder sessions at the same time; each video track uses one.

## Check the stream

- In the Unity Editor: **Window > Analysis > WebRTC Stats** shows bitrate, frame rate and codec of every track. See [WebRTC statistics tool](webrtcstats.md).
- In Chrome: open `chrome://webrtc-internals` while a page is connected to your application.
- In code: [Statistics](statistics.md).
