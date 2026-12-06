# Audio streaming

You can send the sound of an `AudioSource`, of the whole scene (`AudioListener`) or of a microphone, and play received audio through an `AudioSource`.

> [!NOTE]
> The **Audio** and **MultiAudioReceive** [samples](sample.md) show audio streaming.

## Send audio

Create an [`AudioStreamTrack`](../api/Unity.WebRTC.AudioStreamTrack.html) and add it to the peer connection.

The sound of one `AudioSource`:

```csharp
var track = new AudioStreamTrack(audioSource);
var sender = peerConnection.AddTrack(track);
```

Everything the scene plays, as heard by the `AudioListener`:

```csharp
var track = new AudioStreamTrack(audioListener);
var sender = peerConnection.AddTrack(track);
```

### Send the microphone

Record the microphone into an `AudioSource`, then send that source:

```csharp
using Unity.WebRTC;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SendMicrophone : MonoBehaviour
{
    AudioStreamTrack track;

    public RTCRtpSender AddTo(RTCPeerConnection peerConnection)
    {
        var source = GetComponent<AudioSource>();
        // null: the default microphone. Loops a one-second buffer.
        source.clip = Microphone.Start(null, true, 1, 48000);
        source.loop = true;
        // Wait until the microphone delivers samples before playing.
        while (Microphone.GetPosition(null) <= 0) { }
        source.Play();

        track = new AudioStreamTrack(source);
        return peerConnection.AddTrack(track);
    }

    void OnDestroy()
    {
        track?.Dispose();
        Microphone.End(null);
    }
}
```

The `AudioSource` also plays the microphone locally. To avoid hearing yourself, put it on a GameObject with an `AudioMixer` group set to -80 dB, or route it to a silent mixer group.

On iOS and Android, the app must have microphone permission; see [Requirements](requirements.md).

### Send your own audio data

To send audio you generate, create the track without a source and call [`SetData`](../api/Unity.WebRTC.AudioStreamTrack.html#Unity_WebRTC_AudioStreamTrack_SetData_) with the samples. `OnAudioFilterRead` runs on the audio thread, which is what `SetData` expects:

```csharp
using Unity.WebRTC;
using UnityEngine;

public class SendGeneratedAudio : MonoBehaviour
{
    public AudioStreamTrack Track { get; } = new AudioStreamTrack();
    int sampleRate;

    void Awake() => sampleRate = AudioSettings.outputSampleRate;

    // Called by Unity on the audio thread with the samples this GameObject plays.
    void OnAudioFilterRead(float[] data, int channels)
    {
        Track.SetData(data, channels, sampleRate);
    }

    void OnDestroy() => Track.Dispose();
}
```

## Receive audio

Received audio arrives in [`OnTrack`](../api/Unity.WebRTC.RTCPeerConnection.html#Unity_WebRTC_RTCPeerConnection_OnTrack). Play it through an `AudioSource` with the `SetTrack` extension method:

```csharp
using Unity.WebRTC;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class PlayReceivedAudio : MonoBehaviour
{
    public void Listen(RTCPeerConnection peerConnection)
    {
        var output = GetComponent<AudioSource>();
        peerConnection.OnTrack = e =>
        {
            if (e.Track is AudioStreamTrack track)
            {
                output.SetTrack(track);
                output.loop = true;
                output.Play();
            }
        };
    }
}
```

Because the received audio plays through a normal `AudioSource`, you can use 3D sound, mixers and effects on it.

## Listen to what you send

To hear the audio you send on your own device, without a second peer, set `track.Loopback = true` on the sending track.
