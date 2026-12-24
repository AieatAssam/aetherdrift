#!/bin/sh
# App Store builds, from the project root:  sh tools/store_build.sh ios|mac PROFILE
# PROFILE is the App Store provisioning profile for that platform. Leaves Builds/store/the-quiet-dark.ipa or .pkg, signed
# and ready for `xcrun altool --upload-package`. Uploads nothing itself.
# Uses the Unity build in Builds/ and makes it first if it is missing.
# The team and identities come from the keychain, so neither is written into the repo; on GitHub they are masked in the log.
set -eu
kind=$1 profile=$2
export DEVELOPER_DIR="${DEVELOPER_DIR:-/Applications/Xcode.app/Contents/Developer}"
out="$PWD/Builds/store"
here="$PWD"
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
test -f "$profile" || { echo "No profile at $profile"; exit 1; }

security cms -D -i "$profile" > "$tmp/profile.plist" 2>/dev/null
field(){ plutil -extract "$1" raw "$tmp/profile.plist"; }
team=$(field TeamIdentifier.0) name=$(field Name) uuid=$(field UUID)
[ -z "${GITHUB_ACTIONS:-}" ] || echo "::add-mask::$team"
# Identities by hash: their names hold the owner and the team.
identity(){ security find-identity -v | awk -v n="\"$1:" 'index($0,n){print $2; exit}'; }
app_id=$(identity "Apple Distribution")
test -n "$app_id" || { echo "No Apple Distribution certificate in the keychain"; exit 1; }
rm -rf "$out/$kind"
mkdir -p "$out/$kind"

case $kind in
ios)
	bundle=$(field Entitlements.application-identifier); bundle=${bundle#*.}
	for d in "$HOME/Library/Developer/Xcode/UserData/Provisioning Profiles" "$HOME/Library/MobileDevice/Provisioning Profiles"; do
		mkdir -p "$d"; cp "$profile" "$d/$uuid.mobileprovision"
	done
	[ -d Builds/iOS/Unity-iPhone.xcodeproj ] || sh tools/unity_build.sh ios
	cd Builds/iOS
	# The profile goes in as APP_PROFILE because only the app target may have one; the frameworks beside it may not.
	xcodebuild -quiet -project Unity-iPhone.xcodeproj -scheme Unity-iPhone -configuration Release \
		-destination 'generic/platform=iOS' -derivedDataPath "$out/ios/derived" -archivePath "$out/ios/game.xcarchive" \
		CODE_SIGN_STYLE=Manual CODE_SIGN_IDENTITY="$app_id" APP_PROFILE="$uuid" DEVELOPMENT_TEAM="$team" archive
	opt="$tmp/options.plist"
	plutil -create xml1 "$opt"
	plutil -insert method -string app-store-connect "$opt"
	plutil -insert signingStyle -string manual "$opt"
	plutil -insert signingCertificate -string "$app_id" "$opt"
	plutil -insert teamID -string "$team" "$opt"
	plutil -insert manageAppVersionAndBuildNumber -bool false "$opt"
	plutil -insert provisioningProfiles -dictionary "$opt"
	/usr/libexec/PlistBuddy -c "Add :provisioningProfiles:$bundle string $name" "$opt"
	xcodebuild -quiet -exportArchive -archivePath "$out/ios/game.xcarchive" -exportOptionsPlist "$opt" -exportPath "$out/ios/ipa"
	mv "$out"/ios/ipa/*.ipa "$out/the-quiet-dark.ipa"
	rm -rf "$out/ios"
	echo "Built Builds/store/the-quiet-dark.ipa";;
mac)
	pkg_id=$(identity "3rd Party Mac Developer Installer")
	test -n "$pkg_id" || { echo "No Mac installer certificate in the keychain"; exit 1; }
	[ -d "Builds/macOS/The Quiet Dark.app" ] || sh tools/unity_build.sh mac
	app="$out/mac/The Quiet Dark.app"
	ditto "Builds/macOS/The Quiet Dark.app" "$app"
	# The store asks for the sandbox. TestFlight and the store also look for the two identifiers.
	ent="$tmp/entitlements.plist"
	cp "$here/tools/mac.entitlements" "$ent"
	/usr/libexec/PlistBuddy -c "Add :com.apple.security.app-sandbox bool true" \
		-c "Add :com.apple.application-identifier string $(field 'Entitlements.com\.apple\.application-identifier')" \
		-c "Add :com.apple.developer.team-identifier string $team" "$ent"
	cp "$profile" "$app/Contents/embedded.provisionprofile"
	/usr/libexec/PlistBuddy -c "Add :ITSAppUsesNonExemptEncryption bool false" "$app/Contents/Info.plist"
	chmod -R a+rX "$app" # the store rejects files other users cannot read, such as a profile saved privately
	xattr -cr "$app" # a downloaded profile carries a quarantine flag, which the store rejects
	find "$app/Contents" \( -name '*.dylib' -o -name '*.bundle' -o -name '*.framework' \) -prune -exec codesign --force --timestamp --sign "$app_id" {} \;
	codesign --force --timestamp --entitlements "$ent" --sign "$app_id" "$app"
	codesign --verify --deep --strict "$app"
	productbuild --component "$app" /Applications --sign "$pkg_id" "$out/the-quiet-dark.pkg"
	pkgutil --check-signature "$out/the-quiet-dark.pkg" > /dev/null
	rm -rf "$out/mac"
	echo "Built Builds/store/the-quiet-dark.pkg";;
*) echo "usage: store_build.sh ios|mac PROFILE"; exit 2;;
esac
