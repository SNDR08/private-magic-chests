"""Read-only comparison of the original R4 server ZIP. Python 3.8+, no dependencies."""
import argparse
from hashlib import sha256
from io import BytesIO
from pathlib import Path
import sys
from zipfile import ZipFile, BadZipFile

HERE = Path(__file__).resolve().parent
SERVER = "0eb2216d4f22bbb031cc7337de9e6039a9713ab2e3009caf09939f22fd6d5194"
RUNTIME = "ebec6ae397182ed4d6d22845c4d90318a70776228009bf63851e11043b49cf75"
MOD = "kiln/mods/ashborne/"


def require(ok, message):
    if not ok:
        raise ValueError(message)


def checked(path, expected):
    data = path.read_bytes()
    require(sha256(data).hexdigest() == expected, "Unexpected SHA-256 for " + str(path))
    return ZipFile(BytesIO(data))


def verify(args):
    with checked(args.server, SERVER) as package:
        for name in ("install-amp.py", "Files.sha256"):
            local = (HERE / name).read_bytes().replace(b"\r\n", b"\n")
            require(local == package.read(name), name + " differs from the release")
        manifest = {s[66:]: s[:64] for s in package.read("Files.sha256").decode().splitlines()}
        mod = {name for name in manifest if name.startswith(MOD)}
        require(len(manifest) == 641 and len(mod) == 3, "Unexpected file count")
        for name, members in (("Server.zip", set(manifest)), ("Mod-only.zip", mod)):
            with ZipFile(BytesIO(package.read(name))) as zipfile:
                require(sorted(zipfile.namelist()) == sorted(members), name + " contents differ")
                for path in members:
                    require(sha256(zipfile.read(path)).hexdigest() == manifest[path], path)
                print(name, len(members), "verified files")
        for name in ("kiln.mod.json", "mod-icon.png"):
            data = (HERE.parent / "src" / name).read_bytes()
            if name.endswith(".json"):
                data = data.replace(b"\r\n", b"\n")
            require(sha256(data).hexdigest() == manifest[MOD + name], "Source mismatch for " + name)
        print("AMP script, manifest, mod metadata and icon match R4.")
        if args.kiln:
            with checked(args.kiln, RUNTIME) as upstream:
                for path in set(manifest) - mod:
                    require(sha256(upstream.read(path)).hexdigest() == manifest[path], path)
                print("638 runtime files match the pinned upstream Kiln ZIP.")
        else:
            print("Upstream comparison skipped. Supply --kiln to check against Kiln.")
        if args.dll:
            require(sha256(args.dll.read_bytes()).hexdigest() == manifest[MOD + "Ashborne.dll"],
                    "DLL differs. Review toolchain, build paths and code before deployment.")
            print("Supplied DLL is byte-identical to the R4 mod DLL.")
        else:
            print("Independent DLL comparison skipped. Supply --dll to compare a local build.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("server", type=Path, help="Original outer R4 server ZIP")
    parser.add_argument("--kiln", type=Path, help="Official kiln-runtime-0.2.0-dev.33.8.zip")
    parser.add_argument("--dll", type=Path, help="Independently built Ashborne.dll")
    try:
        verify(parser.parse_args())
    except (OSError, KeyError, BadZipFile, ValueError) as error:
        sys.exit("Verification failed: " + str(error))
