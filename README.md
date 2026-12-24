<p align="center"><img src="art/logo.png" width="560" alt="Quadrillion Beets"></p>

There are 86,396 beets in the ground. Pull them up, sell them, buy better ways to pull them up, put robots to work, and find out what is behind the Great Gate.

**[Play it in your browser](https://nearbycoder.github.io/quadrillion-beets/#play)** · **[Download it for Windows, Mac or Linux](https://github.com/nearbycoder/quadrillion-beets/releases/latest)** · **[Watch the trailer](https://nearbycoder.github.io/quadrillion-beets/#trailer)** · **[Get the strategy guide](https://nearbycoder.github.io/quadrillion-beets/#guide)**

**[Join the Android playtest on Google Play](https://nearbycoder.github.io/quadrillion-beets/#android-test)**. Join the tester group, then opt in on Google Play with the same account.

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

### iPhone and iPad

On an iPhone or iPad you play with the touch buttons, or with a controller connected to it. Hold it sideways to play full screen. Hold it upright and the game fills the top part, with a live map, the stick and the buttons below it. This works on every iPhone and iPad, and on both screens of an iPhone Duo, with the buttons kept clear of the front camera.

Phones with 120 Hz screens get a frame rate choice in the settings. When the phone can't keep up, for example once it gets warm, the game draws fewer pixels until it can, then more again.

## Change the game

You need [Unity 6000.3.29f1](https://unity.com/releases/editor/archive). Open the `game` folder in Unity Hub, open `Assets/Scenes/Farm.unity` and press Play. The **Beets** menu builds each version.

To change a model, the island or the textures you also need [Blender 5](https://www.blender.org/download/). Everything is made by the Python scripts in `blender/`:

```sh
blender -b -P blender/props.py     # make the models again
```

Then choose **Beets > 1** and **Beets > 2** in Unity. This makes the farm scene again, so edits made to the scene by hand are lost.

To build for iPhone and iPad you need a Mac with Xcode and Unity's iOS module. Choose **Beets > 3. Build > iPhone and iPad (Xcode project)**, open `build/iOS/Unity-iPhone.xcodeproj`, choose your team under **Signing & Capabilities** and press Run with your phone connected.

| Where | What |
| --- | --- |
| `blender/` | Scripts for the models, island, textures, icons, buttons and sound |
| `game/Assets/Scripts/World/BeetWorld.cs` | Every beet: where it is, how it moves and how it is drawn |
| `game/Assets/Scripts/Game/Upgrades.cs` | Every upgrade, value and price |
| `game/Assets/Editor/BeetsBuild.cs` | Puts the farm scene together and builds the game |
| `site/` | The website |
| `guide/` | The [strategy guide](guide/README.md) |

## Release a version

Push a tag such as `v1.1` and GitHub builds every version. It stages the Windows, Linux and web downloads in a draft release. Those builds do not have the recorded soundtrack, which is not in the repository, so build on a computer that has it to include it. Unity needs a licence to build, so add these secrets under **Settings > Secrets and variables > Actions**.

- `UNITY_LICENSE`: the text inside your `Unity_lic.ulf` file. The [GameCI guide](https://game.ci/docs/github/activation) shows how to get one for free.
- `UNITY_EMAIL` and `UNITY_PASSWORD`: your Unity account.

### Sign and publish the Mac downloads

On the Mac with your **Developer ID Application** certificate, use the app built by Unity's **Beets > 3. Build > Mac** menu, or extract `mac.tar` from the workflow's **Mac** artifact. The packaging script uses the Xcode command-line tools and uv. [Install uv](https://docs.astral.sh/uv/).

Set up an Apple notarization profile once with `xcrun notarytool store-credentials`.

```sh
export MAC_SIGN_IDENTITY='Developer ID Application: Your Name (TEAMID)'
bash macos/release.sh 'build/Quadrillion Beets.app' build/mac-dist --keychain-profile YOUR_PROFILE
```

The script signs a copy, notarizes the game and its Finder disk image, staples both tickets, and checks Gatekeeper. The ZIP contains the same stapled app for people using the original download link. To publish the finished draft, use its tag in both commands.

```sh
gh release upload v1.1 build/mac-dist/QuadrillionBeets-Mac.{dmg,zip} --clobber
gh release edit v1.1 --draft=false
```

For automatic tag releases with an existing trusted macOS Actions runner, set the repository variables `MAC_RELEASE_RUNNER` (the runner label), `MAC_SIGN_IDENTITY` and `MAC_NOTARY_PROFILE`. The release job uses the certificate and notarization profile in that runner's Keychain.

## Licence

The code is under the [MIT licence](LICENSE). The models, textures, music in `game/Assets/Resources/Audio` and pictures are under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), so you can use them anywhere if you credit Quadrillion Beets. Three things have their own terms:

- **The recorded soundtrack** was made with [ElevenLabs](https://elevenlabs.io/terms-of-use), which allows it in the game but not as separate files, so it is not in this repository. Without it the game plays two simpler tracks. `blender/music.py` can record a new one.
- **Sound effects** in `game/Assets/Resources/Audio`, apart from the music, were made with [ElevenLabs](https://elevenlabs.io/terms-of-use). Use them in this game and versions of it, not as a separate sound library.
- **Fonts**: Fredoka, Nunito and Lilita One are under the [Open Font License](https://openfontlicense.org).
