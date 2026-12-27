; Instalador de Windows. Quem o gera é scripts/instalador-windows.py, que cria a lista dos arquivos (LISTA)
; e define VERSAO, VERSAO_NUMERICA, SAIDA, ICONE, MB_NECESSARIOS e KB_INSTALADOS;
; COM_IAS só existe na versão com a pasta "ia" ao lado.
; Só para o usuário atual, sem pedir administrador.
Unicode true
; Sem /SOLID: com ele, o instalador extrairia tudo para a pasta temporária antes.
SetCompressor lzma
RequestExecutionLevel user
ManifestDPIAware true
AllowSkipFiles off
; O aviso de espaço do NSIS não conta o que uma atualização vai liberar; quem confere é ConferirEspaco.
SpaceTexts none

!include MUI2.nsh
!include LogicLib.nsh
!include FileFunc.nsh
!include StrFunc.nsh
!include x64.nsh
!include WinVer.nsh
!ifdef COM_IAS
  ${StrLoc}
!endif

!define NOME "Tribunal Zureta"
!define JOGO "TribunalZureta.exe"
!define DESINSTALADOR "Desinstalar.exe"
!define REGISTRO "Software\Microsoft\Windows\CurrentVersion\Uninstall\TribunalZureta"

Name "${NOME}"
OutFile "${SAIDA}"
InstallDir "$LOCALAPPDATA\Programs\${NOME}"
InstallDirRegKey HKCU "${REGISTRO}" "InstallLocation"

VIProductVersion "${VERSAO_NUMERICA}"
VIAddVersionKey "ProductName" "${NOME}"
VIAddVersionKey "ProductVersion" "${VERSAO}"
VIAddVersionKey "FileVersion" "${VERSAO}"
VIAddVersionKey "FileDescription" "${NOME}"
VIAddVersionKey "LegalCopyright" "SawCunha e mateus-fraga"

!define MUI_ICON "${ICONE}"
!define MUI_UNICON "${ICONE}"
!define MUI_ABORTWARNING
; O desinstalador fala o idioma escolhido na instalação.
!define MUI_LANGDLL_REGISTRY_ROOT HKCU
!define MUI_LANGDLL_REGISTRY_KEY "${REGISTRO}"
!define MUI_LANGDLL_REGISTRY_VALUENAME "Idioma"
!define MUI_LANGDLL_ALLLANGUAGES

!define MUI_DIRECTORYPAGE_TEXT_TOP "$(ONDE)"
!define MUI_PAGE_CUSTOMFUNCTION_LEAVE ConferirEspaco
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\${JOGO}"
!insertmacro MUI_PAGE_FINISH
!define MUI_UNCONFIRMPAGE_TEXT_TOP "$(SAVES_FICAM)"
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "PortugueseBR"
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "SpanishInternational"

!macro Texto CHAVE PT EN ES
  LangString ${CHAVE} ${LANG_PORTUGUESEBR} "${PT}"
  LangString ${CHAVE} ${LANG_ENGLISH} "${EN}"
  LangString ${CHAVE} ${LANG_SPANISHINTERNATIONAL} "${ES}"
!macroend
!insertmacro Texto SO_64 "O ${NOME} precisa do Windows 10 ou 11 de 64 bits." \
  "${NOME} needs 64-bit Windows 10 or 11." \
  "${NOME} necesita Windows 10 u 11 de 64 bits."
!insertmacro Texto ONDE "Escolha a pasta do jogo. São necessários ${MB_NECESSARIOS} MB livres; um SSD deixa o jogo abrir mais rápido." \
  "Choose the game folder. ${MB_NECESSARIOS} MB of free space are needed; an SSD makes the game start faster." \
  "Elige la carpeta del juego. Se necesitan ${MB_NECESSARIOS} MB libres; con un SSD el juego abre más rápido."
!insertmacro Texto SEM_ESPACO "Falta espaço em $R0. São necessários ${MB_NECESSARIOS} MB e há $R1 MB livres.$\r$\n$\r$\nLibere espaço ou escolha outro disco." \
  "Not enough space on $R0. ${MB_NECESSARIOS} MB are needed and $R1 MB are free.$\r$\n$\r$\nFree up some space or choose another drive." \
  "Falta espacio en $R0. Se necesitan ${MB_NECESSARIOS} MB y hay $R1 MB libres.$\r$\n$\r$\nLibera espacio o elige otro disco."
