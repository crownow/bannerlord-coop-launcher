#!/usr/bin/env python3
import json
import os
import platform
import shutil
import socket
import subprocess
import sys
import uuid
import zipfile
from pathlib import Path
from typing import List, Optional
from tkinter import BOTH, END, LEFT, RIGHT, X, Button, Entry, Frame, Label, LabelFrame, StringVar, Text, Tk, filedialog, messagebox
from tkinter import ttk


APP_TITLE = "Persistent World Launcher"
DEFAULT_CONFIG = {
    "game_dir": "",
    "server_base_url": "http://127.0.0.1:8787",
    "player_key": "",
    "display_name": "Player1",
    "lord_name": "Player1",
    "clan_name": "House Player1",
    "culture": "empire",
    "company_name": "CompanyA",
    "player_role": "marshal",
    "pack_mode": "",
}


def is_frozen() -> bool:
    return bool(getattr(sys, "frozen", False))


def app_root_dir() -> Path:
    exe = Path(sys.executable).resolve()
    if is_frozen() and exe.suffix == "" and ".app/Contents/MacOS/" in str(exe):
        return exe.parents[2]
    return exe.parent


def runtime_root() -> Path:
    if is_frozen():
        return Path(getattr(sys, "_MEIPASS"))
    return Path(__file__).resolve().parent.parent


def repo_root_from_launcher() -> Path:
    return runtime_root()


def launcher_dir() -> Path:
    if is_frozen():
        if str(app_root_dir()).endswith(".app"):
            return app_root_dir().parent
        return app_root_dir()
    return Path(__file__).resolve().parent


def payload_root() -> Path:
    candidate = launcher_dir().parent / "bundle" / "payload"
    if candidate.exists():
        return candidate
    candidate = launcher_dir().parent / "payload"
    if candidate.exists():
        return candidate
    return repo_root_from_launcher()


def source_module_dir() -> Path:
    payload = payload_root()
    bundled = payload / "module" / "PersistentWorldMVP"
    if bundled.exists():
        return bundled
    return repo_root_from_launcher() / "module" / "PersistentWorldMVP"


def source_server_script() -> Path:
    payload = payload_root()
    bundled = payload / "server" / "src" / "server.py"
    if bundled.exists():
        return bundled
    return repo_root_from_launcher() / "server" / "src" / "server.py"


def state_path() -> Path:
    return launcher_dir() / "launcher_state.json"


def load_state() -> dict:
    path = state_path()
    if not path.exists():
        embedded = runtime_root() / "launcher_state.json"
        if embedded.exists():
            try:
                data = json.loads(embedded.read_text(encoding="utf-8"))
                merged = dict(DEFAULT_CONFIG)
                merged.update(data)
                return merged
            except Exception:
                pass
        return dict(DEFAULT_CONFIG)
    try:
        data = json.loads(path.read_text(encoding="utf-8"))
    except Exception:
        return dict(DEFAULT_CONFIG)
    merged = dict(DEFAULT_CONFIG)
    merged.update(data)
    return merged


def save_state(data: dict) -> None:
    state_path().write_text(json.dumps(data, indent=2, ensure_ascii=False), encoding="utf-8")


def launcher_profile_payload(profile: dict) -> dict:
    return {
        "serverBaseUrl": profile["server_base_url"],
        "playerKey": profile["player_key"] or profile["display_name"],
        "displayName": profile["display_name"],
        "lordName": profile["lord_name"],
        "clanName": profile["clan_name"],
        "culture": profile["culture"],
        "companyName": profile["company_name"],
        "playerRole": profile["player_role"],
    }


def detect_game_dir_candidates() -> List[Path]:
    candidates = []
    home = Path.home()
    candidates.extend([
        home / "Library" / "Application Support" / "CrossOver" / "Bottles",
        home / ".local" / "share" / "Steam" / "steamapps" / "common",
    ])
    for drive in ["C", "D", "E", "F", "G"]:
        candidates.extend([
            Path(f"{drive}:/Program Files (x86)/Steam/steamapps/common"),
            Path(f"{drive}:/Program Files/Steam/steamapps/common"),
            Path(f"{drive}:/SteamLibrary/steamapps/common"),
            Path(f"{drive}:/Games/SteamLibrary/steamapps/common"),
        ])
    results = []
    for base in candidates:
        if not base.exists():
            continue
        if base.name == "Bottles":
            for path in base.glob("*/drive_c/Program Files (x86)/Steam/steamapps/common/Mount & Blade II Bannerlord"):
                results.append(path)
        else:
            path = base / "Mount & Blade II Bannerlord"
            if path.exists():
                results.append(path)
    return results


