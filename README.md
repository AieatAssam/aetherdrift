# The Quiet Dark

A turn-based game of silence and salvage for iPhone and Mac, made with Unity 6000.6.12f1 and URP.

![The Vesper adrift in emerald gas under the game's title](docs/screenshots/title.jpg)

Earth called out to the stars, and something heard. You command the Vesper, a cathedral ship with eleven thousand people asleep below decks. Every turn you need fuel and metal, and everything you do to get them makes a noise. Take what you can, stay quiet, and hide before the next sweep.

The whole voyage is here: an opening film, four chapters whose choices carry forward, and four endings, each with its own film, voices and score. The pictures below come only from the opening film and the first turns of Chapter One.

## The opening film

| | |
|---|---|
| ![The Lantern, a vast ring array, above the night side of Earth](docs/screenshots/intro-lantern.jpg) | ![The Vesper hiding behind the Moon, her windows still lit](docs/screenshots/intro-vesper.jpg) |
| ![The Earth's crust splitting](docs/screenshots/intro-fall.jpg) | ![The Vesper in silhouette against the broken Earth](docs/screenshots/intro-after.jpg) |

## Playing

Your signature is how loud you are, and cover is how well the place you are in hides you. Choose a contact, spend your two actions, then end the turn.

![Choosing a contact and an order on the Mac](docs/screenshots/orders.jpg)

Some contacts ask you to decide something, and the crew remember what you chose.

![A choice about a humming wreck](docs/screenshots/choice.jpg)

Spend alloy to refit the ship.

![The refit list](docs/screenshots/refit.jpg)

### On iPhone

<p>
<img src="docs/screenshots/phone-briefing.jpg" width="24%" alt="The first officer's briefing on a phone">
<img src="docs/screenshots/phone-orders.jpg" width="24%" alt="Choosing an order on a phone">
<img src="docs/screenshots/phone-choice.jpg" width="24%" alt="A choice on a phone">
<img src="docs/screenshots/phone-refit.jpg" width="24%" alt="The refit list on a phone">
</p>

## Build

The large generated assets (skies, meshes, materials) are not in the repository. On a Mac with Xcode's command line tools and ffmpeg:

1. Bake each sky: `for l in shallows drift rim harbour; do zsh Art/Sky/bake.sh $l .; done`
2. Open the project in Unity and run **Aetherdrift > Import Skies**, then **Aetherdrift > Rebuild Slice** (this also rebuilds the films).
3. Press Play in `Assets/Aetherdrift/Scenes/Prologue.unity`, or build for iOS or macOS.

## Release

A push to `main` builds the game, publishes a release and sends it to TestFlight, once the secrets in [store/README.md](store/README.md) are set. Versions are dates: `v2026.12.24.1` is version 2026.12.24, build 26122401. [tools/bump_version.sh](tools/bump_version.sh) stamps them.

By hand, on a Mac with Unity 6000.6.12f1 and Xcode:

- `sh tools/unity_build.sh ios`, `mac` or `all` builds with Unity, baking and importing the skies first if they are missing.
- `sh tools/ios_signed.sh` makes a signed build for your own device.
- `sh tools/store_build.sh ios PROFILE` or `mac PROFILE` makes the package for the App Store. It uploads nothing.

## Where things are

- `Assets/Aetherdrift/Core`: the rules, in plain C#. Tests: `cd Tests/Core.Tests && dotnet run`.
- `Story/`: names, plots, characters, factions and the production plan. **It gives away the whole story, endings included.**
- `store/`: App Store texts and pictures, the [privacy policy](store/PRIVACY.md) and [support page](store/SUPPORT.md). The code keeps the game's working title, Aetherdrift.
- `Art`, `Audio`: the scripts that make the models, textures, skies and sound.

## Licence

[Apache 2.0](LICENSE), with the exceptions listed in [NOTICE](NOTICE).
