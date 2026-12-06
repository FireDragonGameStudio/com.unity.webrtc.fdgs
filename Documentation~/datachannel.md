# DataChannel

A data channel sends text and binary messages between peers, for example chat, game state or input. Messages go directly between the peers with low latency, and you can choose between reliable delivery (like TCP) and fast, unreliable delivery (like UDP).

> [!NOTE]
> The **DataChannel** [sample](sample.md) shows data channels, and the [getting started tutorial](tutorial.md) uses one.

## Create a channel

One peer creates the channel with [`CreateDataChannel`](../api/Unity.WebRTC.RTCPeerConnection.html#Unity_WebRTC_RTCPeerConnection_CreateDataChannel_), before it creates the offer:

```csharp
var channel = peerConnection.CreateDataChannel("chat");
channel.OnOpen = () => Debug.Log("Channel open");
channel.OnClose = () => Debug.Log("Channel closed");
channel.OnMessage = bytes => Debug.Log(System.Text.Encoding.UTF8.GetString(bytes));
```

The other peer receives the channel in [`OnDataChannel`](../api/Unity.WebRTC.RTCPeerConnection.html#Unity_WebRTC_RTCPeerConnection_OnDataChannel):

```csharp
peerConnection.OnDataChannel = channel =>
{
    channel.OnMessage = bytes => Debug.Log(System.Text.Encoding.UTF8.GetString(bytes));
};
```

A peer connection can have many channels, each with its own label.

> [!NOTE]
> Messages that reach the other peer before its `OnDataChannel` callback has set `OnMessage` are lost. Do not send in `OnOpen` right away: let the receiving peer send first (as in the [tutorial](tutorial.md)), or wait for a message from it before you send.

## Reliable or fast

By default, a channel is reliable and ordered: every message arrives, in the order it was sent. For data where only the latest value matters, such as positions, an unreliable channel has lower latency because lost messages are not sent again:

```csharp
var options = new RTCDataChannelInit
{
    ordered = false,     // messages may arrive in any order
    maxRetransmits = 0,  // lost messages are not resent
};
var positions = peerConnection.CreateDataChannel("positions", options);
```

## Send messages

Send when the channel is open (`channel.ReadyState == RTCDataChannelState.Open`) and the other peer has set up its `OnMessage` (see the note above):

```csharp
// Text
channel.Send("hello");

// Binary
byte[] data = System.Text.Encoding.UTF8.GetBytes("hello");
channel.Send(data);

// A NativeArray, without copying it to a managed array first
var values = new NativeArray<float>(16, Allocator.Temp);
channel.Send(values);
values.Dispose();
```

(`NativeArray` needs `using Unity.Collections;`.)

## Receive messages

[`OnMessage`](../api/Unity.WebRTC.RTCDataChannel.html#Unity_WebRTC_RTCDataChannel_OnMessage) gets every message as a `byte[]`, for text and binary messages alike:

```csharp
channel.OnMessage = bytes =>
{
    string text = System.Text.Encoding.UTF8.GetString(bytes);
    Debug.Log($"Received: {text}");
};
```

## A complete example

This component sends the position of its GameObject over an unreliable channel and moves a second object to the positions it receives:

```csharp
using Unity.WebRTC;
using UnityEngine;

public class SyncPosition : MonoBehaviour
{
    [SerializeField] Transform remoteObject; // moved to the positions the other peer sends

    RTCDataChannel channel;

    // The calling peer creates the channel before the offer.
    public void CreateChannel(RTCPeerConnection peerConnection)
    {
        channel = peerConnection.CreateDataChannel("positions",
            new RTCDataChannelInit { ordered = false, maxRetransmits = 0 });
        channel.OnMessage = OnMessage;
    }

    // The other peer receives it.
    public void AcceptChannel(RTCPeerConnection peerConnection)
    {
        peerConnection.OnDataChannel = received =>
        {
            channel = received;
            channel.OnMessage = OnMessage;
        };
    }

    void Update()
    {
        if (channel == null || channel.ReadyState != RTCDataChannelState.Open)
            return;
        channel.Send(JsonUtility.ToJson(transform.position));
    }

    void OnMessage(byte[] bytes)
    {
        remoteObject.position = JsonUtility.FromJson<Vector3>(System.Text.Encoding.UTF8.GetString(bytes));
    }

    void OnDestroy() => channel?.Dispose();
}
```

`OnMessage` and the other channel callbacks run on Unity's main thread, so you can use Unity objects in them.

## Close a channel

```csharp
channel.Close();   // closes the channel; the other peer gets OnClose
channel.Dispose(); // closes it if needed and frees it
```

Closing the peer connection closes all its channels. Dispose every channel and peer connection you no longer need, for example in `OnDestroy`.
