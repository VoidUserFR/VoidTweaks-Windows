## VoidTweaks v3.5

💜 Check out my profile: [guns.lol/hunk_](https://guns.lol/hunk_) — tips and more. Much love to y'all!

A stability patch — if v3.4 wouldn't open for you, this is the fix.

### 🩹 Fixes
- **Fixed v3.4 not opening for some people.** v3.4 shipped a major UI-library bump (WPF-UI 4.x) that broke startup on some setups — rolled back to the stable build that worked in v3.3.
- **Always-on startup log.** The app now writes a startup breadcrumb to `crash.log`, so "it won't open" can actually be diagnosed — grab it from Settings ▸ *Copy crash log* and attach it to a bug report.

### ✨ Also included (new since v3.3)
- **Keep tweaks after Windows Update** — opt-in auto re-apply via a scheduled task (Settings ▸ Maintenance).
- **New AI tweaks** — disable Click to Do, the Settings AI agent, a harder Recall block (25H2), and uninstall the Copilot app.
- **Safer updater** — downloaded installers are now checked against the published SHA256 before running.

### ⬇️ Install
- **Installer:** `VoidTweaks-v3.5-Setup.exe`
- **Portable:** `VoidTweaks-portable.zip` (unzip, keep the `.json` / `.ps1` files next to the `.exe`)
- Self-contained — **.NET is not required**. Verify your download with `SHA256SUMS-v3.5.txt`.