def detect_local_ip() -> str:
    try:
        sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
        sock.connect(("8.8.8.8", 80))
        ip = sock.getsockname()[0]
        sock.close()
        return ip
    except Exception:
        return "127.0.0.1"


def detect_crossover_wine() -> Optional[Path]:
    env_value = os.environ.get("CROSSOVER_WINE_BIN")
    if env_value:
        path = Path(env_value)
        if path.exists():
            return path
    candidates = [
        Path("/Applications/CrossOver.app/Contents/SharedSupport/CrossOver/bin/wine"),
        Path("/Applications/CrossOver.app/Contents/SharedSupport/CrossOver/bin/wine64"),
        Path("/Applications/CrossOver Preview.app/Contents/SharedSupport/CrossOver/bin/wine"),
        Path("/Applications/CrossOver Preview.app/Contents/SharedSupport/CrossOver/bin/wine64"),
    ]
    for path in candidates:
        if path.exists():
            return path
    return None


def target_module_dir(game_dir: Path) -> Path:
    return game_dir / "Modules" / "PersistentWorldMVP"


def target_config_path(game_dir: Path) -> Path:
    return target_module_dir(game_dir) / "ModuleData" / "persistent-world-config.json"


def target_exe_path(game_dir: Path) -> Path:
    for name in ("Bannerlord.exe", "Bannerlord.Native.exe"):
        path = game_dir / "bin" / "Win64_Shipping_Client" / name
        if path.exists():
            return path
    return game_dir / "bin" / "Win64_Shipping_Client" / "Bannerlord.exe"


def write_profile_config(game_dir: Path, profile: dict) -> Path:
    config = launcher_profile_payload(profile)
    path = target_config_path(game_dir)
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(config, indent=2, ensure_ascii=False), encoding="utf-8")
    return path


def install_module(game_dir: Path, profile: dict) -> Path:
    module_src = source_module_dir()
    if not module_src.exists():
        raise FileNotFoundError(f"Module source not found: {module_src}")
    module_dst = target_module_dir(game_dir)
    if module_dst.exists():
        shutil.rmtree(module_dst)
    module_dst.parent.mkdir(parents=True, exist_ok=True)
    shutil.copytree(module_src, module_dst)
    write_profile_config(game_dir, profile)
    return module_dst


def export_friend_profile(destination: Path, profile: dict) -> Path:
    payload = launcher_profile_payload(profile)
    destination.write_text(json.dumps(payload, indent=2, ensure_ascii=False), encoding="utf-8")
    return destination


def bundle_root() -> Path:
    if is_frozen():
        return launcher_dir()
    candidate = repo_root_from_launcher() / "bundle"
    if candidate.exists():
        return candidate
    return repo_root_from_launcher()


def export_invite_file(destination: Path, profile: dict) -> Path:
    invite = {
        "kind": "persistent-world-invite",
        "serverBaseUrl": profile["server_base_url"],
        "companyName": profile["company_name"],
        "playerRole": profile["player_role"],
        "culture": profile["culture"],
        "suggestedLordName": profile["lord_name"],
        "suggestedClanName": profile["clan_name"],
    }
    destination.write_text(json.dumps(invite, indent=2, ensure_ascii=False), encoding="utf-8")
    return destination


def friend_pack_readme(profile: dict) -> str:
    server_url = profile["server_base_url"]
    return (
        "Persistent World Friend Pack\n\n"
        "This pack already includes:\n"
        "- the launcher\n"
        "- a macOS app launcher\n"
        "- a Windows launcher exe\n"
        "- a Windows portable launcher fallback\n"
        "- the PersistentWorldMVP module payload\n"
        "- your server address\n"
        "- your prefilled player profile\n\n"
        "What your friend should do:\n"
        "1. On macOS, open PersistentWorldLauncher.app.\n"
        "2. On Windows, first try PersistentWorldLauncher-Windows/PersistentWorldLauncher.exe.\n"
        "3. If Windows blocks it or it fails to launch, use PersistentWorldLauncher-Windows/Launch Persistent World Launcher.bat.\n"
        "4. Press Install And Join Server.\n"
        "5. If the game folder is not found automatically, choose it once.\n\n"
        f"Server address: {server_url}\n"
        f"Company: {profile['company_name']}\n"
        f"Suggested role: {profile['player_role']}\n\n"
        "Important:\n"
        "- each friend should keep a unique Display Name\n"
        "- each friend should keep a unique Lord Name\n"
        "- the launcher will save their profile automatically\n"
    )


