#!/bin/sh
# Builds the game with Unity, from the project root:  sh tools/unity_build.sh ios|mac|all
# Leaves an Xcode project in Builds/iOS and the Mac app in Builds/macOS. Bakes the skies first if they are missing.
# UNITY can name the editor's program; otherwise the version the project was made with is used.
set -eu
kind=${1:-all}
version=$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt)
if [ -z "${UNITY:-}" ]; then
	for app in "/Applications/Unity/Unity-$version/Unity.app" "/Applications/Unity/Hub/Editor/$version/Unity.app" /Applications/Unity/Unity.app; do
		[ -x "$app/Contents/MacOS/Unity" ] && UNITY="$app/Contents/MacOS/Unity" && break
	done
fi
test -x "${UNITY:-}" || { echo "Unity $version is not installed"; exit 1; }
mkdir -p Builds/logs
unity(){ # method, build target: Unity can fail and still exit 0, so the log has to say it worked
	log="Builds/logs/${1##*.}.log"
	"$UNITY" -batchmode -quit -projectPath "$PWD" -logFile "$log" -buildTarget "$2" -executeMethod "$1" || { tail -n 60 "$log"; exit 1; }
	[ -z "${3:-}" ] || grep -q "$3" "$log" || { tail -n 60 "$log"; exit 1; }
	echo "${1##*.}: done"
}
first=iOS; [ "$kind" != mac ] || first=StandaloneOSX
if [ ! -f Assets/Aetherdrift/Generated/Sky_harbour_front.exr ]; then
	for look in shallows drift rim harbour; do zsh Art/Sky/bake.sh $look .; done
fi
if [ -n "${CI:-}" ] || [ ! -d Assets/Aetherdrift/Generated/Meshes ]; then
	unity Aetherdrift.EditorTools.ProjectBuilder.ImportSkies $first
	unity Aetherdrift.EditorTools.ProjectBuilder.Setup $first "AETHERDRIFT SETUP OK"
fi
[ "$kind" = mac ] || unity Aetherdrift.EditorTools.ProjectBuilder.BuildIOS iOS "AETHERDRIFT BUILD OK"
[ "$kind" = ios ] || unity Aetherdrift.EditorTools.ProjectBuilder.BuildMac StandaloneOSX "AETHERDRIFT BUILD OK"
