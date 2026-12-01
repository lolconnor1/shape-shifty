# Shape-Shifty

A low poly 3D stealth heist, made for **GitHub Game Off 2026**.

The zoo has a new star attraction: the priceless Golden Goose. You're the burglar who's come to steal her. Your secret is that you can scan any animal and become it. Sneak past the guards as a rat, swim under lasers as a penguin, howl with the wolves, and fight your way through a monkey civil war. Then break into the vault and get away with the goose.

**Play it in your browser on itch.io:** *(link coming soon)*

## How to play

Scan an animal by holding right mouse on it. Then you can turn into it whenever you like. Each form can do different things:

| Form | What it's good for |
|---|---|
| Human | Pulling levers, opening drawers, turning valves. Staff spot you straight away. |
| Rat | Squeezing through holes, gaps and pipes. |
| Penguin | Swimming, diving and belly-sliding on ice. |
| Wolf | Running fast and howling. Other wolves howl back. |
| Monkey | Throwing poo at things from far away. |

Staff don't trust animals out of their exhibit either. If one sees you, they'll try to grab you.

### Controls

| Key | Action |
|---|---|
| WASD | Move |
| Mouse | Look around |
| Space | Jump |
| Shift | Sprint |
| Right mouse (hold) | Scan an animal |
| Scroll, or 1 and 2 | Choose a form |
| Q | Change into it |
| E | Use, talk, pick up |
| Left mouse | Throw |
| C | Dive, belly-slide |
| H | Howl (press M to use your microphone instead) |
| Esc | Pause |

A gamepad works too.

## Levels

1. **The Back Entrance:** Break into the zoo using experimental technology!
2. **The Storage Warehouse:** Sneak past the guards by doing something no human could ever do...
3. **The Penguin Exhibit:** They are not from Madagascar.
4. **The Wolf Enclosure:** WHO LET THE DOGS OUT?
5. **The Monkey Jungle:** Maybe a little bit stinky.
6. **The Vault:** Unbreakable.

## Credits

- Made by Connor
- Music: CC0 tracks from OpenGameArt.org. See [Audio/Music/CREDITS.md](Assets/_Project/Audio/Music/CREDITS.md).
- Sound effects: Kenney and CC0 clips from OpenGameArt.org. See [Audio/SFX/CREDITS.md](Assets/_Project/Audio/SFX/CREDITS.md).
- Made with Unity and Blender.

## License

The game's code and content are under the [MIT License](LICENSE). The music, sound effects and font belong to their makers and keep their own licenses. These are listed at the bottom of the LICENSE file.

---

## Working on the project

### Getting started

1. Install **Unity 6000.0.23f1** through Unity Hub, with **WebGL Build Support**.
2. Install [Git LFS](https://git-lfs.com/), then clone:
   ```
   git lfs install
   git clone https://github.com/lolconnor1/shape-shifty.git
   ```
3. Open the folder in Unity Hub (**Add → Add project from disk**).
4. Open `Assets/_Project/Scenes/MainMenu.unity` and press Play. The opening cutscene only plays when you start from the title screen.

### Project layout

Everything we make lives in `Assets/_Project/`:

| Folder | What goes there |
|---|---|
| `Scenes` | `MainMenu`, and one scene per level in `Scenes/Levels` |
| `Scripts` | C# code, split into `AI`, `Audio`, `Combat`, `Interaction`, `Levels`, `Player`, `Shapes`, `UI` and so on |
| `Prefabs` | Reusable objects: characters, the player rig, level pieces |
| `Data` | Shape definitions (one per form), dialogue and the credits text |
| `Art` | Models, materials and UI images |
| `Audio` | Music and sound effects. Each folder has a `CREDITS.md` |

The character models are made in Blender by the scripts in `Tools/Blender`.

### Tech

- Universal Render Pipeline (URP)
- Cinemachine 3 for cameras and cutscenes
- ProBuilder for blocking out levels
- Input System
- uGUI + TextMeshPro for UI

### Builds

- **WebGL** for playing in the browser on itch.io. It's gzip-compressed with decompression fallback turned on, so it works on itch.io's hosting.
- **Windows** for the downloadable build.

### Working together

- Pull before you start, and commit often.
- Avoid editing the same scene at the same time as someone else. Scene merges are painful. Use prefabs for the parts you're working on.
- Always commit `.meta` files together with their assets.
