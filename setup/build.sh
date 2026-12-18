#!/bin/bash
# bash setup/build.sh /path/to/kiln-runtime-0.2.0-dev.33.8.zip /path/to/Private-Magic-Chests-R4-Server.zip /path/to/output
set -euo pipefail
: "${NET48:?Set NET48 to the .NET Framework 4.8 reference directory}"
root="$(cd "$(dirname "$0")/.." && pwd)"
mkdir -p "$3"
dir="$(realpath "$3")"
runtime="$(realpath "$1")"
previous="$(realpath "$2")"
cd "$root"
sdk="$(dotnet --list-sdks | awk '/^10\./{gsub(/\[|\]/,"",$2); p=$2"/"$1} END{print p}')"
compiler=(dotnet "$sdk/Roslyn/bincore/csc.dll" -nologo -noconfig -nostdlib -platform:x64 -optimize+ -target:winexe -deterministic+ -win32icon:art/ward.ico)
for lib in mscorlib System System.Core System.Windows.Forms System.Drawing System.IO.Compression System.Runtime.Serialization System.Net.Http System.Xml; do
  compiler+=("-r:$NET48/$lib.dll")
done
openssl rsa -pubin -in updater/release-01.pub -modulus -noout | python3 -c 'import sys,base64; b=bytes.fromhex(input().split("=")[1]); assert len(b)==384; print(base64.b64encode(b).decode())' > "$dir/modulus"
head -n -3 legacy/H3-files.sha256 > "$dir/runtime"
"${compiler[@]}" -resource:"$dir/modulus",modulus -resource:"$dir/runtime",runtime updater/{UpdateCore,Windows}.cs -out:"$dir/PMC-Update.exe"
helper="$(sha256sum "$dir/PMC-Update.exe" | cut -d' ' -f1)"
dotnet build src/Ashborne.csproj -c Release -o "$dir/mod" -p:UpdaterSHA256="$helper" -p:PathMap="$root=/pmc" -p:DebugType=none
python3 setup/bundle.py "$runtime" "$previous" "$dir"
opts=(-resource:"$dir/files.sha256",checksums -resource:legacy/files.sha256,original -resource:legacy/H1-files.sha256,revision1 -resource:legacy/H2-files.sha256,revision2 -resource:legacy/H3-files.sha256,revision3 -resource:"$dir/R4-files.sha256",revision4 -resource:src/mod-icon.png,mark)
"${compiler[@]}" "${opts[@]}" -resource:"$dir/update.bin",client -resource:"$dir/previous.bin",restore setup/{Install,Setup,Design}.cs -out:"$dir/Private-Magic-Chests-Update.exe"
"${compiler[@]}" "${opts[@]}" -resource:"$dir/client.bin",client setup/{Install,Setup,Design}.cs -out:"$dir/Private-Magic-Chests-Setup.exe"
python3 - "$dir" <<'PY'
import sys,zipfile,pathlib
d=pathlib.Path(sys.argv[1])
for kind in ['Setup','Update']:
    name=f'Private-Magic-Chests-{kind}.exe'
    with zipfile.ZipFile(d/f'Private-Magic-Chests-R5-Smart-{kind}.zip','w',zipfile.ZIP_DEFLATED) as z:
        z.write(d/name,name)
PY
