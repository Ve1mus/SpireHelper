#!/bin/sh
# Builds the mod and puts SpireHelper.dll/.json/.pck into workshop/content for MegaCrit's ModUploader.
# Usage: workshop/pack.sh   then   ModUploader upload -w workshop
set -eu
cd "$(dirname "$0")/.."
rm -rf workshop/build workshop/content
dotnet publish SpireHelper/SpireHelper.csproj -c Release -p:ModsPath="$PWD/workshop/build/"
mkdir -p workshop/content
cp workshop/build/SpireHelper/SpireHelper.dll workshop/build/SpireHelper/SpireHelper.json workshop/build/SpireHelper/SpireHelper.pck workshop/content/
ls -l workshop/content
