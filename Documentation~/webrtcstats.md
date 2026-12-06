# WebRTC statistics tool

The **WebRTC Stats** window shows the [statistics](statistics.md) of every peer connection while your scene runs in the Editor, as numbers and graphs. You do not need to write any code for it.

## Open the window

Select **Window > Analysis > WebRTC Stats**.

## Look at a connection

1. Open the window and enter Play mode. Every peer connection your scene creates appears in the list on the left.
2. Select a peer connection, then choose a statistics type from the drop-down, for example `OutboundRtp` for a track you send or `CandidatePair` for the network path.
3. The window lists all values of that entry. Values that change over time, such as `bytesSent` or `framesPerSecond`, are also drawn as graphs.

![The outbound video stream of a peer connection in the WebRTC Stats window](images/webrtc-stats_example-statsgraph.png)

Useful entries:

| Type | Look at |
| ---- | ------- |
| `OutboundRtp` | `framesPerSecond`, `frameWidth`, `frameHeight`, `encoderImplementation`, `qualityLimitationReason` |
| `InboundRtp` | `framesPerSecond`, `framesDropped`, `packetsLost`, `jitter` |
| `CandidatePair` | `currentRoundTripTime`, `availableOutgoingBitrate` |
| `Codec` | `mimeType`: the codec that was negotiated |

## Save the statistics

Press **Save** in the upper right corner to write everything collected so far to a file. The file has the same format as the dumps of Chrome's `chrome://webrtc-internals`, so you can load it in tools made for those dumps, for example [WebRTC dump importer](https://fippo.github.io/webrtc-dump-importer/).
