# Troubleshooting

## The Editor crashes or WebRTC does not work after an update

The native plugin is loaded once per Editor session. After you install, update or remove the package, **restart the Unity Editor**. This is especially important with Vulkan.

## "Unsupported graphics device" or no video on Windows or macOS

Video needs a supported graphics API (see [Requirements](requirements.md)):

- Windows: Direct3D 11, Direct3D 12 or Vulkan. OpenGL is not supported.
- macOS and iOS: Metal. OpenGL is not supported.
- Linux: OpenGL Core or Vulkan.

Change the graphics API in **Project Settings > Player > Other Settings > Graphics APIs**.

When Unity runs without graphics (`-nographics`, dedicated server builds), data channels and audio work, but video tracks cannot be created.

## The peers do not connect

Watch the connection state:

```csharp
peerConnection.OnIceConnectionChange = state => Debug.Log($"ICE: {state}");
peerConnection.OnConnectionStateChange = state => Debug.Log($"Connection: {state}");
```

- **Stays at `New`**: the offer, answer or candidates did not arrive. Check your [signaling](signaling.md): both descriptions must be set on both peers, and every candidate must reach the other peer.
- **`Checking`, then `Failed`**: the peers cannot reach each other. Add a STUN server, and for strict firewalls or mobile networks a TURN server (see [STUN and TURN servers](signaling.md#stun-and-turn-servers)).
- **`AddIceCandidate` returns `false`**: the candidate arrived before the remote description. Keep it and add it again after `SetRemoteDescription`.

The **TrickleIce** [sample](sample.md) shows which candidates a peer finds with your STUN and TURN settings.

## No video on the receiving side

- Run `StartCoroutine(WebRTC.Update())` on **both** peers.
- Add the tracks before you create the offer, or create a new offer after adding them.
- Subscribe to `OnVideoReceived` of the received `VideoStreamTrack`; the texture is created when the first frame arrives.
- A camera passed to `CaptureStreamTrack` renders into the track and no longer to the screen. Use a separate camera.

## A player stops streaming and seems to hang

- A player built with **Run In Background** off pauses while its window does not have focus, for example after another window is clicked or when it was started from a script. It renders no frames, so its video tracks send nothing until the window gets focus again. Enable **Run In Background** in **Player Settings > Resolution and Presentation** or set `Application.runInBackground = true` (see [High resolutions](highresolution.md#streaming-without-window-focus)).

## The video is blurry, slow or uses a lot of CPU

- Open **Window > Analysis > WebRTC Stats** and look at the `OutboundRtp` entry of the track: `encoderImplementation` shows the encoder, `qualityLimitationReason` shows whether the CPU (`cpu`) or the network (`bandwidth`) limits the quality.
- Use a hardware codec: H.264 on all platforms, or AV1 on NVIDIA RTX 40 series and newer. Put it first with `SetCodecPreferences` (see [Video streaming](videostreaming.md#codecs)).
- Raise `maxBitrate` if the network allows it (see [Video streaming](videostreaming.md#bitrate-frame-rate-and-resolution)).

## The NVIDIA encoder is not used

- Update the NVIDIA driver (see [Requirements](requirements.md#video-codecs)).
- Consumer GeForce GPUs can only run a few encoder sessions at the same time, shared with other applications such as OBS or the Editor of another project. Each video track needs one; close other applications that encode video.
- H.264 is limited to 4096 pixels per side. For larger sizes, use AV1; see [High resolutions](highresolution.md).

## Get more information

Turn on the logs of the native WebRTC library. They appear in the Console and in the player log:

```csharp
WebRTC.ConfigureNativeLogging(true, NativeLoggingSeverity.Info);
```

Use `NativeLoggingSeverity.Verbose` for everything, and `ConfigureNativeLogging(false, NativeLoggingSeverity.None)` to turn it off again.

If you found a bug, please [open an issue](https://github.com/FireDragonGameStudio/com.unity.webrtc.fdgs/issues) with the Unity version, platform, graphics API, the log and, if possible, a small project that shows the problem.
