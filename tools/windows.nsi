Unicode true
RequestExecutionLevel user
!include "MUI2.nsh"
!include "x64.nsh"
!define RUN "Software\Microsoft\Windows\CurrentVersion\Run"
!define UNINSTALL "Software\Microsoft\Windows\CurrentVersion\Uninstall\LimitLoom"
VIProductVersion "${VERSION}.0"
VIAddVersionKey "CompanyName" "DarkRafas"
VIAddVersionKey "ProductName" "LimitLoom"
VIAddVersionKey "ProductVersion" "${VERSION}"
VIAddVersionKey "FileVersion" "${VERSION}"
VIAddVersionKey "FileDescription" "LimitLoom installer"
VIAddVersionKey "LegalCopyright" "Copyright 2026 DarkRafas"
Name "LimitLoom ${VERSION}"
OutFile "${OUTPUT}"
InstallDir "$LOCALAPPDATA\Programs\LimitLoom"
SetCompressor /SOLID lzma
SetCompressorDictSize 32
CRCCheck force
!define MUI_ICON "../Desktop/Assets/LimitLoom.ico"
!define MUI_UNICON "../Desktop/Assets/LimitLoom.ico"
!define MUI_WELCOMEPAGE_TEXT "Install LimitLoom for your Windows account. Quit any running LimitLoom instance from the tray before continuing.$\r$\n$\r$\nExisting preferences are preserved. Enable Use Codex account online in Preferences for remote usage. The bundled Codex client handles sign-in."
!define MUI_CUSTOMFUNCTION_GUIINIT InitStartup
!insertmacro MUI_PAGE_WELCOME
!define MUI_LICENSEPAGE_BUTTON "Next"
!define MUI_LICENSEPAGE_TEXT_TOP "Privacy and data use"
!define MUI_LICENSEPAGE_TEXT_BOTTOM "Online account checks are optional. You can change modes in Preferences."
!insertmacro MUI_PAGE_LICENSE "../PRIVACY.md"
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\LimitLoom.exe"
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_COMPONENTS
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_OK "This installer requires 64-bit Windows."
    Abort
  ${EndIf}
FunctionEnd

Section "LimitLoom" Main
  SectionIn RO
  SetOutPath "$INSTDIR"
  SetOverwrite on
  !include "${PAYLOAD_LIST}"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\LimitLoom.lnk" "$INSTDIR\LimitLoom.exe"
  WriteRegStr HKCU "${UNINSTALL}" "DisplayName" "LimitLoom"
  WriteRegStr HKCU "${UNINSTALL}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${UNINSTALL}" "DisplayIcon" "$INSTDIR\LimitLoom.exe"
  WriteRegStr HKCU "${UNINSTALL}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${UNINSTALL}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINSTALL}" "NoRepair" 1
SectionEnd

Section /o "Launch at login" Startup
  WriteRegStr HKCU "${RUN}" "LimitLoom" '"$INSTDIR\LimitLoom.exe"'
SectionEnd

Function InitStartup
  ReadRegStr $0 HKCU "${RUN}" "LimitLoom"
  StrCmp $0 "" done
  SectionSetFlags ${Startup} ${SF_SELECTED}
  done:
FunctionEnd

Function .onInstSuccess
  SectionGetFlags ${Startup} $0
  IntOp $0 $0 & ${SF_SELECTED}
  StrCmp $0 0 0 done
  ReadRegStr $1 HKCU "${RUN}" "LimitLoom"
  StrCmp $1 '"$INSTDIR\LimitLoom.exe"' 0 done
  DeleteRegValue HKCU "${RUN}" "LimitLoom"
  done:
FunctionEnd

Section "Uninstall"
  SectionIn RO
  ReadRegStr $0 HKCU "${RUN}" "LimitLoom"
  StrCmp $0 '"$INSTDIR\LimitLoom.exe"' 0 +2
  DeleteRegValue HKCU "${RUN}" "LimitLoom"
  DeleteRegKey HKCU "${UNINSTALL}"
  Delete "$SMPROGRAMS\LimitLoom.lnk"
  !include "${DELETE_LIST}"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
SectionEnd

Section /o "un.Remove LimitLoom preferences and alert history"
  Delete "$PROFILE\.limitloom\desktop.json"
SectionEnd
