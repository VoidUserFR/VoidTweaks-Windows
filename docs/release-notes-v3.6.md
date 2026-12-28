## VoidTweaks v3.6

💜 Check out my profile: [guns.lol/hunk_](https://guns.lol/hunk_) — tips and more. Much love to y'all!

A setup & install patch — if the installer gave you trouble, start here.

### 🩹 Setup fixes
- **Runs as admin automatically.** VoidTweaks edits HKLM, services and power config, so it needs admin. It now requests elevation on launch (a UAC prompt) instead of starting without it and silently failing to apply tweaks.
- **Installer closes a running copy first.** Updating or reinstalling while the app was open could lock files and break the setup — the installer now shuts the app down first.
- **Setup log.** The installer writes a log to your `%TEMP%` folder, so a failed install can actually be diagnosed.
- **Reuses your existing folder** on update instead of installing a second copy.

### ⚠️ SmartScreen note
VoidTweaks is **not code-signed yet**, so Windows SmartScreen may show *"Windows protected your PC"*. It's a false positive — click **More info ▸ Run anyway**, or grab the **portable zip** (no installer). Proper code-signing is on the roadmap.

### ⬇️ Install
- **Installer:** `VoidTweaks-v3.6-Setup.exe`
- **Portable:** `VoidTweaks-portable.zip` (unzip, keep the `.json` / `.ps1` files next to the `.exe`)
- Self-contained — **.NET is not required**. Verify your download with `SHA256SUMS-v3.6.txt`.
