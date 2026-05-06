# Persistent World Launcher

This launcher is meant to replace manual config editing and manual module copying.

It can:

- detect or browse to the Bannerlord game directory
- install/update `PersistentWorldMVP` into `Modules/`
- write `persistent-world-config.json`
- start the standalone world server
- launch the game
- export a friend profile JSON
- generate a ready-to-send friend pack with launcher, payload, profile and instructions
- host or join through dedicated `Host` / `Join` / `Friends` / `Install` screens
- open a friend pack and use one-click `Install And Join Server`

Run it with:

```bash
python3 launcher/app.py
```

Or build a standalone macOS app without requiring Python:

```bash
./build-standalone-launcher.sh
```

To prepare a portable bundle:

```bash
./prepare-launcher-bundle.sh
```
