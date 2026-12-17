#!/bin/bash
set -euo pipefail
: "${NET48:?Microsoft .NET Framework 4.8 reference directory required}"
src="$(cd "$(dirname "$0")" && pwd)"
dir="$(realpath "$1")"
opts=(-noconfig -nostdlib -platform:x64 -optimize+ -target:winexe -resource:"$dir/files.sha256",checksums -resource:"$src/../legacy/files.sha256",original -resource:"$src/../legacy/H1-files.sha256",revision1 -resource:"$src/../legacy/H2-files.sha256",revision2 -resource:"$src/../legacy/H3-files.sha256",revision3 -win32icon:"$src/../art/ward.ico" -resource:"$src/../src/mod-icon.png",mark)
for lib in mscorlib System System.Core System.Windows.Forms System.Drawing System.IO.Compression;do
 opts+=("-r:$NET48/$lib.dll")
done
mcs "${opts[@]}" -resource:"$dir/update.bin",client -resource:"$dir/previous.bin",restore "$src"/{Install,Setup,Design}.cs -out:"$dir/Private-Magic-Chests-Update.exe"
mcs "${opts[@]}" -resource:"$dir/client.bin",client "$src"/{Install,Setup,Design}.cs -out:"$dir/Private-Magic-Chests-Setup.exe"
