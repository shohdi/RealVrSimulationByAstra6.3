# Vesper Wilds • Art and sound

## Living world

The terrain, caves, waterfall, native animal meshes, skeletons, motion, river, trees, corals, tunnel excavation, ringed planet and underwater optical effects are constructed in the Unity project. Each wildlife species shares geometry while each specimen has a separate pose and movement state. See [Fauna](Assets/Astra/Fauna), [Flora](Assets/Astra/Flora), [Reef](Assets/Astra/Reef), [Warren](Assets/Astra/Warren) and [the terrain generator](Assets/Astra/Valley.cs).

## Photographic sources

The landscape materials in [Resources](Assets/Astra/Resources) use [Poly Haven's CC0 assets](https://polyhaven.com/license).

| File | Original material |
| --- | --- |
| rock_face.jpg | [Rock Face](https://polyhaven.com/a/rock_face) |
| grass_ground.jpg | [Grass Ground](https://polyhaven.com/a/grass_ground) |
| coast_sand_01.jpg | [Coast Sand 01](https://polyhaven.com/a/coast_sand_01) |
| aerial_grass_rock.jpg | [Aerial Grass Rock](https://polyhaven.com/a/aerial_grass_rock) |
| forrest_ground_01.jpg | [Forrest Ground 01](https://polyhaven.com/a/forrest_ground_01) |
| rocky_terrain_02.jpg | [Rocky Terrain 02](https://polyhaven.com/a/rocky_terrain_02) |
| Skydome.jpg | [Kloofendal 48d Partly Cloudy Puresky](https://polyhaven.com/a/kloofendal_48d_partly_cloudy_puresky) |

[Bark Brown 01](https://polyhaven.com/a/bark_brown_01) and [Coral Ground 02](https://polyhaven.com/a/coral_ground_02) by Rob Tuytel supply the trunk and reef textures. The [forest art notes](Assets/Astra/Flora/Art.md) and [marine art notes](Assets/Astra/Reef/Art.md) give the file locations.

## Audio

The [recording credits](Assets/Astra/Sound/Credits.md) list the original artists, CC0 sources, edited wildlife calls and Foley, along with the OpenAI Sound transformation cue. [WildAudio](Assets/Astra/Sound/WildAudio.cs) mixes the recordings in the game. The [movement video](Tools/Motion.ps1) captures the game's stereo mix with Unity AudioRenderer, with a 4 dB gain and short fades at the ends. The landscape tour has a separately timed mix of the same assets in [Preview.ps1](Tools/Preview.ps1).

## Typography

[Atkinson Hyperlegible Regular and Bold](https://github.com/google/fonts/tree/main/ofl/atkinsonhyperlegible) are distributed under the [SIL Open Font License](Assets/Astra/Resources/OFL.txt).

## Generated artwork and prompts

The built-in OpenAI image generation tool produced four images. The botanical images are diffuse textures on 3D vegetation. All tour frames and survey screens come from Unity.

| Asset | Prompt |
| --- | --- |
| [AstraLeaves.png](Assets/Astra/Flora/Resources/AstraLeaves.png) | [Forest foliage](Assets/Astra/Flora/Art.md#resourcesastraleavespng) |
| [AstraWoodline.png](Assets/Astra/Flora/Resources/AstraWoodline.png) | [Distant trees](Assets/Astra/Flora/Art.md#resourcesastrawoodlinepng) |
| [AstraFronds.png](Assets/Astra/Reef/Resources/AstraFronds.png) | [Sea fans and algae](Assets/Astra/Reef/Art.md) |
| [VesperIcon.png](Assets/Astra/VesperIcon.png) | [Launcher](#launcher) |

### Launcher

```text
Use case: stylized-concept
Asset type: 1024x1024 square launcher icon illustration for an original wilderness exploration game named Vesper Wilds, full bleed.
Primary request: A heroic fine-art close-up portrait of one male African lion in three-quarter profile looking to the right, tawny copper mane splaying to the lower left, luminous pale turquoise splash of bioluminescent markings like two feathered streaks on his cheek, one visible bright cyan eye. Above the lion behind his head, a huge pale apricot ringed planet against a dark teal sky. A tiny eagle silhouette crossing the planet. Hints of dark pine silhouettes and waterfall mist in the lower right.
Style: Premium fantasy natural history digital painting with sculptural 3D detail, expressive sharp recognizable shapes at small size. Dramatic warm rim lighting, atmospheric perspective, cyan and molten gold. Simple legible composition, centered head fills most of image, keep his face and ear inside the center 65% so round crops look beautiful.
No letters, absolutely no typography, no frame, no rounded corners, no logo, no watermark.
```
