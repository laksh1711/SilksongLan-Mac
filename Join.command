#!/bin/sh
set -eu
cd "$(dirname "$0")"
unset SILK_LAB SILK_REDIRECTED
SILK_PRIVATE_WORLD=$(mktemp -d "${TMPDIR:-/tmp}/SilkGuest.XXXXXXXX")
SILK_PRIVATE_WORLD=$(cd "$SILK_PRIVATE_WORLD" && pwd -P)
export SILK_PRIVATE_WORLD
echo "Guest save directory $SILK_PRIVATE_WORLD"
exec ./Play.command "$@"