!insertmacro Texto FALTA_DADO "Falta um arquivo do jogo:$\r$\n$R2$\r$\n$\r$\nO instalador precisa ficar junto da pasta $\"ia$\" que veio com ele. Copie ou extraia tudo de novo." \
  "A game file is missing:$\r$\n$R2$\r$\n$\r$\nThe installer must stay next to the $\"ia$\" folder that came with it. Copy or extract everything again." \
  "Falta un archivo del juego:$\r$\n$R2$\r$\n$\r$\nEl instalador debe estar junto a la carpeta $\"ia$\" que venía con él. Copia o extrae todo de nuevo."
!insertmacro Texto JOGO_ABERTO "O ${NOME} está aberto. Feche o jogo para continuar." \
  "${NOME} is running. Close the game to continue." \
  "${NOME} está abierto. Cierra el juego para continuar."
!insertmacro Texto COPIANDO "Copiando" "Copying" "Copiando"
!insertmacro Texto CONFERINDO "Conferindo" "Checking" "Comprobando"
!insertmacro Texto COPIA_FALHOU "Não foi possível copiar:$\r$\n$R2$\r$\n$\r$\nA instalação foi desfeita. Confira o espaço em disco e tente de novo." \
  "Could not copy:$\r$\n$R2$\r$\n$\r$\nThe installation was undone. Check the disk space and try again." \
  "No se pudo copiar:$\r$\n$R2$\r$\n$\r$\nSe deshizo la instalación. Comprueba el espacio en disco e inténtalo de nuevo."
!insertmacro Texto ESTRAGADO "Este arquivo está danificado ou não pôde ser conferido:$\r$\n$R2$\r$\n$\r$\nA instalação foi desfeita. Copie ou baixe o instalador e a pasta $\"ia$\" de novo." \
  "This file is damaged or could not be checked:$\r$\n$R2$\r$\n$\r$\nThe installation was undone. Copy or download the installer and the $\"ia$\" folder again." \
  "Este archivo está dañado o no se pudo comprobar:$\r$\n$R2$\r$\n$\r$\nSe deshizo la instalación. Copia o descarga de nuevo el instalador y la carpeta $\"ia$\"."
!insertmacro Texto SAVES_FICAM "O jogo será removido. Os seus saves e conquistas ficam guardados." \
  "The game will be removed. Your saves and achievements are kept." \
  "Se eliminará el juego. Tus partidas guardadas y logros se conservan."

; Um arquivo grande, da pasta ao lado do instalador: o NSIS não passa de 2 GB por instalador.
!macro CopiarDado PASTA NOME_DO_ARQUIVO SOMA KB
  StrCpy $R2 "${PASTA}\${NOME_DO_ARQUIVO}"
  CreateDirectory "$INSTDIR\${PASTA}"
  DetailPrint "$(COPIANDO) $R2"
  ClearErrors
  CopyFiles /FILESONLY "$EXEDIR\$R2" "$INSTDIR\${PASTA}" ${KB}
  ${If} ${Errors}
    StrCpy $R3 "$(COPIA_FALHOU)"
    Call Desfazer
  ${EndIf}
  DetailPrint "$(CONFERINDO) $R2"
  nsExec::ExecToStack '"$SYSDIR\certutil.exe" -hashfile "$INSTDIR\$R2" SHA256'
  Pop $0
  Pop $1
  ${StrLoc} $2 "$1" "${SOMA}" ">"
  ${If} $2 == ""
    StrCpy $R3 "$(ESTRAGADO)"
    Call Desfazer
  ${EndIf}
!macroend

!macro ProcurarDado CAMINHO
  ${If} $R2 == ""
  ${AndIfNot} ${FileExists} "$EXEDIR\${CAMINHO}"
    StrCpy $R2 "${CAMINHO}"
  ${EndIf}
!macroend

; Da lista vêm os macros InstalarArquivos, CopiarDados, ProcurarDados e ApagarArquivos.
!include "${LISTA}"

; Só o que o instalador colocou, pelo nome: o que o jogador tiver posto na pasta fica.
!macro Apagar
  Delete "$SMPROGRAMS\${NOME}.lnk"
  Delete "$DESKTOP\${NOME}.lnk"
  SetOutPath "$TEMP"
  !insertmacro ApagarArquivos
  Delete "$INSTDIR\${DESINSTALADOR}"
  RMDir "$INSTDIR"
  DeleteRegKey HKCU "${REGISTRO}"
!macroend

