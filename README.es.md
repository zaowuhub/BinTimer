<div align="center">
  <img src="assets/logo.png" width="86" alt="Icono BinTimer" />

  <h1>BinTimer · Limpieza Programada de la Papelera</h1>

  <b>Vacía la Papelera a su hora, quieto en la bandeja del sistema.</b>

  <p>
    <a href="../../releases/latest"><img src="https://img.shields.io/badge/Download-Windows-000000?style=for-the-badge&logo=windows&logoColor=white" alt="Descargar para Windows" /></a>
    <a href="docs/README.md"><img src="https://img.shields.io/badge/Docs-Manual-1E90FF?style=for-the-badge" alt="Documentación" /></a>
    <a href="https://zaowuhub.com"><img src="https://img.shields.io/badge/Website-zaowuhub.com-1E90FF?style=for-the-badge" alt="Sitio zaowuhub.com" /></a>
    <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-3DA639?style=for-the-badge" alt="License MIT" /></a>
  </p>

  <p><a href="README.md">简体中文</a>·<a href="README.en.md">English</a>·<a href="README.ja.md">日本語</a>·<a href="README.ko.md">한국어</a>·<a href="README.pt.md">Português</a>·<b>Español</b>·<a href="README.fr.md">Français</a>·<a href="README.it.md">Italiano</a>·<a href="README.ru.md">Русский</a></p>

  <sub>Hecho por <a href="https://zaowuhub.com">zaowuhub</a> · mismo autor que el panel de organización del escritorio</sub>
</div>

---

## Visión general

**BinTimer (Limpieza Programada de la Papelera)** es una utilidad ligera que vive en la bandeja del sistema Windows. Vacía la Papelera automáticamente según las reglas que defines, limpia cuando se cumple una regla y registra la hora y el volumen de la limpieza. En el día a día queda quieto en la bandeja: sin anuncios, sin análisis de todo el disco, sin servicio en segundo plano.

Resuelve dos molestias comunes: una es la Papelera acumulada durante mucho tiempo, con temporales, instaladores y documentos descartados ocupando en silencio el disco C:; la otra es no querer instalar un limpiador pesado, residente, con avisos y "optimización profunda", solo para vaciar la Papelera. BinTimer solo vigila la Papelera, las reglas las pones tú y cada limpieza es trazable.

## Por qué existe

La Papelera de Windows solo se vacía cuando lo haces tú. Así, decenas de miles de archivos temporales van comiendo el disco C:, y cuando te das cuenta ya es tarde.

La mayoría de limpiadores instalan un servicio, permanecen residentes, escanean todo el disco, muestran anuncios y ofrecen una "optimización profunda". Solo querías que la Papelera no se acumulara y acabas con algo aún más pesado de mantener.

BinTimer hace una sola cosa: **vigila la Papelera, limpia cuando se cumple una regla, lo registra y vuelve a quedarse quieto en la bandeja.**

- **Tres reglas independientes**：tamaño ≥ X MB, elementos ≥ Y, antigüedad ≥ Z horas; cualquiera dispara la limpieza
- **Protección contra borrado accidental**：se omiten los elementos borrados en las últimas N horas; antes de limpiar lee la hora real de borrado de cada uno y conserva íntegros los del periodo de protección
- **Historial trazable**：se registran el espacio liberado, los elementos eliminados y la regla activada, con la lista de la última limpieza disponible
- **Portátil y limpio**：un exe, se abre con doble clic; se desinstala borrando el archivo; sin escritura en la carpeta del programa ni servicio; config y registros en `%APPDATA%\BinTimer`
- **Casi sin memoria en reposo**：el conjunto de trabajo se libera tras cada pasada (medido hasta 0,2 MB)
- **Sin red por defecto**：ninguna petición salvo la comprobación de actualización; verifícalo con `grep -r "Http\|Socket"`; no lee el contenido de tus archivos, solo los metadatos de la Papelera
- **Nueve idiomas de interfaz**：chino, inglés, japonés, coreano, portugués, español, francés, italiano y ruso, cambio con un clic y elección recordada

## Capturas

<p align="center">
  <img src="assets/screenshot-settings-en.png" width="288" alt="Ajustes (inglés)" />
  &nbsp;&nbsp;
  <img src="assets/screenshot-history-en.png" width="288" alt="Historial (inglés)" />
</p>

