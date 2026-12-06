# Requirements

## Unity version

- **Unity 6 (6000.0) or newer.** Every change is tested with Unity 6000.3; Unity 6000.0 is tested weekly and for every release.

## Platforms

| Platform | Architectures | Graphics APIs for video | Hardware video codec |
| -------- | ------------- | ----------------------- | -------------------- |
| Windows 10/11 | x64 | Direct3D 11, Direct3D 12, Vulkan | NVIDIA (NVENC/NVDEC) |
| Linux (Ubuntu 22.04 or newer) | x64 | OpenGL Core, Vulkan | NVIDIA (NVENC/NVDEC) |
| macOS 11 or newer | Apple Silicon and Intel | Metal | VideoToolbox |
| iOS 13 or newer | arm64 (devices) | Metal | VideoToolbox |
| Android 6.0 (API 23) or newer | arm64-v8a, x86_64 | Vulkan, OpenGL ES 3 | MediaCodec |

Video tracks need a graphics device: they do not work with OpenGL on Windows or macOS, or when Unity runs with `-nographics`. Audio and data channels work everywhere.

Not supported: WebGL, Windows UWP, Android ARMv7 (32 bit), the iOS Simulator.

## Video codecs

Every platform supports **VP8**, **VP9** and **AV1** in software. **H.264** needs a hardware encoder and decoder:

| Codec | Windows, Linux | macOS, iOS | Android |
| ----- | -------------- | ---------- | ------- |
| H.264 | NVIDIA GPU | Yes | Most devices |
| AV1 (hardware) | NVIDIA GeForce RTX 40 series (Ada Lovelace) or newer | No | No |
| VP8, VP9, AV1 (software) | Yes | Yes | Yes |

The NVIDIA encoder and decoder need an NVIDIA driver **522.25** or newer on Windows and **520.56.06** or newer on Linux. NVIDIA lists which GPU supports which codec in the [Video Encode and Decode GPU Support Matrix](https://developer.nvidia.com/video-encode-decode-gpu-support-matrix).

## Android build settings

In **Project Settings > Player > Android**:

- **Scripting Backend**: IL2CPP.
- **Target Architectures**: ARM64 (and x86_64 for emulators and Chromebooks). ARMv7 is not supported.
- **Internet Access**: Require.

## iOS build settings

If your app uses the camera or the microphone, enter a **Camera Usage Description** and a **Microphone Usage Description** in **Project Settings > Player > iOS**, or the build fails.

![Camera and microphone usage description in the iOS Player Settings](images/playersetting_camera_microphone_usagedescription_for_ios.png)
