# Verify recipe: L3 Debloat
- Build: `powershell -ExecutionPolicy Bypass -File installer\build.ps1` (publishes the app and builds the public installer)
- Cheap checks: `dotnet run --project tests/L3Debloat.Tests` (offline, touches no hardware)
- Launch: install, then the desktop shortcut. Needs administrator rights, so the user clicks Yes.
- Drive and check: status lines read "Connected (firmware)" and "All 18 readings"; the screen shows the chosen theme and the
  ring is dark; "Start with Windows" survives a sign-in and starts in the tray; the shortcut opens the window of a running copy.
- Stop: right-click the tray icon, Exit. The X only hides the window. Never force-stop it.
- Gotchas: stopping it in the middle of a picture can jam the screen (replug its USB cable). Only one copy can own the screen.
  `-- hardware` and `-- cutoff` drive the real screen: quit the app and ask first.
