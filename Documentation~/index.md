# WebRTC for Unity

`com.fdgs.webrtc` lets you use [WebRTC](https://webrtc.org) in Unity: stream video, audio and data between Unity applications, browsers and other WebRTC clients, peer to peer and with low latency.

It is a maintained fork of Unity's `com.unity.webrtc` package, which Unity no longer develops. The C# API is the same (`Unity.WebRTC` namespace), and the package is built on a current version of Google's libwebrtc (M156).

![An 8K 360° video streamed with AV1 between two peers in the HighResolution sample](images/sample_highresolution.png)

## What you can do with it

- **Stream video** from any `Camera` or `RenderTexture`, and show received video in a texture: [Video streaming](videostreaming.md).
- **Stream up to 8K** with hardware encoding, for example 360° or cubemap video: [High resolutions](highresolution.md).
- **Stream audio** from an `AudioSource`, the `AudioListener` or the microphone, and play received audio: [Audio streaming](audiostreaming.md).
- **Send text and binary messages** with low latency: [DataChannel](datachannel.md).
- **Monitor the connection**: bitrate, frame rate, codec, packet loss: [Statistics](statistics.md).

## Where to start

1. Check the [requirements](requirements.md) for your Unity version and platform.
2. [Install the package](install.md).
3. Follow the [getting started tutorial](tutorial.md): two peers in one scene, sending messages and video.
4. Learn how to connect peers on different devices: [Signaling](signaling.md).
5. Try the [samples](sample.md), or check [Troubleshooting](troubleshooting.md) if something does not work.

## How a WebRTC connection works, in short

- An `RTCPeerConnection` is one end of a connection. Each side of a call has one.
- You add **tracks** (video, audio) and **data channels** to it.
- The two peers exchange an **offer** and an **answer** (descriptions of what they send and receive) and **ICE candidates** (network addresses). Sending these messages between the peers is called **signaling**, and it is up to you: WebRTC does not define how.
- When both sides have each other's description and candidates, WebRTC connects them directly, or through a TURN server when a direct connection is not possible.
