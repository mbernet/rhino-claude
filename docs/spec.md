# rhino-claude: Claude Desktop ↔ Rhino 7

## Objetivo

Que una persona no técnica, con Rhino 7 en Windows, pueda pedir cambios a su modelo
hablando con Claude Desktop ("haz la tapa 20 mm más corta", "mueve esto 50 mm") y que
Claude los haga directamente en el Rhino abierto, sin que ella vea código.

## Usuaria y entorno

- Rhino 7 (desarrollado pensando en 7.33), Windows 10/11 x64, unidades en mm.
- Usa Claude Desktop. Nunca toca terminal ni archivos de configuración.
- Trabaja sobre piezas importadas (B-reps sin historial, muchas de SolidWorks) y también
  explora formas propias (superficies libres).

## Arquitectura

```
Claude Desktop ──stdio/MCP──▶ rhino-claude-mcp.exe (Rust) ──TCP 127.0.0.1──▶ RhinoClaude.rhp (C#, dentro de Rhino 7)
```

1. **RhinoClaude.rhp** (plugin de Rhino 7, C#, .NET Framework 4.8, RhinoCommon 7).
   - Se carga al arrancar Rhino y abre un servidor TCP en `127.0.0.1:8765`
     (configurable con la variable `RHINO_CLAUDE_PORT`).
   - Genera un token aleatorio y lo guarda en `%APPDATA%\RhinoClaude\token.txt`.
     Toda petición debe llevar ese token: evita que otro proceso local controle Rhino.
   - Ejecuta cada petición en el hilo de la interfaz de Rhino.
   - La lógica que no depende de Rhino (JSON, protocolo, servidor TCP, rotación de
     copias) vive en **RhinoClaude.Core** (netstandard2.0) y tiene tests que corren en Mac.
2. **rhino-claude-mcp.exe** (Rust, un único ejecutable sin dependencias).
   - Servidor MCP por stdio, lanzado por Claude Desktop.
   - Traduce cada herramienta MCP a una petición al plugin.
   - Si Rhino no está abierto o el plugin no responde, devuelve un error claro para que
     Claude le diga a la usuaria qué hacer ("abre Rhino 7").
3. **Paquete**: `rhino-claude.mcpb` (extensión de Claude Desktop, instalación con doble
   clic) + `RhinoClaude.rhp` (se arrastra a Rhino una vez) + guía de instalación.

## Protocolo plugin ↔ servidor MCP

JSON, una línea por mensaje (terminada en `\n`), UTF-8. Una conexión puede llevar varias
peticiones en serie.

Petición:
```json
{"id": 1, "token": "…", "method": "get_selection", "params": {}}
```
Respuesta correcta / error:
```json
{"id": 1, "result": { … }}
{"id": 1, "error": {"code": "not_found", "message": "…"}}
```
Códigos de error: `bad_request`, `unauthorized`, `unknown_method`, `script_error`,
`no_document`, `internal`.

### Métodos

| Método | Params | Resultado |
|---|---|---|
| `ping` | — | `{rhino_version, plugin_version, document}` |
| `document_info` | — | `{path, units, tolerance, layers:[{name, full_path, visible, locked, object_count}], object_count}` |
| `list_objects` | `{layer?, type?, selected_only?, name?, limit? (200)}` | `{objects:[{id, type, layer, name, bbox:{min,max}}], total, truncated}` |
| `get_selection` | — | igual que `list_objects` con solo los seleccionados |
| `capture_view` | `{view? ("Perspective"), width? (1200), height? (800), display_mode?, zoom_to?: "all"\|"selected"\|null}` | `{png_base64, view, width, height}` |
| `run_script` | `{code, description}` | `{ok, output, undo_label, backup_path, objects_added, objects_deleted, objects_modified}` |
| `undo` | `{steps? (1)}` | `{undone}` |

### `run_script`

- Ejecuta IronPython 2.7 dentro de Rhino (`Rhino.Runtime.PythonScript`), con
  `rhinoscriptsyntax`, `Rhino` y `scriptcontext` disponibles. Se captura lo que el script
  imprime.
- Todo el script queda en **un solo paso de deshacer** (`BeginUndoRecord`/`EndUndoRecord`)
  con la etiqueta `Claude: <description>`.
- Antes de ejecutar se guarda una **copia de seguridad** del documento en
  `Documentos\RhinoClaude\copias\<nombre>-<fecha>.3dm`. Se guardan las 10 últimas por documento.
- Si el script falla, se deshace lo que hubiera hecho y se devuelve `script_error` con
  el traceback.
- El servidor MCP rechaza antes de enviar los scripts que contengan operaciones
  peligrosas (cerrar o guardar el documento, salir de Rhino, borrar archivos). Es una
  protección contra accidentes, no una barrera de seguridad.

## Herramientas MCP

| Herramienta | Qué hace |
|---|---|
| `rhino_status` | Comprueba que Rhino está abierto y qué documento tiene. |
| `rhino_document` | Capas, unidades y número de objetos. |
| `rhino_list_objects` | Busca objetos por capa, tipo o nombre. |
| `rhino_selection` | Lo que la usuaria tiene seleccionado ("esto"). |
| `rhino_capture` | Imagen PNG de una vista (devuelta como imagen MCP). |
| `rhino_run_script` | Ejecuta un cambio (IronPython) como un solo paso de deshacer. |
| `rhino_undo` | Deshace los últimos cambios. |

El servidor envía en `initialize` unas instrucciones para Claude (en español):
- Hablar con la usuaria sin jerga técnica; nunca mostrarle código.
- "Esto" = la selección actual: llamar a `rhino_selection`.
- Un cambio pedido = una llamada a `rhino_run_script` con una descripción corta.
- Después de cada cambio, `rhino_capture` para comprobar el resultado antes de responder.
- IronPython 2.7: sin f-strings; preferir `rhinoscriptsyntax`; unidades del documento.
- No guardar, cerrar ni exportar sobre archivos existentes salvo que lo pida.

## Fuera de alcance (primera versión)

- Panel de chat dentro de Rhino.
- Rhino 8 / macOS.
- Planos y exportación como herramientas propias (se hacen con `rhino_run_script`).

## Verificación

- Rust: `cargo test` (servidor MCP probado contra un plugin falso por TCP).
- C#: `dotnet test` del Core en Mac; el plugin `.rhp` se compila contra RhinoCommon 7.
- Prueba de extremo a extremo en Mac: servidor Rust ↔ servidor TCP del Core con
  métodos falsos.
- Prueba real en Windows con Rhino 7: checklist en `docs/prueba-en-windows.md`.
