# Aetherdrift

A turn-based game of silence and salvage for iPhone and Mac, made with Unity 6000.6.12f1 and URP.

The whole voyage is here: an opening film, four chapters whose choices carry forward, and four endings, each with its own film, voices and score.

## Build

The large generated assets (skies, meshes, materials) are not in the repository. On a Mac with Xcode's command line tools and ffmpeg:

1. Bake each sky: `for l in shallows drift rim harbour; do zsh Art/Sky/bake.sh $l .; done`
2. Open the project in Unity and run **Aetherdrift > Import Skies**, then **Aetherdrift > Rebuild Slice** (this also rebuilds the films).
3. Press Play in `Assets/Aetherdrift/Scenes/Prologue.unity`, or build for iOS or macOS.

## Where things are

- `Assets/Aetherdrift/Core`: the rules, in plain C#. Tests: `cd Tests/Core.Tests && dotnet run`.
- `Story/STORY.md`: names, plots, characters and factions. `Story/PRODUCTION.md`: the plan.
- `Art`, `Audio`: the scripts that make the models, textures, skies and sound.

## Licence

[Apache 2.0](LICENSE), with the exceptions listed in [NOTICE](NOTICE).
