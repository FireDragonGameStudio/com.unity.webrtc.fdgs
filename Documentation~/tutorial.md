# Getting started

In this tutorial you connect two peers in one scene. One peer sends the video of a camera, and the peers exchange a text message. Both peers run in the same application, so you do not need a server yet: the script hands the connection messages from one peer to the other directly. [Signaling](signaling.md) explains how to connect peers on different devices.

![The finished tutorial scene: the received video in the lower right corner](images/tutorial_result.png)

## 1. Set up the scene

1. Create a new scene.
2. Add a camera for the video you want to send: **GameObject > Camera**. Name it `Stream Camera`, and give it something to look at, for example **GameObject > 3D Object > Cube** in front of it.
3. Add an image to show the received video: **GameObject > UI > Raw Image**. Unity also creates a Canvas for it. Make the image bigger, for example 640 x 360.
4. Create an empty GameObject (**GameObject > Create Empty**) and name it `WebRTC`.

## 2. Add the script

Create a script named `WebRTCGettingStarted.cs` with the code below, add it to the `WebRTC` GameObject, and assign `Stream Camera` and the Raw Image in the Inspector.

```csharp
using System.Collections;
using System.Text;
using Unity.WebRTC;
using UnityEngine;
using UnityEngine.UI;

public class WebRTCGettingStarted : MonoBehaviour
{
    [SerializeField] Camera streamCamera;  // the camera whose image is sent
    [SerializeField] RawImage receivedVideo; // shows the received video

    RTCPeerConnection sender;
    RTCPeerConnection receiver;
    RTCDataChannel sendChannel;
    RTCDataChannel receiveChannel;
    VideoStreamTrack videoTrack;

    void Start()
    {
        // Needed for video: copies the camera image to the video encoder every frame.
        StartCoroutine(WebRTC.Update());

        sender = new RTCPeerConnection();
        receiver = new RTCPeerConnection();

        // Network addresses (ICE candidates) found by one peer are given to the other.
        sender.OnIceCandidate = candidate => receiver.AddIceCandidate(candidate);
        receiver.OnIceCandidate = candidate => sender.AddIceCandidate(candidate);
        sender.OnIceConnectionChange = state => Debug.Log($"Connection: {state}");

        // A data channel for text messages.
        sendChannel = sender.CreateDataChannel("chat");
        sendChannel.OnMessage = bytes => Debug.Log("Sender received: " + Encoding.UTF8.GetString(bytes));
        receiver.OnDataChannel = channel =>
        {
            receiveChannel = channel;
            receiveChannel.OnMessage = bytes => Debug.Log("Receiver received: " + Encoding.UTF8.GetString(bytes));
            receiveChannel.Send("Hello from the receiver!"); // the channel is open here
        };

        // A video track with the image of the camera.
        videoTrack = streamCamera.CaptureStreamTrack(1280, 720);
        sender.AddTrack(videoTrack);
        receiver.OnTrack = e =>
        {
            if (e.Track is VideoStreamTrack track)
                track.OnVideoReceived += texture => receivedVideo.texture = texture;
        };

        StartCoroutine(Connect());
    }

    // The offer/answer exchange: each peer describes what it sends and receives.
    IEnumerator Connect()
    {
        var offer = sender.CreateOffer();
        yield return offer;
        if (offer.IsError)
        {
            Debug.LogError(offer.Error.message);
            yield break;
        }
        var offerDesc = offer.Desc;
        yield return sender.SetLocalDescription(ref offerDesc);
        yield return receiver.SetRemoteDescription(ref offerDesc);

        var answer = receiver.CreateAnswer();
        yield return answer;
        var answerDesc = answer.Desc;
        yield return receiver.SetLocalDescription(ref answerDesc);
        yield return sender.SetRemoteDescription(ref answerDesc);
    }

    void OnDestroy()
    {
        // Dispose closes the channels and connections and frees them.
        videoTrack?.Dispose();
        sendChannel?.Dispose();
        receiveChannel?.Dispose();
        sender?.Dispose();
        receiver?.Dispose();
    }
}
```

## 3. Press Play

- The Console shows `Connection: Checking`, then `Connection: Connected`, and `Sender received: Hello from the receiver!`.
- The Raw Image shows what `Stream Camera` sees, received through WebRTC.

`CaptureStreamTrack` makes the camera render into a texture for the video, so this camera no longer renders to the screen. Use a separate camera for streaming, as in this scene.

## What the script does

1. **`WebRTC.Update()`** must run as a coroutine whenever you send video. It hands the camera's texture to the encoder every frame.
2. **Two `RTCPeerConnection`s**, one for each end of the connection.
3. **ICE candidates**: each peer finds network addresses it can be reached on and reports them in `OnIceCandidate`. The other peer adds them with `AddIceCandidate`.
4. **A data channel and a video track**: `CreateDataChannel` and `AddTrack` on the sending peer. The receiving peer gets them in `OnDataChannel` and `OnTrack`. Both peers can send on the channel; here the receiving peer greets the sender as soon as it has the channel.
5. **Offer and answer**: the sending peer creates an offer, both peers set it (`SetLocalDescription` on the sender, `SetRemoteDescription` on the receiver), then the same with the answer in the other direction. After that, WebRTC connects the peers.
6. **Cleanup**: `Dispose` tracks, channels and connections when you are done.

Every call that returns an operation (`CreateOffer`, `SetLocalDescription`, ...) is asynchronous: `yield return` it in a coroutine, then check `IsError` and use the result.

## Next steps

- Connect peers on different devices: [Signaling](signaling.md).
- More about [video](videostreaming.md), [audio](audiostreaming.md) and [data channels](datachannel.md).
- Try the [samples](sample.md): the **PeerConnection** and **DataChannel** scenes work like this tutorial.
