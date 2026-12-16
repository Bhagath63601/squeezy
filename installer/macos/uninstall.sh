#!/bin/sh
set -eu

install_dir="$HOME/Applications/Squeezy.app"
if [ -L "$install_dir" ] || [ ! -d "$install_dir" ]; then
    printf '%s\n' "No ordinary Squeezy app bundle was found at $install_dir."
    exit 1
fi
resolved_parent=$(CDPATH= cd -- "$HOME/Applications" && pwd -P)
resolved_app=$(CDPATH= cd -- "$install_dir" && pwd -P)
if [ "$resolved_app" != "$resolved_parent/Squeezy.app" ]; then
    printf '%s\n' 'Refusing to remove an app outside the expected Applications directory.'
    exit 1
fi
bundle_id=$(/usr/libexec/PlistBuddy -c 'Print :CFBundleIdentifier' "$install_dir/Contents/Info.plist")
if [ "$bundle_id" != 'com.squeezy.app' ]; then
    printf '%s\n' 'The bundle is not Squeezy.'
    exit 1
fi
"$install_dir/Contents/MacOS/Squeezy" --uninstall-cleanup
if [ -L "$HOME/.local/bin/squeezy" ] && [ "$(readlink "$HOME/.local/bin/squeezy")" = "$install_dir/Contents/MacOS/squeezy-cli" ]; then
    rm -- "$HOME/.local/bin/squeezy"
fi
rm -rf -- "$install_dir"
printf '%s\n' 'Squeezy was removed. Your settings and conversion results were kept.'
