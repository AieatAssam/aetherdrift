# Aetherdrift

A turn-based game of silence and salvage for iPhone and Mac, made with Unity 6000.6.12f1 and URP.

In this version: the opening film, Chapter 1 and the four skies.

## Build

The large generated assets (skies, meshes, materials) are not in the repository. On a Mac with Xcode's command line tools and ffmpeg:

1. Bake each sky: `for l in shallows drift rim harbour; do zsh Art/Sky/bake.sh $l .; done`
2. Open the project in Unity and run **Aetherdrift > Import Skies**, then **Aetherdrift > Rebuild Slice**.

## Where things are

- `Assets/Aetherdrift/Core`: the rules, in plain C#. Tests are in `Tests/Core.Tests`.
- `Story/STORY.md`: names, plots, characters and factions. `Story/PRODUCTION.md`: the plan.
- `Art`, `Audio`: the scripts that make the models, textures, skies and sound.

## Licence

[Apache 2.0](LICENSE), with the exceptions listed in [NOTICE](NOTICE).
