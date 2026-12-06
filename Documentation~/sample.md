# Samples

The package comes with sample scenes for every feature. Each sample runs both peers in one scene, so you can try it without a server, and its script is a good starting point for your own code.

## Import the samples

1. Open **Window > Package Manager** and select **WebRTC (FDGS)**.
2. Open the **Samples** tab and press **Import** next to **Example**.

![Import the samples in the Package Manager](images/download_package_sample.png)

The samples are copied to `Assets/Samples/WebRTC (FDGS)/<version>/Example`.

The samples work with the Input Manager and the Input System package, and with the built-in render pipeline, URP and HDRP. After the import, the Editor adapts the sample scenes to your project. If you change the input handling or the render pipeline later, select **Tools > WebRTC Samples > Set Up Sample Scenes for This Project**.

## Run the samples

Open `Menu/Menu.unity` and enter Play mode. The menu lists all samples; click one to open it, and use the back button to return.

![The sample menu](images/sample_menu_scene.png)

In most samples, press the buttons from left to right or top to bottom: **Start** prepares the peers, **Call** connects them, **Hang Up** disconnects them. In the **PeerConnection** sample, the left image is the local camera and the right image the video received over WebRTC:

![The PeerConnection sample after Start and Call](images/sample_peerconnection.png)

## The samples

| Sample | What it shows |
| ------ | ------------- |
| **PeerConnection** | The basics: connect two peers and stream a camera. |
| **DataChannel** | Send text messages between peers. |
| **Audio** | Send audio from an `AudioSource` or the microphone, with mono, stereo and multichannel test sounds. |
| **MediaStream** | Send video and audio together. |
| **VideoReceive** | Send the video of a webcam or a camera and receive it. |
| **MultiVideoReceive** | Receive several video tracks over one connection. |
| **MultiAudioReceive** | Receive several audio tracks over one connection. |
| **MultiplePeerConnections** | Run several peer connections at the same time. |
| **ReplaceTrack** | Switch to another video track without a new negotiation. |
| **ChangeCodecs** | List the available video codecs and choose which one to use. |
| **Bandwidth** | Change bitrate, frame rate and resolution while streaming. |
| **Simulcast** | Send one video in several qualities at the same time. |
| **Stats** | Read the statistics of a connection in code. |
| **TrickleIce** | Gather ICE candidates and see which network addresses are found. |
| **PerfectNegotiation** | Let both peers start negotiation without conflicts ([perfect negotiation](https://developer.mozilla.org/en-US/docs/Web/API/WebRTC_API/Perfect_negotiation)). |
| **MungeSDP** | Change the offer text (SDP) before it is used. |
| **Metadata** | Add your own data to every video frame with an encoded transform. |
| **Encryption** | Encrypt the video frames with your own key (end-to-end encryption). |
| **E2ELatency** | Measure the time from rendering a frame to showing it on the receiver. |
| **HighResolution** | Stream a 360° scene up to 8K and show codec, encoder, frame rate and bitrate. It is a component, not a scene: add `HighResolutionLoopback` to a GameObject in an empty scene. See [High resolutions](highresolution.md). |

## Run the samples in a player

A player can only load scenes from the build profile's scene list. Select **Tools > WebRTC Samples > Add Sample Scenes to Build Profile** to add all sample scenes, with `Menu` first, then build as usual.

For iOS and Android, see the platform settings in [Requirements](requirements.md). The **VideoReceive** and **Audio** samples use the camera and microphone, so an iOS build needs the camera and microphone usage descriptions.
