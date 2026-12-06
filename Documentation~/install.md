# Install the package

The package is installed from GitHub with the Unity Package Manager.

## Install from a Git URL

1. Open **Window > Package Manager**.
2. Click the **+** button in the top left corner and choose **Install package from git URL...**.
3. Enter the URL with the version you want, and click **Install**:

   ```
   https://github.com/FireDragonGameStudio/com.unity.webrtc.fdgs.git#v3.3.0
   ```
Use a release tag such as `#v3.3.0`, not a branch: only release tags contain the native plugins built from this repository. The [list of releases](https://github.com/FireDragonGameStudio/com.unity.webrtc.fdgs/releases) shows all versions.

When the installation has finished, the package appears as **WebRTC (FDGS)** in the Package Manager (installed from Git, its source shows **Git** instead of **Local**):

![The installed package in the Package Manager](images/webrtc_package_manager.png)

## Install from a tarball

Every release also has a `com.fdgs.webrtc-<version>.tgz` file attached. Download it, then choose **Install package from tarball...** in the **+** menu of the Package Manager.

## Install by editing the manifest

You can also add the package to `Packages/manifest.json` of your project:

```json
{
  "dependencies": {
    "com.fdgs.webrtc": "https://github.com/FireDragonGameStudio/com.unity.webrtc.fdgs.git#v3.3.0"
  }
}
```

## Update to a new version

Change the tag in the URL (in the Package Manager or in `manifest.json`), then **restart the Unity Editor**. The Editor cannot unload a native plugin that is already loaded, so without a restart the old plugin stays in use, and with Vulkan, video does not work until you restart.

## Switching from com.unity.webrtc

This package uses the same namespace and assembly names as Unity's `com.unity.webrtc`, so your code works without changes. The two packages cannot be installed together: remove `com.unity.webrtc` first, then install `com.fdgs.webrtc` and restart the Editor.
