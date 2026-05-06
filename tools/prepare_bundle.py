#!/usr/bin/env python3
import os
import shutil
from pathlib import Path
from typing import Optional


ROOT = Path(__file__).resolve().parent.parent
BUNDLE = ROOT / "bundle"
PAYLOAD = BUNDLE / "payload"
STANDALONE_APP = ROOT / "dist" / "PersistentWorldLauncher.app"
WINDOWS_EXE = ROOT / "dist-windows" / "PersistentWorldLauncherWin.exe"


def detect_windows_python() -> Optional[Path]:
    env_value = os.environ.get("WINDOWS_PYTHON_DIR")
    if env_value:
        path = Path(env_value)
        if path.exists():
            return path
    bottles_dir = Path(
        os.environ.get(
            "CROSSOVER_BOTTLES_DIR",
            str(Path.home() / "Library" / "Application Support" / "CrossOver" / "Bottles"),
        )
    )
    if bottles_dir.exists():
        for path in sorted(bottles_dir.glob("*/drive_c/Python311")):
            if path.exists():
                return path
    return None


def recreate_dir(path: Path):
    if path.exists():
        shutil.rmtree(path)
    path.mkdir(parents=True, exist_ok=True)


def copy_tree(src: Path, dst: Path):
    if dst.exists():
        shutil.rmtree(dst)
    shutil.copytree(src, dst)


def write_windows_launcher(root: Path):
    batch = root / "Launch Persistent World Launcher.bat"
    batch.write_text(
        "@echo off\r\n"
        "set ROOT=%~dp0\r\n"
        "start \"\" \"%ROOT%Python311\\pythonw.exe\" \"%ROOT%launcher\\app.py\"\r\n",
        encoding="utf-8",
    )


def main():
    recreate_dir(BUNDLE)
    PAYLOAD.mkdir(parents=True, exist_ok=True)
    windows_python = detect_windows_python()

    copy_tree(ROOT / "module" / "PersistentWorldMVP", PAYLOAD / "module" / "PersistentWorldMVP")
    copy_tree(ROOT / "server", PAYLOAD / "server")
    copy_tree(ROOT / "launcher", BUNDLE / "launcher")
    if STANDALONE_APP.exists():
        copy_tree(STANDALONE_APP, BUNDLE / "PersistentWorldLauncher.app")
    if windows_python and windows_python.exists():
        windows_bundle = BUNDLE / "PersistentWorldLauncher-Windows"
        recreate_dir(windows_bundle)
        copy_tree(ROOT / "launcher", windows_bundle / "launcher")
        copy_tree(PAYLOAD, windows_bundle / "payload")
        copy_tree(windows_python, windows_bundle / "Python311")
        write_windows_launcher(windows_bundle)
        if WINDOWS_EXE.exists():
            shutil.copy2(WINDOWS_EXE, windows_bundle / "PersistentWorldLauncher.exe")

    readme = BUNDLE / "README.txt"
    readme.write_text(
        "Persistent World Bundle\n\n"
        "Fastest path without Python:\n"
        "1. Open PersistentWorldLauncher.app\n"
        "2. Host: Use Local IP -> Create Server -> Install + Launch Host\n"
        "3. Friend: open the app -> Install And Join Server\n\n"
        "Windows portable path without installing Python:\n"
        "1. Preferred: open PersistentWorldLauncher-Windows/PersistentWorldLauncher.exe\n"
        "2. Fallback: open PersistentWorldLauncher-Windows/Launch Persistent World Launcher.bat\n"
        "2. Host or Join from the same launcher screens\n\n"
        "Host flow:\n"
        "1. Open bundle/launcher/app.py with Python 3.\n"
        "2. Use Host -> Use Local IP.\n"
        "3. Click Create Server.\n"
        "4. Click Install + Launch Host.\n\n"
        "Join flow:\n"
        "1. Open bundle/launcher/app.py with Python 3.\n"
        "2. Use Join and confirm the server URL.\n"
        "3. Click Install + Connect.\n\n"
        "Friend setup:\n"
        "- Friends -> Generate Friend Pack creates a ready-to-send folder and zip.\n"
        "- A friend pack opens with a one-click Install And Join flow.\n"
        "- Friends -> Export Friend Profile saves only the profile JSON.\n",
        encoding="utf-8",
    )
    print(f"Prepared bundle at: {BUNDLE}")


if __name__ == "__main__":
    main()