def create_friend_pack(destination_dir: Path, profile: dict) -> Path:
    src_bundle = bundle_root()
    if not src_bundle.exists():
        raise FileNotFoundError(f"Bundle source not found: {src_bundle}")

    folder_name = f"PersistentWorld-FriendPack-{profile['display_name'] or 'Player'}"
    pack_dir = destination_dir / folder_name
    if pack_dir.exists():
        shutil.rmtree(pack_dir)
    shutil.copytree(src_bundle, pack_dir)

    profile_payload = launcher_profile_payload(profile)
    profile_path = pack_dir / "friend-profile.json"
    profile_path.write_text(json.dumps(profile_payload, indent=2, ensure_ascii=False), encoding="utf-8")

    launcher_state = dict(DEFAULT_CONFIG)
    launcher_state.update(
        {
            "server_base_url": profile["server_base_url"],
            "player_key": profile_payload["playerKey"],
            "display_name": profile_payload["displayName"],
            "lord_name": profile_payload["lordName"],
            "clan_name": profile_payload["clanName"],
            "culture": profile_payload["culture"],
            "company_name": profile_payload["companyName"],
            "player_role": profile_payload["playerRole"],
            "pack_mode": "friend",
        }
    )
    (pack_dir / "launcher" / "launcher_state.json").write_text(
        json.dumps(launcher_state, indent=2, ensure_ascii=False),
        encoding="utf-8",
    )
    (pack_dir / "START-HERE.txt").write_text(friend_pack_readme(profile), encoding="utf-8")
    return pack_dir


def zip_directory(source_dir: Path, zip_path: Path) -> Path:
    if zip_path.exists():
        zip_path.unlink()
    with zipfile.ZipFile(zip_path, "w", compression=zipfile.ZIP_DEFLATED) as archive:
        for path in source_dir.rglob("*"):
            archive.write(path, path.relative_to(source_dir.parent))
    return zip_path


def try_parse_crossover_bottle(game_dir: Path) -> Optional[str]:
    parts = list(game_dir.parts)
    if "Bottles" not in parts or "drive_c" not in parts:
        return None
    bottle_index = parts.index("Bottles") + 1
    if bottle_index >= len(parts):
        return None
    return parts[bottle_index]


def launch_game(game_dir: Path, log) -> None:
    exe = target_exe_path(game_dir)
    if not exe.exists():
        raise FileNotFoundError(f"Game executable not found: {exe}")

    bottle = try_parse_crossover_bottle(game_dir)
    if bottle:
        wine = detect_crossover_wine()
        if wine is None:
            raise FileNotFoundError("CrossOver wine binary not found.")
        windows_exe = str(exe).replace("/Users", "Z:\\Users").replace("/", "\\")
        cmd = [str(wine), "--bottle", bottle, windows_exe]
        subprocess.Popen(cmd)
        log(f"Launched through CrossOver bottle '{bottle}'.")
        return

    if platform.system() == "Windows":
        subprocess.Popen([str(exe)])
        log("Launched native Windows Bannerlord.")
        return

    raise RuntimeError("Unsupported launch environment. Set a CrossOver bottle path or run on Windows.")


def start_server_process(log) -> subprocess.Popen:
    server_script = source_server_script()
    if not server_script.exists():
        raise FileNotFoundError(f"Server script not found: {server_script}")
    process = subprocess.Popen([sys.executable, str(server_script)], cwd=str(server_script.parent.parent))
    log(f"Started server from {server_script}.")
    return process


