# Statistics

WebRTC measures everything it sends and receives: bitrate, frame rate, resolution, codec, lost packets, round-trip time and more. Use the statistics to show connection quality to your users or to find out why a stream looks bad.

> [!NOTE]
> To just look at the numbers while you develop, open **Window > Analysis > WebRTC Stats** in the Editor. See [WebRTC statistics tool](webrtcstats.md). The **Stats** [sample](sample.md) shows the API below.

## Get a report

Call [`GetStats`](../api/Unity.WebRTC.RTCPeerConnection.html#Unity_WebRTC_RTCPeerConnection_GetStats) on a peer connection, or on one `RTCRtpSender` or `RTCRtpReceiver` for the statistics of a single track. It is asynchronous: `yield return` it in a coroutine.

```csharp
var operation = peerConnection.GetStats();
yield return operation;
if (operation.IsError)
    yield break;

using (RTCStatsReport report = operation.Value)
{
    foreach (RTCStats stats in report.Stats.Values)
        Debug.Log($"{stats.Type} {stats.Id}");
}
```

Dispose the report when you are done with it (the `using` block above does that).

## Read the values

Each entry in [`RTCStatsReport.Stats`](../api/Unity.WebRTC.RTCStatsReport.html#Unity_WebRTC_RTCStatsReport_Stats) is an [`RTCStats`](../api/Unity.WebRTC.RTCStats.html). Its `Type` tells you what it describes; cast it to the matching class to read the values:

| `RTCStatsType` | Class | What it tells you |
| -------------- | ----- | ----------------- |
| `OutboundRtp` | `RTCOutboundRTPStreamStats` | A track you send: `kind`, `bytesSent`, `framesPerSecond`, `frameWidth`, `frameHeight`, `encoderImplementation`, `qpSum`, `framesEncoded` |
| `InboundRtp` | `RTCInboundRTPStreamStats` | A track you receive: `kind`, `bytesReceived`, `framesPerSecond`, `frameWidth`, `frameHeight`, `framesDropped`, `packetsLost`, `jitter`, `decoderImplementation` |
| `Codec` | `RTCCodecStats` | A codec in use: `mimeType`, for example `video/AV1` |
| `CandidatePair` | `RTCIceCandidatePairStats` | The network path: `currentRoundTripTime` (seconds), `bytesSent`, `bytesReceived` |
| `RemoteInboundRtp`, `RemoteOutboundRtp` | `RTCRemoteInboundRtpStreamStats`, `RTCRemoteOutboundRtpStreamStats` | What the other peer reports about your streams |
| `MediaSource` | `RTCAudioSourceStats`, `RTCVideoSourceStats` | The audio or video you send, before encoding |
| `MediaPlayOut` | `RTCAudioPlayoutStats` | Played received audio |
| `DataChannel` | `RTCDataChannelStats` | A data channel: `label`, `messagesSent`, `messagesReceived`, `bytesSent`, `bytesReceived` |
| `Transport`, `LocalCandidate`, `RemoteCandidate`, `Certificate`, `PeerConnection` | `RTCTransportStats`, `RTCIceCandidateStats`, `RTCCertificateStats`, `RTCPeerConnectionStats` | Connection details |

Every entry also has `Timestamp` (microseconds since 1970) and `Dict`, a dictionary with all its values by name.

## Example: show the video bitrate

Counters such as `bytesSent` count up from the start of the stream. To get a rate, compare two reports. This component asks for the statistics of a video sender once a second and logs codec, resolution, frame rate and bitrate:

```csharp
using System.Collections;
using Unity.WebRTC;
using UnityEngine;

public class VideoSendStats : MonoBehaviour
{
    RTCRtpSender sender;
    ulong lastBytes;
    long lastTimestamp;

    // Call with the sender that AddTrack returned for a video track.
    public void Watch(RTCRtpSender videoSender)
    {
        sender = videoSender;
        StartCoroutine(Poll());
    }

    IEnumerator Poll()
    {
        while (sender != null)
        {
            yield return new WaitForSeconds(1f);

            var operation = sender.GetStats();
            yield return operation;
            if (operation.IsError)
                continue;

            using (var report = operation.Value)
            {
                foreach (var stats in report.Stats.Values)
                {
                    if (!(stats is RTCOutboundRTPStreamStats outbound) || outbound.kind != "video")
                        continue;

                    // Bytes since the last report, divided by the time between them.
                    double seconds = (outbound.Timestamp - lastTimestamp) / 1_000_000.0;
                    double mbps = lastTimestamp == 0 ? 0 : (outbound.bytesSent - lastBytes) * 8 / seconds / 1_000_000;
                    lastBytes = outbound.bytesSent;
                    lastTimestamp = outbound.Timestamp;

                    string codec = report.TryGetValue(outbound.codecId, out var entry) && entry is RTCCodecStats codecStats
                        ? codecStats.mimeType
                        : "unknown";
                    Debug.Log($"{codec} {outbound.frameWidth}x{outbound.frameHeight} " +
                              $"{outbound.framesPerSecond:F0} fps {mbps:F1} Mbps ({outbound.encoderImplementation})");
                }
            }
        }
    }
}
```

The Console then shows lines such as `video/H264 1280x720 60 fps 4.2 Mbps (NvCodec)`. `encoderImplementation` tells you whether a hardware encoder (`NvCodec`, `VideoToolbox`, `MediaCodec`) or a software encoder (`libvpx`, `libaom`, `OpenH264`) is used.

For received video, do the same with `receiver.GetStats()`, `RTCInboundRTPStreamStats` and `bytesReceived`.
