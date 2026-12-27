ONNO’S PIANO FOR LINUX

Start without installing anything:     ./onnos-klavier
Add it to the applications menu:       ./einrichten.sh      (without sudo)
Remove it again:                       ~/.local/lib/onnos-klavier/entfernen.sh

You need Python 3.8 or newer (almost every system has it) and a browser, which Onno uses to open a window of his own.
Chromium and Google Chrome work best. Edge, Brave, Vivaldi and Firefox will do as well. The internet is only needed
for your account, other people’s songs and “Report a problem”.

Connect your keyboard by USB and choose “Allow” when the window asks about MIDI devices. If the keyboard does not
show up, the reason may be a browser from Snap or Flatpak, which cannot always reach it. A browser from your package
manager or Google’s own .deb is a better bet.

Your progress is kept in ~/.local/share/onnos-klavier, or in the browser’s own folder if it comes from Snap or
Flatpak. Every browser has its own, so Onno always uses the same one. “./onnos-klavier --liste” shows which ones are
there, “--browser NAME” picks another.

Licence: AGPL-3.0, see LICENSE. Parts made by others: THIRD-PARTY-NOTICES.md and the folder lizenzen.
