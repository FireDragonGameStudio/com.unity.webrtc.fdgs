# Signaling

Before two peers can connect, they must exchange three kinds of messages:

- the **offer** from the peer that starts the call,
- the **answer** from the other peer,
- **ICE candidates** from both peers: the network addresses where they can be reached.

Delivering these messages is called **signaling**. WebRTC does not do it for you: you can use any channel both peers can reach, for example a WebSocket server, an HTTP API, a multiplayer service or a lobby system. Once the peers are connected, the media and data go directly between them, not through your signaling channel.

In the [getting started tutorial](tutorial.md) both peers are in the same scene, so the script passes the messages directly. On different devices you send them over the network instead.

## STUN and TURN servers

Peers behind routers (NAT) need help to find a way to each other:

- A **STUN** server tells a peer its public address. Free public STUN servers exist, for example `stun:stun.l.google.com:19302`.
- A **TURN** server relays the traffic when no direct connection is possible (strict firewalls, mobile networks). You need your own TURN server, for example [coturn](https://github.com/coturn/coturn), or a hosted one.

Pass the servers when you create the peer connection:

```csharp
var configuration = new RTCConfiguration
{
    iceServers = new[]
    {
        new RTCIceServer { urls = new[] { "stun:stun.l.google.com:19302" } },
        new RTCIceServer
        {
            urls = new[] { "turn:turn.example.com:3478" },
            username = "user",
            credential = "password",
        },
    },
};
var peerConnection = new RTCPeerConnection(ref configuration);
```

## A signaling example

The class below connects one peer to a remote peer. It turns offers, answers and candidates into JSON messages and back. You only provide the transport: a `send` function that delivers a message to the other side, and a call to `OnSignalingMessage` when a message arrives.

```csharp
using System;
using System.Collections;
using Unity.WebRTC;
using UnityEngine;

public class SignalingPeer : MonoBehaviour
{
    // The message format sent over your signaling channel.
    [Serializable]
    class SignalingMessage
    {
        public string type;          // "offer", "answer" or "candidate"
        public string sdp;           // for offers and answers
        public string candidate;     // for candidates
        public string sdpMid;
        public int sdpMLineIndex;
    }

    public RTCPeerConnection PeerConnection { get; private set; }

    // Set this to the function that sends a text message to the other peer, e.g. over a WebSocket.
    public Action<string> send;

    void Awake()
    {
        var configuration = new RTCConfiguration
        {
            iceServers = new[] { new RTCIceServer { urls = new[] { "stun:stun.l.google.com:19302" } } },
        };
        PeerConnection = new RTCPeerConnection(ref configuration);

        // Send our network addresses to the other peer.
        PeerConnection.OnIceCandidate = candidate => send?.Invoke(JsonUtility.ToJson(new SignalingMessage
        {
            type = "candidate",
            candidate = candidate.Candidate,
            sdpMid = candidate.SdpMid,
            sdpMLineIndex = candidate.SdpMLineIndex ?? 0,
        }));
    }

    // The calling peer: add tracks and data channels first, then call this.
    public IEnumerator Call()
    {
        var offer = PeerConnection.CreateOffer();
        yield return offer;
        var desc = offer.Desc;
        yield return PeerConnection.SetLocalDescription(ref desc);
        send?.Invoke(JsonUtility.ToJson(new SignalingMessage { type = "offer", sdp = desc.sdp }));
    }

    // Call this for every message that arrives from the other peer.
    public void OnSignalingMessage(string json)
    {
        var message = JsonUtility.FromJson<SignalingMessage>(json);
        switch (message.type)
        {
            case "offer":
                StartCoroutine(Answer(message.sdp));
                break;
            case "answer":
                var answer = new RTCSessionDescription { type = RTCSdpType.Answer, sdp = message.sdp };
                StartCoroutine(SetRemote(answer));
                break;
            case "candidate":
                PeerConnection.AddIceCandidate(new RTCIceCandidate(new RTCIceCandidateInit
                {
                    candidate = message.candidate,
                    sdpMid = message.sdpMid,
                    sdpMLineIndex = message.sdpMLineIndex,
                }));
                break;
        }
    }

    IEnumerator Answer(string offerSdp)
    {
        var offer = new RTCSessionDescription { type = RTCSdpType.Offer, sdp = offerSdp };
        yield return PeerConnection.SetRemoteDescription(ref offer);
        var answer = PeerConnection.CreateAnswer();
        yield return answer;
        var desc = answer.Desc;
        yield return PeerConnection.SetLocalDescription(ref desc);
        send?.Invoke(JsonUtility.ToJson(new SignalingMessage { type = "answer", sdp = desc.sdp }));
    }

    IEnumerator SetRemote(RTCSessionDescription desc)
    {
        yield return PeerConnection.SetRemoteDescription(ref desc);
    }

    void OnDestroy()
    {
        PeerConnection?.Dispose(); // closes the connection and frees it
    }
}
```

Notes:

- Candidates can arrive before the offer or answer. If `AddIceCandidate` returns `false`, keep the candidate and add it again after `SetRemoteDescription` has finished.
- When tracks or channels change after the call has started, `OnNegotiationNeeded` is invoked: create a new offer and exchange it again.
- For calls where both sides may start negotiating at the same time, see the **PerfectNegotiation** [sample](sample.md).

## Ready-made solutions

- [Unity Render Streaming](https://docs.unity3d.com/Packages/com.unity.renderstreaming@latest) builds on this package and includes a signaling server and client. Note that it depends on `com.unity.webrtc`; check that it accepts `com.fdgs.webrtc` before you combine them.
- Any WebSocket library for Unity can carry the JSON messages above, together with a small relay server (for example in Node.js) that forwards messages between the two peers.
