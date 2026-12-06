# Contributing

The [source code](https://github.com/FireDragonGameStudio/com.unity.webrtc.fdgs) of the package is on GitHub. It contains the C# scripts, the samples, the tests and the native plugin written in C++.

## Report a bug or ask for a feature

Use [GitHub Issues](https://github.com/FireDragonGameStudio/com.unity.webrtc.fdgs/issues). For a bug, include:

- the package version, the Unity version and the platform,
- the graphics API (for example Direct3D 12 or Vulkan) and, for video problems, the GPU and driver,
- what you expected and what happened, with the Console output or the player log,
- if possible, a small project or script that shows the problem.

## Ask a question

Use [GitHub Discussions](https://github.com/FireDragonGameStudio/com.unity.webrtc.fdgs/discussions).

## Change the code

1. Fork the repository and create a branch.
2. To change only C# code, add your clone to a Unity project as a local package (**Package Manager > + > Install package from disk...** and select `package.json`). The repository contains the prebuilt native plugins.
3. To change the native plugin, follow [Plugin~/README.md](https://github.com/FireDragonGameStudio/com.unity.webrtc.fdgs/blob/main/Plugin~/README.md). It explains how to download the prebuilt libwebrtc and build the plugin for each platform.
4. Run the tests in the **Test Runner** (**Window > General > Test Runner**), in Edit mode and Play mode.
5. Open a pull request against `main` and describe what you changed and how you tested it.
