# Trozos

Estado: `[ ]` pendiente · `[x]` hecho. Un trozo por iteración, en orden.

- [x] **0. Herramientas y esqueleto.** Instalar .NET SDK, mingw-w64 y el target Rust
  `x86_64-pc-windows-gnu`. Crear `server/` (cargo) y `bridge/` (soluciones .NET).
- [x] **1. MCP por stdio (Rust).** `initialize` (con instrucciones), `tools/list`, `ping`,
  notificaciones, errores JSON-RPC. Tests.
- [x] **2. Cliente del plugin (Rust).** TCP, una línea por mensaje, token, timeouts, error
  claro si Rhino no está abierto. Tests contra un servidor falso.
- [x] **3. Herramientas MCP (Rust).** `tools/call` → métodos del plugin; captura como
  imagen; filtro de scripts peligrosos. Tests.
- [x] **4. Core C#: JSON y protocolo.** Lector/escritor JSON propio, parseo de
  peticiones, respuestas y errores, despacho por método, comprobación del token. xunit.
- [x] **5. Core C#: servidor TCP.** Escucha en 127.0.0.1, varias peticiones por conexión,
  ejecución a través de un despachador de hilo inyectable. Rotación de copias. Tests con
  socket real.
- [x] **6. Plugin Rhino 7 (.rhp).** Métodos reales con RhinoCommon: ping, document_info,
  list_objects, get_selection, capture_view, run_script (deshacer + copia + salida),
  undo. Compila contra RhinoCommon 7.
- [x] **7. Extremo a extremo en Mac.** Test de integración: binario Rust ↔ servidor del
  Core con métodos falsos.
- [x] **8. Empaquetado Windows.** `.exe` cruzado, `.mcpb`, `.rhp`, script `build.sh` que
  deja todo en `dist/`.
- [x] **9. Documentación.** Guía de instalación para la usuaria y checklist de prueba en
  Windows.

## Notas

- **0:** .NET SDK 11 por Homebrew (fórmula `dotnet`; el cask pide contraseña). El plugin
  compila contra RhinoCommon **7.0.20314.3001** (el más antiguo de Rhino 7) para que cargue
  en cualquier Rhino 7; 7.33 no está en NuGet. Cargo/rustc de Homebrew tapan a rustup: para
  Windows usar `RUSTC=~/.rustup/toolchains/stable-aarch64-apple-darwin/bin/rustc
  ~/.rustup/toolchains/stable-aarch64-apple-darwin/bin/cargo build --target x86_64-pc-windows-gnu`.
  El `.exe` cruzado ya sale (PE32+ x86-64).
- **1:** MCP hecho a mano con `serde_json` (sin SDK): `server/src/mcp.rs` (`Server::handle_line`),
  definiciones en `server/src/tools.rs`, instrucciones para Claude en
  `server/src/instructions.md`. Versiones aceptadas: 2025-06-18, 2025-03-26, 2024-11-05
  (si piden otra, responde con la más nueva). 7 tests (`tests/mcp_protocol.rs`,
  `tests/stdio.rs` lanza el binario real). Clippy limpio.
- **2:** `server/src/bridge.rs`. Puerto `RHINO_CLAUDE_PORT` (8765), token en
  `RHINO_CLAUDE_TOKEN_FILE` o `%APPDATA%\RhinoClaude\token.txt`, leído en cada conexión
  nueva (si Rhino se reinicia, cambia). Reutiliza la conexión y reintenta una vez si se
  cayó. Espera hasta 180 s por respuesta. Los mensajes de error (`Display`) ya están
  pensados para que Claude se los explique a la usuaria. 7 tests contra un plugin falso
  (`tests/common/mod.rs`).
- **3:** `tools/call` en `server/src/mcp.rs`; filtro en `server/src/guard.rs` (llamadas
  prohibidas: borrar archivos, salir, abrir/nuevo documento; comandos de Rhino lanzados con
  `Command(`/`RunScript(` prohibidos: Save*, Close, Exit, Quit, New, Open, Purge). Los
  errores de Rhino llegan a Claude como `isError` de la herramienta (no error JSON-RPC),
  para que pueda reaccionar. La captura se devuelve como imagen MCP + un texto. 9 tests en
  `tests/tools_call.rs`; 23 en total.
