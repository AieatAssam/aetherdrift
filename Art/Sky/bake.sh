#!/bin/zsh
# Bakes one chapter's sky: zsh Art/Sky/bake.sh <look> <project dir> [face size] [samples]
# Writes Generated/Sky_<look>_<side>.exr, and a small panorama in Art/Sky/cache that Unity uses for reflections and to hide stars behind cloud.
set -e
H=${0:A:h}; L=$1; P=$2; N=${3:-4096}; Q=${4:-1}; T=$(mktemp -d); trap "rm -rf $T" EXIT
swiftc -O $H/bake.swift -o $T/skybake
mkdir -p $P/Art/Sky/cache $P/Assets/Aetherdrift/Generated; $T/skybake $H/Sky.metal $H/looks.json $L pano $P/Art/Sky/cache/$L.f32 2048 2
for s in front back left right up down; do
  $T/skybake $H/Sky.metal $H/looks.json $L face $s $T/f $N $Q
  ffmpeg -v error -y -f rawvideo -pix_fmt gbrpf32le -s ${N}x$N -i $T/f -c:v exr -compression zip16 -format half $P/Assets/Aetherdrift/Generated/Sky_${L}_$s.exr
done
