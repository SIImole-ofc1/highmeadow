# How the Mac installer window looks, for dmgbuild (scripts/build-mac.sh runs it).
# The background is painted by the game: Highmeadow --installer-art build/installer.
# The icon spots match InstallerArt.AppX, AppsX and IconsY in src/Highmeadow/InstallerArt.cs.
app = defines["app"]

files = [app]
symlinks = {"Applications": "/Applications"}
hide_extension = ["Highmeadow.app"]
icon = defines["volume_icon"]
badge_icon = None

background = defines["background"]
window_rect = ((240, 160), (660, 400))
default_view = "icon-view"
show_status_bar = False
show_tab_view = False
show_toolbar = False
show_pathbar = False
show_sidebar = False
show_icon_preview = False
include_icon_view_settings = True

icon_size = 112
text_size = 13
arrange_by = None
icon_locations = {
    "Highmeadow.app": (165, 292),
    "Applications": (495, 292),
}

format = "UDZO"
compression_level = 9
