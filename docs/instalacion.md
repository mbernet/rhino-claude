# Claude + Rhino 7: instalación

Con esto puedes pedirle cambios a tu modelo de Rhino hablando con Claude, por ejemplo:
"haz la tapa 20 mm más corta" o "mueve los soportes 50 mm hacia dentro".

Se instala una sola vez. Son dos archivos:

- **RhinoClaude.rhp**: se instala en Rhino.
- **rhino-claude.mcpb**: se instala en Claude.

## Antes de empezar

- Rhino 7 instalado.
- La aplicación **Claude** para Windows instalada y con tu cuenta iniciada
  (se descarga en claude.ai/download).

## 1. Instalar en Rhino

Windows bloquea los plugins que llegan por internet, así que primero hay que
desbloquearlo. Lo más seguro es hacerlo con PowerShell (no hace falta saber usarlo:
solo copiar y pegar).

1. Cierra Rhino.
2. Abre la carpeta donde has descargado `RhinoClaude.rhp` (normalmente **Descargas**).
3. Haz clic derecho en una **zona vacía** de la carpeta (no encima de un archivo) →
   **Abrir en Terminal**.
4. Pega estas tres líneas y pulsa **Intro**:

   ```powershell
   New-Item -ItemType Directory -Force C:\RhinoClaude | Out-Null
   Copy-Item .\RhinoClaude.rhp C:\RhinoClaude\
   Unblock-File C:\RhinoClaude\RhinoClaude.rhp
   ```

   Copian el plugin a la carpeta `C:\RhinoClaude` y lo desbloquean. Si no sale nada en
   rojo, ha ido bien. (Esa carpeta no está en OneDrive a propósito: si OneDrive deja el
   archivo "solo en la nube", Rhino no puede cargarlo.)
5. Abre Rhino 7 y escribe `_PlugInManager` en la línea de comandos → **Intro**.
6. Pulsa **Install…**, escribe `C:\RhinoClaude` en la barra de dirección de arriba,
   pulsa Intro y elige `RhinoClaude.rhp`.
7. Para comprobarlo, escribe `RhinoClaude` en la línea de comandos → **Intro**. Debe
   salir una ventana: **"Todo bien: Claude ya puede trabajar con Rhino."**

A partir de ahora se carga solo cada vez que abras Rhino. No borres la carpeta
`C:\RhinoClaude`.

## 2. Instalar en Claude

1. Haz doble clic en `rhino-claude.mcpb`. Se abre Claude y te pregunta si quieres
   instalar la extensión **Rhino 7**: pulsa **Instalar**.
   - Si no se abre solo: en Claude ve a **Configuración → Extensiones** y arrastra el
     archivo ahí.
2. Cierra Claude del todo y vuelve a abrirlo.

## 3. Primera prueba

1. Abre Rhino 7 con un modelo (mejor una copia, para probar con calma).
2. En Claude, abre una conversación nueva y escribe:
   **"¿Qué tengo abierto en Rhino?"**
3. La primera vez Claude te pedirá permiso para usar Rhino. Puedes pulsar
   **Permitir siempre** para que no lo vuelva a preguntar.
4. Claude te dirá qué capas y piezas hay, y puede enseñarte una imagen de la vista.

## Cómo pedir cosas

- **"Esto"**: selecciona la pieza en Rhino y luego escribe en Claude, por ejemplo
  "haz esto 10 mm más grueso".
- Puedes pedir cosas por capa: "oculta la capa Tornillos", "¿cuánto mide la Base?".
- Para probar ideas sin estropear nada: "haz una copia de la tapa en una capa nueva y
  prueba con los cantos redondeados".
- Claude mira el resultado después de cada cambio, pero **revísalo tú también**.

## Si algo sale mal

- **Deshacer**: cada cambio de Claude se deshace con **un solo Ctrl+Z** en Rhino.
  En el historial aparece como "Claude: …". También puedes decirle a Claude "deshazlo".
- **Copias de seguridad**: antes de cambiar nada se guarda una copia del modelo en
  `Documentos\RhinoClaude\copias` (como mucho una cada 5 minutos; se guardan las 10
  últimas de cada modelo).
- **Claude dice que Rhino no está abierto**: comprueba que Rhino está abierto. Si lo
  está, escribe `RhinoClaude` en la línea de comandos de Rhino y pulsa Intro: la ventana
  que sale dice si la conexión funciona. Vuelve a preguntar en Claude.
- **Rhino dice "This plug-in came from another computer and is blocked"**: no se hizo el
  paso 1.4. Repítelo y vuelve a instalar.
- **Rhino dice "ID already in use"**: Rhino recuerda un intento anterior. Cierra Rhino,
  abre PowerShell, pega esta línea y vuelve a instalar (paso 1.5):

  ```powershell
  Get-ChildItem "HKCU:\Software\McNeel\Rhinoceros\7.0\Plug-ins" | Where-Object { $_.PSChildName -match '6f3a2c1e' } | Remove-Item -Recurse
  ```
- **Claude no tiene la herramienta de Rhino**: en Claude, **Configuración → Extensiones**,
  comprueba que **Rhino 7** está activada y reinicia Claude.
- Claude **no puede** guardar, cerrar ni abrir archivos de Rhino: eso lo haces tú.
