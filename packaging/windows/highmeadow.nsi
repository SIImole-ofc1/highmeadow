; The Windows installer for Highmeadow, built by scripts/build-windows.sh with NSIS (makensis).
;
; It installs for the person running it, into their own AppData folder, so Windows never asks for an
; administrator password. Farms and settings live elsewhere (AppData\Local\Highmeadow) and are never
; touched, by installing, updating or uninstalling.
;
; Run silently with /S (the in-game updater does). /RUN starts the game when it's done.
;
; makensis -DVERSION=1.0.79 -DSRC=<published game> -DART=<installer pictures> -DOUTFILE=<setup.exe>

Unicode true
ManifestDPIAware true
SetCompressor /SOLID lzma

!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "FileFunc.nsh"

!define APP "Highmeadow"
!define EXE "Highmeadow.exe"
!define UNINSTALLER "Uninstall Highmeadow.exe"
!define UNINST_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\Highmeadow"
!define PAGE "F6EBD5"
!define INK "4A2E1A"

Name "${APP}"
Caption "${APP} ${VERSION}"
OutFile "${OUTFILE}"
InstallDir "$LOCALAPPDATA\Programs\${APP}"
InstallDirRegKey HKCU "Software\${APP}" "InstallDir"
RequestExecutionLevel user
BrandingText "${APP} ${VERSION}  -  a cozy farm in the mountains"
SetFont "Segoe UI" 9
ShowInstDetails nevershow
ShowUninstDetails nevershow

VIProductVersion "${VERSION}.0"
VIAddVersionKey "ProductName" "${APP}"
VIAddVersionKey "FileDescription" "${APP} installer"
VIAddVersionKey "FileVersion" "${VERSION}"
VIAddVersionKey "ProductVersion" "${VERSION}"
VIAddVersionKey "LegalCopyright" "${APP}"

; ───────────────────────── The look ─────────────────────────

!define MUI_ICON "${ART}\Highmeadow.ico"
!define MUI_UNICON "${ART}\Highmeadow.ico"
!define MUI_BGCOLOR "${PAGE}"
!define MUI_TEXTCOLOR "${INK}"
!define MUI_HEADERIMAGE
!define MUI_HEADERIMAGE_RIGHT
!define MUI_HEADERIMAGE_BITMAP "${ART}\header.bmp"
!define MUI_HEADERIMAGE_UNBITMAP "${ART}\header.bmp"
!define MUI_WELCOMEFINISHPAGE_BITMAP "${ART}\welcome.bmp"
!define MUI_UNWELCOMEFINISHPAGE_BITMAP "${ART}\welcome.bmp"
!define MUI_INSTFILESPAGE_PROGRESSBAR "smooth"
!define MUI_INSTFILESPAGE_COLORS "${INK} ${PAGE}"
!define MUI_ABORTWARNING
!define MUI_ABORTWARNING_TEXT "Leave the installer? Highmeadow isn't installed yet."

; ───────────────────────── Pages ─────────────────────────

!define MUI_WELCOMEPAGE_TITLE "Welcome to Highmeadow"
!define MUI_WELCOMEPAGE_TEXT "A cozy farm high in the mountains is waiting for you.$\r$\n$\r$\nThis puts Highmeadow ${VERSION} on your computer, just for you, so you won't need an administrator password.$\r$\n$\r$\nIf you already have Highmeadow, this updates it. Your farms are kept.$\r$\n$\r$\nClick Next to begin."
!insertmacro MUI_PAGE_WELCOME

!define MUI_DIRECTORYPAGE_TEXT_TOP "Highmeadow will go in this folder. The one already chosen is fine for almost everyone."
!insertmacro MUI_PAGE_DIRECTORY

!define MUI_PAGE_HEADER_TEXT "Planting the seeds"
!define MUI_PAGE_HEADER_SUBTEXT "Highmeadow is being installed. This only takes a moment."
!insertmacro MUI_PAGE_INSTFILES

!define MUI_FINISHPAGE_TITLE "Your farm is ready"
!define MUI_FINISHPAGE_TEXT "Highmeadow is installed. You'll find it in the Start menu.$\r$\n$\r$\nPack your boots: the meadow is waiting."
!define MUI_FINISHPAGE_RUN "$INSTDIR\${EXE}"
!define MUI_FINISHPAGE_RUN_TEXT "Start Highmeadow now"
!define MUI_FINISHPAGE_SHOWREADME ""
!define MUI_FINISHPAGE_SHOWREADME_TEXT "Put Highmeadow on the desktop"
!define MUI_FINISHPAGE_SHOWREADME_FUNCTION DesktopShortcut
!insertmacro MUI_PAGE_FINISH