<p align="center"><sub>Panel de ajustes · 288px</sub>&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;<sub>Historial · fecha / espacio liberado / elementos / motivo</sub></p>

## Qué hace

| Función | Detalle |
| --- | --- |
| Tres reglas independientes | Tamaño ≥ X MB, elementos ≥ Y, antigüedad ≥ Z horas; cualquiera dispara la limpieza |
| Mínimo consumo | No recorre la Papelera en cada pasada; compara primero las marcas de tiempo de `$Recycle.Bin\<SID>` y solo cuenta si hay cambios |
| Protección antieliminación | Se omiten los elementos borrados en las últimas N horas; la hora real se lee de los metadatos `$I` |
| Rastreable | Historial + última lista (nombre, tamaño, ruta original); `--dry-run` lista sin borrar |
| Fallos claros | Distingue permiso denegado / archivo en uso / bloqueo por antivirus (360, Huorong, Tencent, Defender) |
| Limpieza elevada opcional | Si un antivirus bloquea el proceso normal, una tarea SYSTEM elevada única realiza el borrado (no garantiza evitar el bloqueo a nivel de controlador) |
| Portátil | No escribe en la carpeta del programa ni instala servicio; config y logs en `%APPDATA%\BinTimer` |
| Actualización en línea | Clic derecho en la bandeja → buscar actualizaciones: múltiples espejos, SHA256, auto-reemplazo y reinicio |
| Abrir con un clic | Un clic en el icono de la bandeja abre el panel; botón de minimizar, conservando lo escrito |
| Nueve idiomas | Cambia chino, inglés, japonés, coreano, portugués, español, francés, italiano y ruso desde el menú de la barra de título; la elección se recuerda |
| Instancia única | Volver a abrir solo cierra; sin icono duplicado en la bandeja |

## Empieza en tres pasos

