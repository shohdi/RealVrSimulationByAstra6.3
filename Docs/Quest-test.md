# Vesper Wilds 0.1.0 • Standalone Quest 3 test

The existing APK installed over USB on a Meta Quest 3. Android reported version code 1 of `com.astra.vesperwilds` and a successful cold launch of `UnityPlayerGameActivity`. The app generated the valley and started OpenXR. When the headset slept, the session paused. It resumed and regained focus on wake without relaunching the game.

The runtime reported Vulkan single-pass instanced rendering and the Meta Touch Plus interaction profile for both hands. The live game moved from the starting meadow to a submerged view with blue reef tangs and back to the surface with the human form confirmed on screen. No Unity exception, shader error or game crash appeared in the sampled logs.

## Captures from the headset

The screenshots below show the two eye views from the device, scaled down for viewing.

![Starting meadow, lion, rabbit and waterfall](Quest-Meadow.jpg)

![Submerged view among reef tangs](Quest-Dive.jpg)

![Human form at the surface facing the waterfall](Quest-Surface.jpg)

## Performance

The [60 one-second VrApi samples](Quest-minute.csv) run from 00:38:42 to 00:39:41 on the headset clock on 24 December 2026. The refresh target was 72 Hz. The reported frame rate ranged from 71 to 73 FPS. Mean application time was 8.92 ms. VrApi counted six stale frames and two tears during this minute.

This interval starts after startup and the first screen capture. During the earlier focus change and capture, the counter briefly fell to 18 FPS. The game returned to the refresh target. This short run does not establish long-session or thermal performance.

## Coverage limits

These observations cover standalone gameplay. The test did not verify every species or controller button on the headset, PC Quest Link, audio quality, tracking accuracy or the wearer's comfort. The separate Windows survey passed 51 automated checks.
