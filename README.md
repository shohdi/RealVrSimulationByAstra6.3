# Vesper Wilds

An exploration game for Meta Quest 3 and Windows, built with Unity 6000.2.6f1. Follow a river beneath a ringed planet. Borrow the eyes, movement and abilities of any of the eleven animal species you encounter. Your field guide remembers the forms you have tried.

[Watch 40 seconds of gameplay](Builds/Vesper-Movement.mp4) in version 0.3.0. The Windows player recorded eight sequences with scripted controls and live game audio. Watch the eagle roll at 0:12, a diver swim under Sea Arch at 0:29 and a running jump from the falls at 0:33.

![A lion and rabbit in the starting meadow beneath Vesper Falls](Docs/Meadow.jpg)

## Play on Windows

Open [Vesper.exe](Builds/Windows/Vesper.exe). If you use the [Windows ZIP](Builds/Vesper-Windows.zip), extract the whole archive first and keep the game files together. The desktop game uses a keyboard and mouse. Press **Tab** for the field guide. Press **Esc** to release the pointer, click to capture it again or press **Esc** again to exit.

For PC VR, start a connected Quest Link session with a working PC OpenXR runtime, then open [Quest Link.cmd](Builds/Windows/Quest%20Link.cmd). If OpenXR cannot start, the game falls back to desktop controls.

## Play on Quest 3

The [standalone APK](Builds/Vesper-Quest3.apk) runs independently of the Windows version. It is a locally signed test build of `com.astra.vesperwilds`, version 0.3.0 (version code 3).