- **4:** `bridge/RhinoClaude.Core`: `Json` (propio, sin dependencias, números con punto
  sea cual sea la cultura de Windows; NaN → null), `Dispatcher` (token comparado en tiempo
  constante, `BridgeException(code, msg)` → error con ese código, cualquier otra excepción →
  `internal`), `Params` (lectura con defecto; tipo erróneo → `bad_request`). C# 7.3 para que
  compile igual en el plugin net48. 12 tests xunit.
- **5:** `BridgeServer` (solo 127.0.0.1, un hilo por conexión, cada petición pasa por
  `IUiInvoker` para ejecutarse en el hilo de Rhino), `TokenFile.Create` (64 hex aleatorios),
  `Backups.Save` (nombre `<doc>-yyyyMMdd-HHmmss.3dm`, quita caracteres que Windows no admite,
  guarda 10 por documento sin tocar las de otros). 20 tests, estables en 4 pasadas.
- **6:** `bridge/RhinoClaude/` → `RhinoClaude.rhp`, **un solo archivo** (el Core se compila
  dentro). Cada API se comprobó en el XML de RhinoCommon 7.0 antes de usarla; compila sin
  avisos. **Sin probar en Rhino real**: puntos a vigilar en Windows:
  - `PythonScript.ExecuteScript` + `ScriptContextDoc` (que `rhinoscriptsyntax` vea el documento).
  - Scripts que lanzan comandos (`rs.Command`) dentro de nuestro `BeginUndoRecord`.
  - Si el script falla, solo se llama a `doc.Undo()` si hubo cambios (para no deshacer
    trabajo anterior de la usuaria).
  - Copia de seguridad: como mucho una cada 5 minutos por documento (un modelo real puede pesar 70 MB),
    sin mallas de render, sin cambiar la ruta del documento (`UpdateDocumentPath = false`).
  - `capture_view` restaura cámara y modo de visualización tras capturar.
  - Comando `RhinoClaude` en Rhino: reinicia la conexión e informa en la línea de comandos.
- **7:** `tests/e2e.sh`: compila y lanza el binario Rust real y `bridge/FakeRhino` (Core real
  con respuestas falsas), y comprueba 10 casos con `jq`: estado, argumentos, captura como PNG,
  script bien/mal/peligroso, deshacer, token incorrecto y Rhino cerrado. Pasa (estable en 2
  pasadas). El Rhino falso se lanza con `dotnet FakeRhino.dll`: el lanzador nativo no encuentra
  el .NET de Homebrew sin `DOTNET_ROOT`.
- **8:** `./build.sh` pasa todos los tests (Rust, C#, e2e) y deja en `dist/`:
  `rhino-claude.mcpb` (596 KB: manifiesto + `server/rhino-claude-mcp.exe`) y `RhinoClaude.rhp`
  (32 KB). Manifiesto en `packaging/manifest.json` (versión 0.3), validado y empaquetado con el
  CLI oficial `@anthropic-ai/mcpb`; `tests/manifest.rs` comprueba que versión y herramientas
  coinciden con el servidor. El `.exe` solo importa DLL del sistema (KERNEL32, UCRT, WS2_32…).
  Sin icono (opcional). Pendiente de confirmar en Windows: que Claude Desktop resuelva
  `${__dirname}` en `command`.
- **9:** `docs/instalacion.md` (para la usuaria; `build.sh` la copia a
  `dist/LEEME-instalacion.md`), `docs/prueba-en-windows.md` (checklist con el riesgo que cubre
  cada paso y qué cambiar si `${__dirname}` falla), `README.md`. Al escribir el caso "dos Rhino
  abiertos" apareció un fallo real: el segundo Rhino pisaba el token del primero antes de
  descubrir que el puerto estaba ocupado. Corregido: el token se escribe solo después de
  `server.Start()` (`TokenFile.NewToken` / `TokenFile.Write`, test nuevo; 21 tests C#).