!macro EsperarFechar
  ${If} ${FileExists} "$INSTDIR\${JOGO}"
    ${Do}
      ClearErrors
      FileOpen $0 "$INSTDIR\${JOGO}" a
      ${IfNot} ${Errors}
        FileClose $0
        ${Break}
      ${EndIf}
      MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "$(JOGO_ABERTO)" /SD IDCANCEL IDRETRY +2
      Abort
    ${Loop}
  ${EndIf}
!macroend

Function .onInit
  !insertmacro MUI_LANGDLL_DISPLAY
  ${IfNot} ${RunningX64}
  ${OrIfNot} ${AtLeastWin10}
    MessageBox MB_OK|MB_ICONSTOP "$(SO_64)" /SD IDOK
    Abort
  ${EndIf}
  StrCpy $R2 ""
  !insertmacro ProcurarDados
  ${If} $R2 != ""
    MessageBox MB_OK|MB_ICONSTOP "$(FALTA_DADO)" /SD IDOK
    Abort
  ${EndIf}
FunctionEnd

Function ConferirEspaco
  ; Atualização no mesmo lugar: a versão antiga sai antes e devolve o espaço dela.
  ${If} ${FileExists} "$INSTDIR\${DESINSTALADOR}"
    Return
  ${EndIf}
  ${GetRoot} "$INSTDIR" $R0
  ClearErrors
  ${DriveSpace} "$R0\" "/D=F /S=M" $R1
  ${If} ${Errors}
    Return
  ${EndIf}
  ${If} $R1 < ${MB_NECESSARIOS}
    MessageBox MB_OK|MB_ICONEXCLAMATION "$(SEM_ESPACO)" /SD IDOK
    Abort
  ${EndIf}
FunctionEnd

!ifdef COM_IAS
Function Desfazer
  !insertmacro Apagar
  MessageBox MB_OK|MB_ICONSTOP "$R3" /SD IDOK
  Abort
FunctionEnd
!endif

Section
  !insertmacro EsperarFechar

  ; A versão anterior sai pelo desinstalador dela, que sabe o que ela instalou.
  ReadRegStr $R4 HKCU "${REGISTRO}" "InstallLocation"
  ${If} $R4 != ""
  ${AndIf} ${FileExists} "$R4\${DESINSTALADOR}"
    ExecWait '"$R4\${DESINSTALADOR}" /S _?=$R4' $0
    ${If} $0 != 0
      MessageBox MB_OK|MB_ICONSTOP "$(JOGO_ABERTO)" /SD IDOK
      Abort
    ${EndIf}
    Delete "$R4\${DESINSTALADOR}"
    RMDir "$R4"
  ${EndIf}
  ; De novo: a tela da pasta não aparece na instalação silenciosa nem conta uma versão antiga menor.
  Call ConferirEspaco

  ; Primeiro o desinstalador: se o PC desligar no meio, dá para limpar.
  SetOutPath "$INSTDIR"
  WriteUninstaller "$INSTDIR\${DESINSTALADOR}"
  !insertmacro MUI_LANGDLL_SAVELANGUAGE
  WriteRegStr HKCU "${REGISTRO}" "DisplayName" "${NOME}"
  WriteRegStr HKCU "${REGISTRO}" "DisplayVersion" "${VERSAO}"
  WriteRegStr HKCU "${REGISTRO}" "DisplayIcon" "$INSTDIR\${JOGO}"
  WriteRegStr HKCU "${REGISTRO}" "Publisher" "${NOME}"
  WriteRegStr HKCU "${REGISTRO}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${REGISTRO}" "UninstallString" '"$INSTDIR\${DESINSTALADOR}"'
  WriteRegStr HKCU "${REGISTRO}" "QuietUninstallString" '"$INSTDIR\${DESINSTALADOR}" /S'
  WriteRegDWORD HKCU "${REGISTRO}" "EstimatedSize" ${KB_INSTALADOS}
  WriteRegDWORD HKCU "${REGISTRO}" "NoModify" 1
  WriteRegDWORD HKCU "${REGISTRO}" "NoRepair" 1

  !insertmacro InstalarArquivos
  !insertmacro CopiarDados

  ; A pasta de saída vira a pasta de trabalho dos atalhos.
  SetOutPath "$INSTDIR"
  CreateShortcut "$SMPROGRAMS\${NOME}.lnk" "$INSTDIR\${JOGO}"
  CreateShortcut "$DESKTOP\${NOME}.lnk" "$INSTDIR\${JOGO}"
SectionEnd

Function un.onInit
  !insertmacro MUI_UNGETLANGUAGE
FunctionEnd

Section "Uninstall"
  !insertmacro EsperarFechar
  !insertmacro Apagar
SectionEnd
