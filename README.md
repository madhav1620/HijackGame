# HijackGame

A Unity third-person obstacle course with crouch traversal, cover, and wall-supported peeking.

## Play

Open this folder in **Unity 6000.6.3f1**, open `Assets/TrainingGround.unity`, and press Play. On Windows, `Build Windows.cmd` builds and launches the game if Unity is installed at the default Hub path. You can also use **Training → Build Windows** in the editor.

| Action | Key |
| --- | --- |
| Move | WASD |
| Toggle / hold crouch | C / Ctrl |
| Enter or leave cover | E |
| Slide in cover and peek at an edge | A / D |
| Jump | Space |
| Orbit the camera | Right mouse button |
| Restart | R |

## Project files and credits

- `Assets/` contains the playable scene, game code, generated meshes, textures, and local asset-generation tools.
- `SourceArt/` contains the fitted and rigged Blender models and animation export scripts. Open `Sunny_Rigged.blend` to inspect the skeleton and its animation actions.
- The character uses [MakeHuman](https://www.makehumancommunity.org/) base assets and motion adapted from [KayKit Character Animations 1.1](https://kaylousberg.itch.io/kaykit-character-animations), by Kay Lousberg. See `SourceArt/KayKit-License.txt` for the pack's CC0 notice.
- This public checkout uses the KayKit-based locomotion. The optional [Few-shot Locomotion](https://github.com/ianxmason/Fewshot_Learning_of_Homogeneous_Human_Locomotion_Styles) bake script is included for local research, but its pretrained weights and baked motion are excluded under the upstream redistribution terms.
