#!/bin/sh
# Stamp the game with version YYYY.M.D.N, where N restarts at 1 each day (the same scheme as cyber-race).
# With no argument the next N comes from the build number in ProjectSettings.asset; CI passes the release version instead.
# Apple allows at most three integers per field, so iOS and macOS get YYYY.M.D plus build YYMMDDNN: a Mac build number
# may never repeat or go down, even under a newer version. Caps at 99 builds a day.
set -eu
cd "$(dirname "$0")/.."
file=ProjectSettings/ProjectSettings.asset
if [ $# -gt 0 ]; then
    full=$1
else
    today=$(date +%Y.%-m.%-d)
    last=$(perl -0ne 'print $1 if /^  buildNumber:\n(?:    .*\n)*?    iPhone: (\d+)/m' "$file")
    n=1
    [ "${last%??}" = "$(date +%y%m%d)" ] && n=$(($(printf '%s' "${last#??????}" | sed 's/^0//') + 1))
    full="$today.$n"
fi
echo "$full" | grep -Eq '^20[0-9]{2}\.([1-9]|1[0-2])\.([1-9]|[12][0-9]|3[01])\.([1-9]|[1-9][0-9])$' || { echo "bad version: $full" >&2; exit 1; }
IFS=. read -r y m d n <<EOF
$full
EOF
today="$y.$m.$d" code=$(printf '%02d%02d%02d%02d' $((y - 2000)) "$m" "$d" "$n")
export today code
# "iPhone:" also heads other settings in this file, so only the buildNumber block is touched.
perl -0pi -e '
  s/^(  bundleVersion: ).*$/$1$ENV{today}/m;
  s/^(  buildNumber:\n)((?:    .*\n)+)/my ($h, $b) = ($1, $2); $b =~ s{^(    (?:iPhone|Standalone): ).*$}{$1$ENV{code}}mg; $h.$b/me;
' "$file"
grep -q "^  bundleVersion: $today\$" "$file" && [ "$(grep -c "^    \(iPhone\|Standalone\): $code\$" "$file")" = 2 ] || { echo "version not written" >&2; exit 1; }
echo "$full"
