Unicode True
!ifndef PRODUCT_VERSION
!define PRODUCT_VERSION "1.0.0"
!endif
RequestExecutionLevel user
Name "Slipwire"
OutFile "..\dist\Slipwire-${PRODUCT_VERSION}-win-x64-setup.exe"
InstallDir "$LOCALAPPDATA\Programs\Slipwire"
Icon "..\assets\slipwire.ico"
UninstallIcon "..\assets\slipwire.ico"
SetCompressor /SOLID lzma
!define PRODUCT "Software\Microsoft\Windows\CurrentVersion\Uninstall\Slipwire"
!define BUILD "..\bin\Release\net11.0\win-x64\publish"
Page instfiles
UninstPage uninstConfirm
UninstPage instfiles
Section "Slipwire"
  SetOutPath "$INSTDIR"
  File "${BUILD}\Slipwire.exe"
  File "${BUILD}\raylib.dll"
  SetOutPath "$INSTDIR\assets"
  File /r "${BUILD}\assets\*"
  SetOutPath "$INSTDIR"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\Slipwire.lnk" "$INSTDIR\Slipwire.exe"
  WriteRegStr HKCU "${PRODUCT}" "DisplayName" "Slipwire"
  WriteRegStr HKCU "${PRODUCT}" "DisplayVersion" "${PRODUCT_VERSION}"
  WriteRegStr HKCU "${PRODUCT}" "DisplayIcon" "$INSTDIR\Slipwire.exe"
  WriteRegStr HKCU "${PRODUCT}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${PRODUCT}" "NoModify" 1
  WriteRegDWORD HKCU "${PRODUCT}" "NoRepair" 1
SectionEnd
Section "Uninstall"
  Delete "$SMPROGRAMS\Slipwire.lnk"
  Delete "$INSTDIR\Slipwire.exe"
  Delete "$INSTDIR\raylib.dll"
  Delete "$INSTDIR\assets\music\??.ogg"
  Delete "$INSTDIR\assets\SpaceGrotesk.ttf"
  Delete "$INSTDIR\assets\OFL.txt"
  Delete "$INSTDIR\assets\*.wav"
  RMDir "$INSTDIR\assets\music"
  RMDir "$INSTDIR\assets"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  DeleteRegKey HKCU "${PRODUCT}"
SectionEnd
