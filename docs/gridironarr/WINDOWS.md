# Windows preview

See [first login, storage and recovery](RECOVERY.md) for current builds.
On fresh installs, create your account on the first visit, then follow the
setup wizard to verify your NFLMeta key and choose a library and quality.

The Windows x64 preview is portable and self-contained. It includes the required
.NET runtime, so a supported package does not require a separate .NET install.

## Preview profiles

Preview 5 starts with a new local account, API key setup, library selection
and download client configuration. Restarting the same preview keeps these
settings. Preview 4 retains its own profile in `%LOCALAPPDATA%\GridironarrPreview-4`. Previews 1–3 use
`%LOCALAPPDATA%\GridironarrPreview`. To resume it, exit Preview 5 and use
the launcher from the previous installation. Do not copy a running database.

## Install or update

1. Stop the currently running Gridironarr preview.
2. Extract the self-contained Windows x64 ZIP into a new, empty application
   folder. Do not merge it over an older extraction.
3. Double-click **Start Gridironarr.cmd** in that folder.
4. Choose a free **Web port** and click **Start Gridironarr**. The default
   is 9191. If it is busy, the window suggests a free alternative. Open the
   address shown in that window if the browser does not open automatically.
   For example, port 9292 uses `http://localhost:9292`.

Gridironarr remembers your choice in `web-port.txt` in the preview data
folder. To change it, exit Gridironarr from the system tray and start it
again with the launcher. This preview listens on this computer only.

The launcher creates and uses this persistent data folder:

```text
%LOCALAPPDATA%\GridironarrPreview-5
```

Its NFLMeta key file is:

```text
%LOCALAPPDATA%\GridironarrPreview-5\nflmeta-api-key
```

Replacing the extracted application folder does not erase settings. Do not
delete the persistent data folder during a normal update. Back it up before an
upgrade if the data matters.

## Use the launcher

For this preview workflow, start **Start Gridironarr.cmd**, not
`Gridironarr.exe`. The launcher supplies the dedicated data path and NFLMeta key
location and then starts `Gridironarr.exe`. Launching the executable directly
does not establish that preview configuration.

The launcher is tracked at `distribution/windows/Start Gridironarr.cmd` and is
included by both local and GitHub Windows packaging paths.

## Expected interface behavior

The NFLMeta search field is intentional. It finds individual games and seasons;
its presence does not mean an old build is installed. Selecting a game loads the
full season schedule as metadata while monitoring only the requested scope.

Library Import must have a selected root folder. Current builds pass that path
through the import table and reject a missing path with a validation message.
They no longer fail with `Value cannot be null. (Parameter 'path1')` from
`AddSeriesService`.

## Troubleshooting

If Windows asks to install .NET, the extracted package is framework-dependent or
stale. Delete only that extracted application folder, obtain a current
self-contained Windows x64 package, extract it into a fresh folder, and use the
launcher. Keep `%LOCALAPPDATA%\GridironarrPreview-5` unless you intentionally want
to reset the preview.

If the launcher window closes immediately, run it from Command Prompt so the
error remains visible:

```bat
cd /d C:\path\to\extracted\Gridironarr
"Start Gridironarr.cmd"
```

The package should contain `Start Gridironarr.cmd`, `Gridironarr.exe`, and runtime
files including `coreclr.dll`, `hostfxr.dll`, and `hostpolicy.dll`. If any are
missing, use a newly generated package rather than installing dependencies into
the old folder.