class LauncherApp:
    def __init__(self, root: Tk):
        self.root = root
        self.root.title(APP_TITLE)
        self.root.geometry("1080x820")
        self.root.minsize(980, 760)
        self.server_process = None
        self.state = load_state()
        self.vars = {key: StringVar(value=str(value)) for key, value in self.state.items()}
        self.log_widget = None
        self.local_ip_var = StringVar(value=detect_local_ip())
        self.status_var = StringVar(value="Ready")
        self.configure_styles()
        self.build_ui()

    def configure_styles(self):
        style = ttk.Style()
        try:
            style.theme_use("clam")
        except Exception:
            pass
        style.configure("Hero.TLabel", font=("Helvetica", 20, "bold"))
        style.configure("SubHero.TLabel", font=("Helvetica", 10))
        style.configure("Section.TLabelframe", padding=8)
        style.configure("Section.TLabelframe.Label", font=("Helvetica", 11, "bold"))
        style.configure("Action.TButton", padding=(10, 7))

    def build_ui(self):
        main = Frame(self.root)
        main.pack(fill=BOTH, expand=True, padx=12, pady=12)

        hero = ttk.Frame(main)
        hero.pack(fill=X, pady=(0, 10))
        ttk.Label(hero, text="Persistent World Command Center", style="Hero.TLabel").pack(anchor="w")
        ttk.Label(
            hero,
            text="Install the mod, host or join a shared campaign, and generate a ready-to-send friend pack from one place.",
            style="SubHero.TLabel",
        ).pack(anchor="w", pady=(2, 0))

        quick = ttk.LabelFrame(main, text="Quick Start", style="Section.TLabelframe")
        quick.pack(fill=X, pady=6)
        ttk.Label(
            quick,
            text=(
                "Host: choose Host -> Use Local IP -> Create Server -> Install + Launch Host.\n"
                "Friend: send them a generated friend pack, then they open Join -> Install + Connect."
            ),
            justify="left",
        ).pack(fill=X, padx=6, pady=4)

        if self.is_friend_pack_mode():
            friend_box = ttk.LabelFrame(main, text="Friend Pack One-Click Start", style="Section.TLabelframe")
            friend_box.pack(fill=X, pady=6)
            ttk.Label(
                friend_box,
                text=(
                    "This launcher was opened from a ready-made friend pack.\n"
                    "Pick the Bannerlord folder if needed, then press the big button below."
                ),
                justify="left",
            ).pack(fill=X, padx=6, pady=4)
            ttk.Button(
                friend_box,
                text="Install And Join Server",
                style="Action.TButton",
                command=self.one_click_friend_join_clicked,
            ).pack(anchor="w", padx=6, pady=(0, 6))

        profile_box = LabelFrame(main, text="Player Profile")
        profile_box.pack(fill=X, pady=6)
        for label, key in [
            ("Player Key", "player_key"),
            ("Display Name", "display_name"),
            ("Lord Name", "lord_name"),
            ("Clan Name", "clan_name"),
            ("Culture", "culture"),
            ("Company", "company_name"),
            ("Role", "player_role"),
        ]:
            self.add_row(profile_box, label, key)

        notebook = ttk.Notebook(main)
        notebook.pack(fill=BOTH, expand=True, pady=6)

        overview_tab = Frame(notebook)
        host_tab = Frame(notebook)
        join_tab = Frame(notebook)
        friends_tab = Frame(notebook)
        install_tab = Frame(notebook)

        notebook.add(overview_tab, text="Overview")
        notebook.add(host_tab, text="Host")
        notebook.add(join_tab, text="Join")
        notebook.add(friends_tab, text="Friends")
        notebook.add(install_tab, text="Install")

        self.build_overview_tab(overview_tab)
        self.build_host_tab(host_tab)
        self.build_join_tab(join_tab)
        self.build_friends_tab(friends_tab)
        self.build_install_tab(install_tab)

        log_box = LabelFrame(main, text="Log")
        log_box.pack(fill=BOTH, expand=True, pady=6)
        self.log_widget = Text(log_box, height=12, wrap="word")
        self.log_widget.pack(fill=BOTH, expand=True, padx=6, pady=6)

        footer = ttk.Frame(main)
        footer.pack(fill=X, pady=(6, 0))
        ttk.Label(footer, textvariable=self.status_var).pack(side=LEFT)
        ttk.Label(footer, textvariable=self.local_ip_var).pack(side=RIGHT)

        self.log(f"Launcher ready. Module source: {source_module_dir()}")
        self.log(f"Server source: {source_server_script()}")
        self.set_status("Ready")

    def add_row(self, parent, label_text, key, browse=False, detect=False):
        row = Frame(parent)
        row.pack(fill=X, pady=2)
        Label(row, text=label_text, width=14, anchor="w").pack(side=LEFT)
        Entry(row, textvariable=self.vars[key]).pack(side=LEFT, fill=X, expand=True)
        if browse:
            Button(row, text="Browse", command=self.browse_game_dir).pack(side=RIGHT, padx=2)
        if detect:
            Button(row, text="Detect", command=self.detect_game_dir).pack(side=RIGHT, padx=2)

    def build_host_tab(self, parent):
        box = LabelFrame(parent, text="Create Server")
        box.pack(fill=X, padx=6, pady=6)
        self.add_row(box, "Server URL", "server_base_url")

        host_ip = self.local_ip_var.get()
        hint = Label(box, text=f"Local IP: {host_ip}    Example: http://{host_ip}:8787", anchor="w", justify="left")
        hint.pack(fill=X, padx=6, pady=4)

        actions = Frame(box)
        actions.pack(fill=X, padx=6, pady=6)
        ttk.Button(actions, text="Use Localhost", style="Action.TButton", command=lambda: self.vars["server_base_url"].set("http://127.0.0.1:8787")).pack(side=LEFT, padx=4)
        ttk.Button(actions, text="Use Local IP", style="Action.TButton", command=self.use_local_ip_clicked).pack(side=LEFT, padx=4)
        ttk.Button(actions, text="Copy Server Address", style="Action.TButton", command=self.copy_server_address_clicked).pack(side=LEFT, padx=4)
        ttk.Button(actions, text="Save Profile", style="Action.TButton", command=self.save_profile).pack(side=LEFT, padx=4)
        ttk.Button(actions, text="Create Server", style="Action.TButton", command=self.start_server_clicked).pack(side=LEFT, padx=4)
        ttk.Button(actions, text="Install + Launch Host", style="Action.TButton", command=self.host_launch_clicked).pack(side=LEFT, padx=4)

    def build_overview_tab(self, parent):
        hero = ttk.LabelFrame(parent, text="Start Here", style="Section.TLabelframe")
        hero.pack(fill=X, padx=6, pady=6)
        ttk.Label(
            hero,
            text=(
                "Use Host if you want to run the campaign server.\n"
                "Use Join if a friend is hosting.\n"
                "Use Friends to generate an invite or a full friend pack.\n"
                "Use Install if you only want to install or update the mod."
            ),
            justify="left",
        ).pack(fill=X, padx=6, pady=6)

        actions = ttk.Frame(hero)
        actions.pack(fill=X, padx=6, pady=(0, 6))
        ttk.Button(actions, text="Host A Campaign", style="Action.TButton", command=self.host_launch_clicked).pack(side=LEFT, padx=4)
        ttk.Button(actions, text="Join Friend", style="Action.TButton", command=self.join_launch_clicked).pack(side=LEFT, padx=4)
        ttk.Button(actions, text="Generate Friend Pack", style="Action.TButton", command=self.generate_friend_pack_clicked).pack(side=LEFT, padx=4)
        ttk.Button(actions, text="Install / Update Mod", style="Action.TButton", command=self.install_clicked).pack(side=LEFT, padx=4)

        checklist = ttk.LabelFrame(parent, text="Checklist", style="Section.TLabelframe")
        checklist.pack(fill=X, padx=6, pady=6)
        ttk.Label(
            checklist,
            text=(
                "1. Make sure Bannerlord is installed.\n"
                "2. Let the launcher auto-detect the game folder, or choose it once.\n"
                "3. Fill in your player profile.\n"
                "4. Host: start the server first. Join: import invite or paste the server URL.\n"
                "5. Launch the game through the launcher so the mod and config are installed automatically."
            ),
            justify="left",
        ).pack(fill=X, padx=6, pady=6)

    def build_join_tab(self, parent):
        box = LabelFrame(parent, text="Connect To Server")
        box.pack(fill=X, padx=6, pady=6)
        self.add_row(box, "Server URL", "server_base_url")

        hint = Label(box, text="Enter host IP like http://192.168.1.50:8787", anchor="w", justify="left")
        hint.pack(fill=X, padx=6, pady=4)

        actions = Frame(box)
        actions.pack(fill=X, padx=6, pady=6)
        ttk.Button(actions, text="Save Profile", style="Action.TButton", command=self.save_profile).pack(side=LEFT, padx=4)
        ttk.Button(actions, text="Import Invite File", style="Action.TButton", command=self.import_invite_clicked).pack(side=LEFT, padx=4)
        ttk.Button(actions, text="Install + Connect", style="Action.TButton", command=self.join_launch_clicked).pack(side=LEFT, padx=4)

    def build_friends_tab(self, parent):
        box = LabelFrame(parent, text="Friends")
        box.pack(fill=X, padx=6, pady=6)

        hint = Label(
            box,
            text="Export a ready profile for a friend or import one they sent back. Each friend should have their own Display Name, Lord Name and Role.",
            anchor="w",
            justify="left",
            wraplength=720,
        )
        hint.pack(fill=X, padx=6, pady=4)

        actions = Frame(box)
        actions.pack(fill=X, padx=6, pady=6)
        ttk.Button(actions, text="Import Profile", style="Action.TButton", command=self.import_profile_clicked).pack(side=LEFT, padx=4)
        ttk.Button(actions, text="Export Friend Profile", style="Action.TButton", command=self.export_profile_clicked).pack(side=LEFT, padx=4)
        ttk.Button(actions, text="Generate Invite File", style="Action.TButton", command=self.generate_invite_clicked).pack(side=LEFT, padx=4)
        ttk.Button(actions, text="Generate Friend Pack", style="Action.TButton", command=self.generate_friend_pack_clicked).pack(side=LEFT, padx=4)
        ttk.Button(actions, text="Save Profile", style="Action.TButton", command=self.save_profile).pack(side=LEFT, padx=4)

        helper = LabelFrame(parent, text="Friend Pack")
        helper.pack(fill=X, padx=6, pady=6)
        Label(
            helper,
            text=(
                "Friend Pack builds a ready-to-send folder with the launcher, payload, profile, server address and a START-HERE guide. "
                "Your friend can unpack it and launch without editing JSON by hand."
            ),
            anchor="w",
            justify="left",
            wraplength=720,
        ).pack(fill=X, padx=6, pady=6)

    def build_install_tab(self, parent):
        install_box = LabelFrame(parent, text="Install / Update Mod")
        install_box.pack(fill=X, padx=6, pady=6)
        self.add_row(install_box, "Game Dir", "game_dir", browse=True, detect=True)

        hint = Label(
            install_box,
            text="This installs PersistentWorldMVP into Bannerlord/Modules and writes the player's config automatically.",
            anchor="w",
            justify="left",
            wraplength=720,
        )
        hint.pack(fill=X, padx=6, pady=4)

        actions = Frame(install_box)
        actions.pack(fill=X, padx=6, pady=6)
        ttk.Button(actions, text="Save Profile", style="Action.TButton", command=self.save_profile).pack(side=LEFT, padx=4)
        ttk.Button(actions, text="Install / Update Mod", style="Action.TButton", command=self.install_clicked).pack(side=LEFT, padx=4)
        ttk.Button(actions, text="Launch Game Only", style="Action.TButton", command=self.launch_game_clicked).pack(side=LEFT, padx=4)

    def log(self, message: str):
        if self.log_widget is None:
            return
        self.log_widget.insert(END, message + "\n")
        self.log_widget.see(END)

    def set_status(self, message: str):
        self.status_var.set(f"Status: {message}")

    def current_profile(self) -> dict:
        data = {key: var.get().strip() for key, var in self.vars.items()}
        if not data["player_key"]:
            data["player_key"] = str(uuid.uuid4())
            self.vars["player_key"].set(data["player_key"])
        return data

    def is_friend_pack_mode(self) -> bool:
        return self.vars["pack_mode"].get().strip() == "friend"

    def save_profile(self):
        data = self.current_profile()
        save_state(data)
        self.log("Saved launcher profile.")
        self.set_status("Profile saved")
        messagebox.showinfo(APP_TITLE, "Profile saved.")

    def browse_game_dir(self):
        path = filedialog.askdirectory(title="Select Bannerlord Game Directory")
        if path:
            self.vars["game_dir"].set(path)

    def detect_game_dir(self):
        candidates = detect_game_dir_candidates()
        if not candidates:
            messagebox.showwarning(APP_TITLE, "No Bannerlord installation was detected automatically.")
            return
        self.vars["game_dir"].set(str(candidates[0]))
        self.log(f"Detected game dir: {candidates[0]}")
        self.set_status("Game directory detected")

    def use_local_ip_clicked(self):
        server_url = f"http://{detect_local_ip()}:8787"
        self.vars["server_base_url"].set(server_url)
        self.local_ip_var.set(detect_local_ip())
        self.set_status(f"Server URL set to {server_url}")

    def copy_server_address_clicked(self):
        server_url = self.vars["server_base_url"].get().strip()
        self.root.clipboard_clear()
        self.root.clipboard_append(server_url)
        self.root.update()
        self.log(f"Copied server address: {server_url}")
        self.set_status("Server address copied to clipboard")
        messagebox.showinfo(APP_TITLE, f"Copied:\n{server_url}")

    def require_game_dir(self) -> Path:
        game_dir = Path(self.vars["game_dir"].get().strip())
        if not game_dir.exists():
            raise FileNotFoundError("Game directory does not exist.")
        return game_dir

    def ensure_game_dir_or_prompt(self) -> Path:
        raw = self.vars["game_dir"].get().strip()
        if raw and Path(raw).exists():
            return Path(raw)
        candidates = detect_game_dir_candidates()
        if candidates:
            self.vars["game_dir"].set(str(candidates[0]))
            self.log(f"Auto-detected game dir: {candidates[0]}")
            return candidates[0]
        path = filedialog.askdirectory(title="Select Bannerlord Game Directory")
        if not path:
            raise FileNotFoundError("Bannerlord game directory was not selected.")
        self.vars["game_dir"].set(path)
        return Path(path)

    def install_clicked(self):
        try:
            profile = self.current_profile()
            game_dir = self.ensure_game_dir_or_prompt()
            module_path = install_module(game_dir, profile)
            save_state(profile)
            self.log(f"Installed module to {module_path}")
            self.log(f"Wrote profile config to {target_config_path(game_dir)}")
            self.set_status("Mod installed")
            messagebox.showinfo(APP_TITLE, f"Mod installed to:\n{module_path}")
        except Exception as exc:
            self.log(f"Install failed: {exc}")
            self.set_status("Install failed")
            messagebox.showerror(APP_TITLE, str(exc))

    def start_server_clicked(self):
        try:
            if self.server_process and self.server_process.poll() is None:
                messagebox.showinfo(APP_TITLE, "Server is already running.")
                return
            self.server_process = start_server_process(self.log)
            self.set_status("Server running")
            messagebox.showinfo(APP_TITLE, "Server started.")
        except Exception as exc:
            self.log(f"Server start failed: {exc}")
            self.set_status("Server start failed")
            messagebox.showerror(APP_TITLE, str(exc))

    def launch_game_clicked(self):
        try:
            profile = self.current_profile()
            game_dir = self.ensure_game_dir_or_prompt()
            install_module(game_dir, profile)
            save_state(profile)
            launch_game(game_dir, self.log)
            self.set_status("Game launched")
        except Exception as exc:
            self.log(f"Launch failed: {exc}")
            self.set_status("Launch failed")
            messagebox.showerror(APP_TITLE, str(exc))

    def host_launch_clicked(self):
        try:
            profile = self.current_profile()
            if profile["server_base_url"] == "http://127.0.0.1:8787":
                self.vars["server_base_url"].set(f"http://{detect_local_ip()}:8787")
                profile = self.current_profile()
            game_dir = self.ensure_game_dir_or_prompt()
            install_module(game_dir, profile)
            save_state(profile)
            if not self.server_process or self.server_process.poll() is not None:
                self.server_process = start_server_process(self.log)
            launch_game(game_dir, self.log)
            self.log("Host flow complete: server started and game launched.")
            self.set_status("Host flow complete")
        except Exception as exc:
            self.log(f"Host launch failed: {exc}")
            self.set_status("Host launch failed")
            messagebox.showerror(APP_TITLE, str(exc))

    def join_launch_clicked(self):
        try:
            profile = self.current_profile()
            game_dir = self.ensure_game_dir_or_prompt()
            install_module(game_dir, profile)
            save_state(profile)
            launch_game(game_dir, self.log)
            self.log("Join flow complete: mod installed and game launched.")
            self.set_status("Join flow complete")
        except Exception as exc:
            self.log(f"Join launch failed: {exc}")
            self.set_status("Join launch failed")
            messagebox.showerror(APP_TITLE, str(exc))

    def one_click_friend_join_clicked(self):
        try:
            profile = self.current_profile()
            game_dir = self.ensure_game_dir_or_prompt()
            install_module(game_dir, profile)
            save_state(profile)
            launch_game(game_dir, self.log)
            self.log("One-click friend join complete: mod installed and game launched.")
            self.set_status("Friend join complete")
        except Exception as exc:
            self.log(f"One-click friend join failed: {exc}")
            self.set_status("Friend join failed")
            messagebox.showerror(APP_TITLE, str(exc))

    def export_profile_clicked(self):
        path = filedialog.asksaveasfilename(
            title="Export Friend Profile",
            defaultextension=".json",
            filetypes=[("JSON", "*.json")],
            initialfile=f"{self.vars['display_name'].get() or 'player'}-profile.json",
        )
        if not path:
            return
        try:
            export_friend_profile(Path(path), self.current_profile())
            self.log(f"Exported friend profile to {path}")
            self.set_status("Friend profile exported")
            messagebox.showinfo(APP_TITLE, f"Exported profile:\n{path}")
        except Exception as exc:
            self.log(f"Export failed: {exc}")
            self.set_status("Export failed")
            messagebox.showerror(APP_TITLE, str(exc))

    def generate_invite_clicked(self):
        path = filedialog.asksaveasfilename(
            title="Generate Invite File",
            defaultextension=".pwinvite",
            filetypes=[("Persistent World Invite", "*.pwinvite"), ("JSON", "*.json")],
            initialfile=f"{self.vars['display_name'].get() or 'host'}-invite.pwinvite",
        )
        if not path:
            return
        try:
            export_invite_file(Path(path), self.current_profile())
            self.log(f"Generated invite file at {path}")
            self.set_status("Invite file generated")
            messagebox.showinfo(APP_TITLE, f"Invite file created:\n{path}")
        except Exception as exc:
            self.log(f"Invite generation failed: {exc}")
            self.set_status("Invite generation failed")
            messagebox.showerror(APP_TITLE, str(exc))

    def generate_friend_pack_clicked(self):
        directory = filedialog.askdirectory(title="Select Folder For Friend Pack")
        if not directory:
            return
        try:
            profile = self.current_profile()
            pack_dir = create_friend_pack(Path(directory), profile)
            zip_path = zip_directory(pack_dir, pack_dir.with_suffix(".zip"))
            self.log(f"Generated friend pack at {pack_dir}")
            self.log(f"Generated zipped friend pack at {zip_path}")
            self.set_status("Friend pack ready")
            messagebox.showinfo(
                APP_TITLE,
                f"Friend pack created:\n{pack_dir}\n\nZip archive:\n{zip_path}",
            )
        except Exception as exc:
            self.log(f"Friend pack generation failed: {exc}")
            self.set_status("Friend pack generation failed")
            messagebox.showerror(APP_TITLE, str(exc))

    def import_profile_clicked(self):
        path = filedialog.askopenfilename(
            title="Import Profile",
            filetypes=[("JSON", "*.json")],
        )
        if not path:
            return
        try:
            data = json.loads(Path(path).read_text(encoding="utf-8"))
            mapping = {
                "serverBaseUrl": "server_base_url",
                "playerKey": "player_key",
                "displayName": "display_name",
                "lordName": "lord_name",
                "clanName": "clan_name",
                "culture": "culture",
                "companyName": "company_name",
                "playerRole": "player_role",
            }
            for src, dst in mapping.items():
                if src in data:
                    self.vars[dst].set(str(data[src]))
            self.log(f"Imported profile from {path}")
            self.set_status("Profile imported")
            messagebox.showinfo(APP_TITLE, f"Imported profile:\n{path}")
        except Exception as exc:
            self.log(f"Import failed: {exc}")
            self.set_status("Import failed")
            messagebox.showerror(APP_TITLE, str(exc))

    def import_invite_clicked(self):
        path = filedialog.askopenfilename(
            title="Import Invite File",
            filetypes=[("Persistent World Invite", "*.pwinvite"), ("JSON", "*.json")],
        )
        if not path:
            return
        try:
            data = json.loads(Path(path).read_text(encoding="utf-8"))
            if data.get("kind") != "persistent-world-invite":
                raise ValueError("This file is not a Persistent World invite.")
            mapping = {
                "serverBaseUrl": "server_base_url",
                "companyName": "company_name",
                "playerRole": "player_role",
                "culture": "culture",
                "suggestedLordName": "lord_name",
                "suggestedClanName": "clan_name",
            }
            for src, dst in mapping.items():
                if src in data:
                    self.vars[dst].set(str(data[src]))
            self.log(f"Imported invite from {path}")
            self.set_status("Invite imported")
            messagebox.showinfo(APP_TITLE, f"Invite imported:\n{path}")
        except Exception as exc:
            self.log(f"Invite import failed: {exc}")
            self.set_status("Invite import failed")
            messagebox.showerror(APP_TITLE, str(exc))


def main():
    root = Tk()
    app = LauncherApp(root)
    if not app.vars["game_dir"].get():
        candidates = detect_game_dir_candidates()
        if candidates:
            app.vars["game_dir"].set(str(candidates[0]))
            app.log(f"Auto-detected game dir: {candidates[0]}")
    root.mainloop()


if __name__ == "__main__":
    main()