1. Follow [Meta's device setup guide](https://developers.meta.com/vr/documentation/native/android/mobile-device-setup/) to enable developer mode. If needed, install the Windows ADB drivers linked there.
2. Connect one Quest 3 or 3S to this PC with a USB data cable. Accept the USB debugging request for this computer inside the headset.
3. Double-click **[Install on Quest.cmd](Install%20on%20Quest.cmd)** in the project folder. This checks the device model and installs or updates Vesper Wilds. It uses the Android tools from this Unity installation or an ADB installation on your PATH.
4. After installation succeeds, open **Vesper Wilds** in the headset's **Unknown Sources** library. You can disconnect the USB cable.

If more than one device is connected, the PowerShell installer accepts `-Serial`. Run `./Tools/Install-Quest.ps1 -CheckOnly` to check the connection without installing. The APK can also be installed using [Meta Quest Developer Hub](https://developers.meta.com/vr/documentation/unreal/ts-mqdh-getting-started/).

## Controls

[دليل التحكم بالعربية](Docs/Controls-ar.md) · [Printable controls](Docs/Controls.txt)

On land or at the surface, face the direction you want to travel. You can move with the left stick while seated or standing and take tracked steps inside your play space. The headset controls the view continuously. The right stick turns smoothly. **Gentle pace** disables running shake and camera tilt, slows normal travel and remembers your preference. Boost still gives you full speed.

| Action | Quest Touch controllers | Keyboard and mouse |
| --- | --- | --- |
| Look and aim | Move your head | Move the mouse |
| Walk or swim at the surface | Left stick | W A S D |
| Toggle run or boost | Tap A | Tap Shift |
| Turn on land or at the surface | Right stick left or right | Mouse |
| Take the animal in focus | Right trigger | Left click or E |
| Return to human form or bring a diver to the surface | B | Q or right click |
| Jump as a human on land | Right grip | Space |
| Go to the falls lookout | Open guide with X, then A | Tab, then Shift |
| Dive as a human in deep water | Right grip | Space |
| Enter or leave a rabbit tunnel | Right grip | Space |
| Toggle gentle pace | Left trigger | G |
| Open or close field guide | X | Tab or H |
| Reset to the meadow | Y | R |

Tap **A** once and move to run. Tap again to walk. Holding the left grip also gives a temporary speed boost. On level ground the human can sprint at about 25 km/h, the lion at 71 km/h and the rabbit at 40 km/h. Look down to see your arms and legs or the animal's paws. Arm and leg movements are animated automatically.

### Flying and diving

Birds, fish and human divers share the same controls. Look around freely while steering. Steering starts forward travel. Pull the right stick back to stop. The eagle can reach about 136 km/h with boost.

Hold the left stick fully to one side for half a second to roll 45°. Centre it to hold the bank and keep turning. Roll the other way until the indicator reads **LEVEL**. Two seconds of full input turns you upside down. Four seconds makes a complete roll. Turning follows the lower wing, so straight inverted flight is possible. The left trigger toggles a level horizon while the body still rolls.

| Action | Quest Touch controllers | Keyboard |
| --- | --- | --- |
| Climb or swim up | Pull left stick back | S |
| Descend or dive deeper | Push left stick forward | W |
| Bank and turn | Left stick left or right | A or D |
| Start cruising | Right stick forward | Space |
| Brake to a stop | Right stick back | Ctrl |

Wade into deep water as a human to start swimming at the surface. Press the **right grip** to dive. To return, pull up or press **B** for a gradual ascent. If a rock blocks the way, swim out from under it first. Swim toward shore to resume walking. Land animals paddle in deep water and head for land when released.

![Map with control guide and landmark directions](Docs/Guide.jpg)

## Five routes from the meadow

**Jump from the falls.** Open the guide and press **A** (Shift on Windows) to arrive at the top of the 41 m spur. Tap **A** again and run straight along the path between the boulders. Squeeze the right grip a step or two before the edge. Keep your feet on the floor and use the controller to jump. You can look down and release the stick in flight. The water slows you into a dive. Press **B** to resurface or continue swimming.

![Looking down during the running jump above the falls](Docs/Freefall.jpg)

**Follow the animals.** Put the dot over the lion and wait for its name. Select it, start running and look down at your paws. Turn around at the meadow to find a wolf and the blue Moonrunner. You can switch directly from one animal to another. Speed and eye height change with the form.

**Go underground.** Choose the rabbit, step onto dry, relatively level soil and press the right grip or Space. Moving carves out the tunnel around you. Turn to see the passage you made, then surface at your current location. This temporary burrow closes when you leave it.

**Cross the falls.** Take the eagle or the red and gold Sunwing and climb above the river. For a closer look, approach the middle of the waterfall at water level and pass through the curtain into Veil Grotto. Follow the field guide west to the amber crystals of Echo Cavern. The map's north is the direction of the falls at the start.

**Dive at Prism Reef.** Walk right from the starting position to the river. Swim as a human or take the form of a blue reef tang. Head away from the falls and swim downstream. Stay near the center of the river until you reach the sea. Follow the field guide toward Sea Arch and dive about 8–10 metres to pass under the arch. Look for the striped lionfish and the luminous Moonray. B or Q brings you back to the surface in human form.

![Diving as a human under the reef arch](Docs/HumanDive.jpg)

| Forest | Flight | Below the surface |
| --- | --- | --- |
| [Lion](Docs/Lion.jpg) | [Sunwing](Docs/Sunwing.jpg) | [Moonray](Docs/Moonray.jpg) |
| [Moonrunner](Docs/Moonrunner.jpg) | [Eagle's view](Docs/Wings.jpg) | [Prism Reef](Docs/PrismReef.jpg) |
| [Rabbit](Docs/Rabbit.jpg) | [Vesper Falls](Docs/Waterfall.jpg) | [Sea Arch](Docs/Arch.jpg) |
| [Burrow](Docs/Burrow.jpg) | [Veil Grotto](Docs/Cave.jpg) | [Echo Cavern](Docs/Amber.jpg) |

## Scope

This first playable region is one connected valley and coastal shelf with a travel area approximately 696 by 625 metres. The distant mountains and sky extend beyond those limits. Wildlife uses original stylized meshes with skeletal animation. Speeds are gameplay tuning values. Animals roam, fly and swim locally. The game saves your form discoveries and pace locally. Each new session starts in the meadow.

The [48-second landscape tour](Builds/Vesper-Tour.mp4) uses scripted camera moves in the original Windows build and a separate mix of the game's sound recordings. The [Windows survey](Builds/Test-results.txt) checks gameplay and simulated controller layouts for 0.3.0. The [original standalone Quest 3 test](Docs/Quest-test.md) covers version 0.1.0 only. Headset comfort during full rolls and jumps needs a wearer's assessment.

## Open and rebuild

Add this folder to Unity Hub. Open [Vesper.unity](Assets/Astra/Vesper.unity) and press **Play**. The scene starts with one generator object. The landscape, animals, sound, field guide and camera are built when play starts. Use the **Astra** menu for project setup or a Windows or Quest build. The Android target uses IL2CPP, ARM64, Vulkan and the Meta Quest feature of [Unity OpenXR](https://docs.unity3d.com/Packages/com.unity.xr.openxr@1.15/manual/features/metaquest.html).

Close the editor before a command-line build. Run from the project folder with PowerShell 7. The default editor path is Unity Hub's Windows location. Use `-Editor` to override it. The Android build needs Unity's Android Build Support module with SDK, NDK and OpenJDK.

```powershell
./Tools/Build.ps1 -Target Both
./Tools/Check.ps1
./Tools/Preview.ps1
./Tools/Motion.ps1
./Tools/Package.ps1
```

The build script accepts `Windows`, `Quest` and `Both`. The survey runs the real Windows player and writes results to `Builds/check.log` plus images in `Builds/Windows/Survey`. Both video scripts use FFmpeg. Preview creates 1,440 temporary frames in `Builds/Frames`. Motion creates 1,200 frames and stereo audio in `Builds/Motion`. Use `-EncodeOnly` to reuse the recordings. Local output under `Builds` is excluded from source control.

The package script creates [the Unity source ZIP](Builds/Vesper-Unity.zip) and the Windows ZIP. Run it after the editor finishes building and exits. The standalone Quest APK and both videos are separate files.

See [art, audio, fonts and image generation prompts](CREDITS.md).

<a href="https://youtu.be/L_yNsP_uYvQ?si=uPbO8bIMN3g8xx8i">See the video</a>