1. Descarga `BinTimer_v1.6.1.0.zip` en [Releases](../../releases/latest) y descomprime donde quieras ([enlace directo](https://github.com/zaowuhub/BinTimer/releases/download/v1.6.1/BinTimer_v1.6.1.0.zip)) (o descargue el [exe único](https://github.com/zaowuhub/BinTimer/releases/download/v1.6.1/BinTimer.exe))
2. Doble clic en `BinTimer.exe`; el icono verde-azulado de la Papelera aparece en la bandeja
3. **Clic** en el icono de la bandeja (o clic derecho → **Ajustes**), ajusta las reglas y **Guarda**

Cuando haya versión nueva, clic derecho en la bandeja → **Buscar actualizaciones…** para actualizar en un clic.

Requisitos: Windows 10 / 11 (8.1 funciona; Win7 necesita .NET Framework 4.x). Sin SDK .NET, sin instalador; la función principal no escribe en el registro (solo el opcional «Iniciar con Windows» escribe la clave `Run`, o usa la tarea `BinTimerStartup` cuando «Limpiar como administrador» está activo).

## Compilar desde el código

Solo hace falta .NET Framework 4.x (`csc.exe` viene con Windows):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

El script primero llama a `make-icons.ps1` para generar los iconos (lógica en `tools\LogoGen.cs`) y luego compila `BinTimer.exe`.

## Argumentos de línea de comandos

| Argumento | Función |
| --- | --- |
| (ninguno) | Inicio normal, residente en la bandeja; instancia única (Mutex), relanzar cierra directo |
| `--dry-run [horas]` | Simulación: lista lo que se limpiaría sin borrar nada |
| `--sysclean [horas]` | Capa elevada: registra y ejecuta una tarea SYSTEM única |
| `--sysclean-worker [horas]` | Borrado real en el lado SYSTEM (lo llama la tarea, no para uso manual) |
| `--update-check` | Solo comprueba versión, sin ventanas; resultado en `%APPDATA%\BinTimer\update-check.txt` |
| `--update-apply` | Actualización silenciosa: descargar → verificar → reemplazar → reiniciar |
| `--diag` | Exporta un paquete de diagnóstico al escritorio; la ruta va a debug.log y diagnostics-path.txt (sin ventanas) |

## Configuración

`%APPDATA%\BinTimer\config.ini` es texto plano editable; los cambios se aplican en la siguiente pasada:

```ini
[General]
Enabled=1          ; interruptor general de la limpieza automática
Interval=60        ; intervalo de comprobación (segundos)
Notify=1           ; aviso de globo tras la limpieza
SystemMode=0       ; 1 = limpiar como administrador (un aviso de elevación por vez)
Auto_Update=1      ; 1 = comprobar actualización en silencio una vez al día; 0 = sin conexión
Language=zh        ; Idioma de la interfaz: zh / en / ja / ko / pt / es / fr / it / ru (el primer arranque sigue el idioma del sistema; luego se recuerda tu elección)

[Rules]
Rule_Size=1        ; regla de tamaño on/off
Size_MB=1024       ; umbral (MB)
Rule_Count=1       ; regla de cantidad on/off
Count=1000         ; umbral (elementos)
Rule_Time=1        ; regla de tiempo on/off
Hours=168          ; umbral (horas)

[Safety]
Keep_Recent=1      ; proteger borrados recientes
Keep_Hours=2       ; ventana de protección (horas)

[State]
Last_Clean=...     ; última limpieza (lo escribe la app)
Last_Update_Check=... ; última comprobación de actualización (lo escribe la app)
```

## Cómo funciona la actualización en línea

Sin servidor ni instalador: un `version.json` en el repositorio y un pequeño `.cmd` que se escribe solo.

<details>
<summary>Expandir: comprobar → descargar → verificar → auto-reemplazo</summary>

1. **Buscar manifiesto**: se prueban tres URLs en orden; la primera que responde es la fuente (GitHub → jsDelivr → jsDelivr de respaldo)
2. **Comparar versión**: solo hay novedad si el `version` del manifiesto supera al `AssemblyVersion`
3. **Descarga**: los `urls` se prueban uno a uno; se para en el primer éxito
4. **Verificación**: el SHA256 del archivo descargado se compara con `sha256`; si no coincide se descarta (anti-secuestro, descarga a medias)
5. **Auto-reemplazo**: el exe nuevo se escribe en `%TEMP%`; un `.cmd` espera 4 s → `move /y` sobrescribe (hasta 10 reintentos) → reinicia → se borra solo
6. **Fallo silencioso**: red caída, 404, verificación fallida: solo una línea en el registro, sin tocar archivos

```json
{
  "version": "1.6.0",
  "date": "2026-12-11",
  "size": 285184,
  "sha256": "10545716…",
  "notes": "what's new, shown in the update dialog (older clients read only this one)",
  "notes_i18n": {
    "zh": "新增 8 种界面语言，标题栏可一键切换",
    "en": "Added 8 UI languages, switchable from the title bar",
    "ja": "UI を 8 言語に拡張、タイトルバーから切り替え可能",
    "ko": "UI 언어 8개 추가, 제목 표시줄에서 전환 가능",
    "pt": "Adicionados 8 idiomas de interface, com troca na barra de título",
    "es": "Añadidos 8 idiomas de interfaz, con cambio desde la barra de título",
    "fr": "8 langues d'interface ajoutées, à basculer depuis la barre de titre",
    "it": "Aggiunte 8 lingue dell'interfaccia, selezionabili dalla barra del titolo",
    "ru": "Добавлены 8 языков интерфейса, переключение из заголовка"
  },
  "urls": [
    "https://cdn.jsdelivr.net/gh/zaowuhub/BinTimer@v1.6.1/dist/BinTimer.bin",
    "https://fastly.jsdelivr.net/gh/zaowuhub/BinTimer@v1.6.1/dist/BinTimer.bin",
    "https://raw.githubusercontent.com/zaowuhub/BinTimer/v1.6.1/dist/BinTimer.bin"
  ]
}
```

`notes_i18n` se elige según el idioma de la interfaz, con retorno a `en`, luego `zh` y por último el campo único `notes`. Las nueve claves son opcionales, pero mantén al menos `zh` y `en` (lo comprueba `verify.ps1`).

> En el espejo va `BinTimer.bin`: jsDelivr rechaza `.exe`, así que el mismo binario usa otra extensión; el SHA256 confirma que el contenido es idéntico.

¿Quieres desconectarlo? Pon `Auto_Update=0` en `config.ini` o bloquea `BinTimer.exe` en el firewall. La comprobación es siempre silenciosa; los fallos no avisan y no afectan a la limpieza.

</details>

## Por qué existe el canal elevado

<details>
<summary>Expandir: cómo los antivirus bloquean el borrado de la Papelera y la solución</summary>

Algunos antivirus (probado: defensa activa de 360 + controlador de filtro) bloquean el borrado de `$Recycle.Bin` por **nivel de confianza del proceso**: los procesos normales, elevados e incluso el `SHEmptyRecycleBin` de Windows reciben "acceso denegado".

**Esta vía no está garantizada.** Al repetir la prueba en la misma máquina en diciembre de 2026, la identidad SYSTEM también fue rechazada (`Denied=3` en el archivo de resultado, bloqueador registrado como 360): las reglas cambian entre versiones, unas dejan pasar a SYSTEM y otras no. Cuando no lo dejan, la única salida es añadir el exe a la lista de confianza o desactivar la protección de la Papelera; el programa no puede saltarse un controlador de filtro, solo registrar quién bloqueó.

Enfoque de este proyecto (`src\SystemClean.cs`):

1. Un proceso normal lanza `BinTimer.exe --sysclean` con `runas`
2. El proceso elevado registra una tarea SYSTEM **única** con `schtasks`
3. El proceso SYSTEM llama al mismo `RecycleBin.EmptySilent()` para borrar de verdad y escribe el resultado en un temporal
4. La tarea se desregistra enseguida; sin script, sin tarea residual

El coste es la elevación: iniciado con permisos normales, cada limpieza pide una confirmación UAC; si "Iniciar con Windows" ya fue promovido a la tarea programada de privilegios máximos, el proceso que arranca al iniciar sesión ya es administrador y no aparece ningún aviso. Cancelar la elevación registra el fallo y espera 30 minutos, sin insistir.

</details>

## Estructura del repositorio

<details>
<summary>Expandir: estructura (C#, un archivo por responsabilidad)</summary>

```
BinTimer/
├─ src/                  ; todo el código fuente
│  ├─ Program.cs         ; entrada + reparto de argumentos + instancia única
│  ├─ TrayContext.cs     ; bandeja, temporizador, reglas, flujo de limpieza
│  ├─ RecycleBin.cs      ; consulta / borrado / ventana de protección / lista
│  ├─ SystemClean.cs     ; canal SYSTEM
│  ├─ Update.cs          ; actualización en línea
│  ├─ SettingsForm.cs    ; panel de ajustes (288px)
│  ├─ HistoryForm.cs     ; historial
│  ├─ Ui.cs              ; paleta estilo PS y controles dibujados a mano
│  ├─ Config.cs          ; lectura/escritura del config.ini
│  ├─ History.cs         ; lectura/escritura del history.log
│  ├─ AutoStart.cs       ; inicio con Windows (HKCU Run)
│  ├─ Lang.cs            ; tabla de idiomas (9)
│  └─ ...
├─ assets/               ; recursos estáticos
├─ docs/                 ; índice por idioma + manual detallado (chino)
├─ build.ps1 / release.ps1 / make-icons.ps1
├─ version.json          ; manifiesto de actualización (generado automáticamente)
├─ tests/BinTimer.Tests/   # pruebas unitarias de lógica pura (dotnet test: parsing / config / historial / idioma)
├─ release-notes/<ver>/    # notas de cada versión en 9 idiomas (release.ps1 genera notes_i18n)
├─ verify.ps1              # verificación de consistencia de la versión (manifiesto · espejo · claves · enlaces)
├─ CONTRIBUTING.md         # guía de contribución y de publicación
├─ .github/workflows/      # CI: compilar/probar/verificar en push, Release al etiquetar
└─ LICENSE
```

</details>

## Preguntas frecuentes

**¿Borra archivos que aún necesito?**
Los recién borrados no se eliminan solos. Las últimas 2 horas están protegidas por defecto, y el plazo es ajustable. Antes de limpiar se lee la hora real de `$I` y se omite lo que esté dentro de la ventana.

**¿Se conecta o envía datos en secreto?**
No se envía nada: la única red es la comprobación de actualización (un `version.json` de unos pocos cientos de bytes y, si hace falta, el exe nuevo). Sin telemetría ni datos del usuario. `Auto_Update=0` lo apaga por completo.

**¿Lee el contenido de mis archivos?**
No. Solo lee los metadatos de la carpeta de la Papelera (hora de borrado, ruta original, tamaño, nombre), nunca abre el archivo.

**¿Por qué a veces falla la limpieza?**
Tres causas comunes: permiso denegado, archivo en uso, bloqueo por antivirus. La app indica cuál es y orienta la solución. Sin avances, se pausa sola en vez de girar en vacío.

**¿Hay que reconfigurar tras mover el exe?**
La config vive en `%APPDATA%\BinTimer` y sigue al usuario; mover el exe no afecta. El inicio con Windows también se mantiene, y tiene dos formas: por defecto escribe la clave `Run` del registro; si está activo «Limpiar como administrador», pasa a usar una tarea programada que se dispara al iniciar sesión (`BinTimerStartup`, ejecutada con privilegios máximos), así el proceso que arranca con el sistema ya es administrador y la limpieza automática nunca necesita mostrar un aviso de UAC. En cualquier caso, si la ruta guardada está desactualizada, el siguiente arranque la reescribe al exe actual (una línea `autostart path repaired` o `autostart migrated to scheduled task` en `debug.log`).

**Dice "editor desconocido" / SmartScreen lo bloquea: ¿es inseguro?**
No. Es un proyecto open source individual sin certificado de firma de código (no tiene sentido pasar ese coste a quien usa una herramienta gratuita), y Windows muestra ese aviso con cualquier exe sin firmar. Para comprobarlo, compara el `sha256` de la página de [Releases](../../releases/latest) o del [`version.json`](version.json) de la raíz con:

```powershell
(Get-FileHash .\BinTimer.exe -Algorithm SHA256).Hash.ToLower()
```

Si coinciden, el archivo no se alteró durante la descarga. Luego pulsa "Más información → Ejecutar de todos modos".

## Limitaciones conocidas

- Solo trata el `$Recycle.Bin` de unidades accesibles localmente; los archivos bloqueados se omiten y suelen limpiarse tras reiniciar
- Los elementos que necesitan privilegios mayores se omiten en lugar de elevarse ( salvo que el modo administrador esté activado)
- La protección depende de los metadatos `$I` de la Papelera; los restos "medio borrados" sin pareja `$I` no tienen hora legible y se tratan como limpiables
- La interfaz se dibuja en píxeles fijos, sin escalado por monitor: con escala de 125%/150% el diseño sigue alineado, pero todo se dibuja al tamaño de 100% y se ve pequeño

## Registro de cambios

- **v1.6.1** — Corrige: limpieza bloqueada reportada como éxito, comprobación de actualizaciones detenida por desfase de marca de tiempo, etiquetas cortadas en 9 idiomas; escalado en DPI alto; inicio elevado con tarea de privilegios máximos (sin UAC por limpieza); metadatos ausentes de la Papelera ahora protegidos
- **v1.6.0** — Añadidos 8 idiomas (japonés, coreano, portugués, español, francés, italiano, ruso); menú de idioma en la barra de título; README dividido por idioma
- **v1.5.1** — Ajustes del panel: etiqueta del intervalo alineada a la izquierda, pista UAC y barra de estado inferior ocultas, renombrada la limpieza elevada, aviso al guardar sin cerrar la ventana
- **v1.5.0** — Abrir con un clic en la bandeja, botón de minimizar, interfaz bilingüe chino/inglés
- **v1.4.0** — Actualización en línea: espejos múltiples, SHA256, reinicio por `.cmd`
- **v1.3.0** — Primera versión abierta: tres reglas, ventana de protección, lista, `--dry-run`, canal elevado

## Sobre el autor

BinTimer es una pequeña herramienta de **[zaowuhub](https://zaowuhub.com)**.

zaowuhub es un panel de organización del escritorio para Windows: agrupa iconos dispersos, se oculta contra el borde, se invoca tocando el extremo de la pantalla, con un mercado de apps que verifica SHA256 automáticamente. Sin servicio, sin controlador, datos solo en local.

- 🌐 Sitio: **[zaowuhub.com](https://zaowuhub.com)**
- 💬 Dudas o ideas: abre un [Issue](../../issues)

## Aviso

Vaciar la Papelera es una operación **irreversible**. La app activa una ventana de protección de 2 horas por defecto y no vacía la Papelera existente en la primera ejecución, pero evalúa el riesgo y haz copia de seguridad de los datos importantes. El autor no se responsabiliza de la pérdida de datos causada por el uso de este software.

## License

[MIT](LICENSE) © 2026 [zaowuhub](https://zaowuhub.com)