!define MUI_UNCONFIRMPAGE_TEXT_TOP "Highmeadow will be taken off this computer. Your farms are kept, in case you come back."
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "English"

; ───────────────────────── Installing ─────────────────────────

; Waits for a running Highmeadow to close, because Windows won't let its files be replaced while it runs.
; Silently (an update from inside the game) it waits up to half a minute; otherwise it asks.
!macro WaitForGame
    StrCpy $1 0
    ${Do}
        ${IfNot} ${FileExists} "$INSTDIR\${EXE}"
            ${Break}
        ${EndIf}
        ClearErrors
        FileOpen $0 "$INSTDIR\${EXE}" a
        ${IfNot} ${Errors}
            FileClose $0
            ${Break}
        ${EndIf}
        ${If} ${Silent}
            IntOp $1 $1 + 1
            ${If} $1 > 60
                Abort
            ${EndIf}
            Sleep 500
        ${Else}
            MessageBox MB_RETRYCANCEL|MB_ICONINFORMATION "Highmeadow is still open. Close it, then click Retry." IDRETRY +2
            Abort
        ${EndIf}
    ${Loop}
!macroend

Section "Highmeadow" SecMain
    SetOutPath "$INSTDIR"
    !insertmacro WaitForGame
    File /r "${SRC}\*.*"
    WriteUninstaller "$INSTDIR\${UNINSTALLER}"

    CreateShortcut "$SMPROGRAMS\${APP}.lnk" "$INSTDIR\${EXE}" "" "$INSTDIR\${EXE}" 0

    WriteRegStr HKCU "Software\${APP}" "InstallDir" "$INSTDIR"
    WriteRegStr HKCU "${UNINST_KEY}" "DisplayName" "${APP}"
    WriteRegStr HKCU "${UNINST_KEY}" "DisplayVersion" "${VERSION}"
    WriteRegStr HKCU "${UNINST_KEY}" "Publisher" "${APP}"
    WriteRegStr HKCU "${UNINST_KEY}" "DisplayIcon" "$INSTDIR\${EXE}"
    WriteRegStr HKCU "${UNINST_KEY}" "InstallLocation" "$INSTDIR"
    WriteRegStr HKCU "${UNINST_KEY}" "UninstallString" '"$INSTDIR\${UNINSTALLER}"'
    WriteRegStr HKCU "${UNINST_KEY}" "QuietUninstallString" '"$INSTDIR\${UNINSTALLER}" /S'
    WriteRegDWORD HKCU "${UNINST_KEY}" "NoModify" 1
    WriteRegDWORD HKCU "${UNINST_KEY}" "NoRepair" 1
    ${GetSize} "$INSTDIR" "/S=0K" $0 $1 $2
    IntFmt $0 "0x%08X" $0
    WriteRegDWORD HKCU "${UNINST_KEY}" "EstimatedSize" "$0"
SectionEnd

Function DesktopShortcut
    CreateShortcut "$DESKTOP\${APP}.lnk" "$INSTDIR\${EXE}" "" "$INSTDIR\${EXE}" 0
FunctionEnd

; After a silent update, /RUN starts the new version.
Function .onInstSuccess
    ${GetParameters} $0
    ClearErrors
    ${GetOptions} $0 "/RUN" $1
    ${IfNot} ${Errors}
        Exec '"$INSTDIR\${EXE}"'
    ${EndIf}
FunctionEnd

; ───────────────────────── Uninstalling ─────────────────────────

Section "Uninstall"
    Delete "$SMPROGRAMS\${APP}.lnk"
    Delete "$DESKTOP\${APP}.lnk"
    DeleteRegKey HKCU "${UNINST_KEY}"
    DeleteRegKey HKCU "Software\${APP}"
    ; The whole folder goes only if it's Highmeadow's own, so a folder chosen by hand (say C:\Games)
    ; keeps everything else in it.
    ${GetFileName} "$INSTDIR" $0
    ${If} $0 == "${APP}"
        RMDir /r "$INSTDIR"
    ${Else}
        Delete "$INSTDIR\${EXE}"
        Delete "$INSTDIR\${UNINSTALLER}"
    ${EndIf}
SectionEnd
