<p align="center"><img src="art/logo.png" width="560" alt="Quadrillion Beets"></p>

There are 86,396 beets in the ground. Pull them up, sell them, buy better ways to pull them up, put robots to work, and find out what is behind the Great Gate.

**[Play it in your browser](https://nearbycoder.github.io/quadrillion-beets/#play)** · **[Download it for Windows, Mac or Linux](https://github.com/nearbycoder/quadrillion-beets/releases/latest)** · **[Watch the trailer](https://nearbycoder.github.io/quadrillion-beets/#trailer)**

It is free and open source. If you enjoy it, you can [buy me a coffee](https://buymeacoffee.com/nearbycoder).

It recreates the mechanics of *Quadrillion Carrots* with its own map, art, text and sound, and has no connection to the makers of that game.

## Controls

The game shows the right buttons for a keyboard, an Xbox controller or a touch screen, and you can switch at any time.

| Action | Keyboard and mouse | Controller |
| --- | --- | --- |
| Walk, jump, run | W A S D, Space, Shift | Left stick, A, push the stick all the way |
| Use the tool in your hand | Left mouse button | Right trigger |
| Pick up loose beets | Right mouse button | Left trigger |
| Sell, open, unlock, pet | E | X |
| Switch tool | 1 to 8, or the mouse wheel | Bumpers |
| Upgrades, map | Tab, M | View, D-pad up |
| Beet vision, once you own it | V | Y |
| Pause and settings | Esc | Menu |

If you get stuck somewhere, the pause menu has an **I'm stuck** button.

## Change the game

You need [Unity 6000.3.29f1](https://unity.com/releases/editor/archive). Open the `game` folder in Unity Hub, open `Assets/Scenes/Farm.unity` and press Play. The **Beets** menu builds each version.

To change a model, the island or the textures you also need [Blender 5](https://www.blender.org/download/). Everything is made by the Python scripts in `blender/`:

```sh
blender -b -P blender/props.py     # make the models again
```

Then choose **Beets > 1** and **Beets > 2** in Unity. This makes the farm scene again, so edits made to the scene by hand are lost.

| Where | What |
| --- | --- |
| `blender/` | Scripts for the models, island, textures, icons, buttons and sound |
| `game/Assets/Scripts/World/BeetWorld.cs` | Every beet: where it is, how it moves and how it is drawn |
| `game/Assets/Scripts/Game/Upgrades.cs` | Every upgrade, value and price |
| `game/Assets/Editor/BeetsBuild.cs` | Puts the farm scene together and builds the game |
| `site/` | The website |

## Release a version

Push a tag such as `v1.1`, and GitHub builds every version and puts the downloads on a release. Unity needs a licence to build, so this works only after you add three secrets under **Settings > Secrets and variables > Actions**:

- `UNITY_LICENSE`: the text inside your `Unity_lic.ulf` file. The [GameCI guide](https://game.ci/docs/github/activation) shows how to get one for free.
- `UNITY_EMAIL` and `UNITY_PASSWORD`: your Unity account.

## Licence

The code is under the [MIT licence](LICENSE). The models, textures, music and pictures are under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), so you can use them anywhere if you credit Quadrillion Beets. Two things have their own terms:

- **Sound effects** in `game/Assets/Resources/Audio`, apart from the music, were made with [ElevenLabs](https://elevenlabs.io/terms-of-use). Use them in this game and versions of it, not as a separate sound library.
- **Fonts**: Fredoka, Nunito and Lilita One are under the [Open Font License](https://openfontlicense.org).
