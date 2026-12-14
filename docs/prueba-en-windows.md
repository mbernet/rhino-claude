# Prueba en Windows (Rhino 7 real)

Lo que no se ha podido probar en Mac. Hazlo en orden, con una **copia** del modelo.
Apunta el resultado de cada paso; si uno falla, para y mira los registros.

## Registros útiles

- Claude Desktop: `%APPDATA%\Claude\logs\mcp-server-Rhino 7.log` (o el `mcp*.log` más reciente).
- Rhino: la línea de comandos (F2 para ver el historial).
- Token: `%APPDATA%\RhinoClaude\token.txt` (debe existir con Rhino abierto).

## 1. Instalación

| # | Paso | Esperado | Riesgo que cubre |
|---|---|---|---|
| 1.1 | Arrastrar `RhinoClaude.rhp` a Rhino 7.33 | "RhinoClaude: listo para Claude (puerto 8765)" | Compilado contra RhinoCommon 7.0 |
| 1.2 | Cerrar y abrir Rhino | El mensaje vuelve a salir solo | `LoadTime = AtStartup` |
| 1.3 | Doble clic en `rhino-claude.mcpb` | Claude Desktop ofrece instalar "Rhino 7" | Manifiesto `.mcpb` |
| 1.4 | Conversación nueva: "¿qué tengo abierto en Rhino?" | Responde con el nombre del documento | `${__dirname}` en `command`, `.exe` arranca |

Si 1.4 falla con "no se encuentra el ejecutable": cambiar en `packaging/manifest.json`
`command` a `server/rhino-claude-mcp.exe` (relativo) y reempaquetar con `./build.sh`.

## 2. Lectura

| # | Pedir a Claude | Esperado |
|---|---|---|
| 2.1 | "¿Qué capas tiene el modelo?" | Las capas con número de objetos |
| 2.2 | Seleccionar una pieza → "¿cuánto mide esto?" | Medidas de la caja envolvente |
| 2.3 | "Enséñame la vista superior" | Imagen de la vista Top; la vista de Rhino no se mueve |
| 2.4 | "Enséñame todo en modo alámbrico" | Imagen en Wireframe; Rhino vuelve a su modo anterior |

## 3. Cambios

| # | Pedir a Claude | Esperado | Riesgo |
|---|---|---|---|
| 3.1 | "Crea una caja de 100×100×100 en el origen" | Aparece la caja | `PythonScript` + `ScriptContextDoc` |
| 3.2 | Ctrl+Z en Rhino | Desaparece con **un** Ctrl+Z; historial "Claude: …" | `BeginUndoRecord` |
| 3.3 | Seleccionar algo → "muévelo 50 mm en X" | Se mueve; un Ctrl+Z lo devuelve | — |
| 3.4 | "Une estas dos piezas" (usa `rs.Command("_BooleanUnion")`) | Funciona y se deshace con un Ctrl+Z | Comandos dentro del registro de deshacer |
| 3.5 | Pedir algo que obligue a un error (o decirle "ejecuta un script que falle a mitad tras crear un punto") | Error explicado; el punto **no** queda en el modelo; el cambio anterior del usuario **sigue** | Deshacer parcial sin tocar trabajo previo |
| 3.6 | Mirar `Documentos\RhinoClaude\copias` | Hay una copia `.3dm` con fecha; abre bien en Rhino; el documento abierto **no** ha cambiado de nombre | `Write3dmFile` con `UpdateDocumentPath = false` |
| 3.7 | "Guarda el archivo" | Claude explica que no puede; nada se guarda | Filtro de scripts |

## 4. Situaciones raras

| # | Situación | Esperado |
|---|---|---|
| 4.1 | Cerrar Rhino y preguntar a Claude | "Rhino no está abierto…", sin colgarse |
| 4.2 | Volver a abrir Rhino y preguntar | Funciona sin reiniciar Claude (token nuevo) |
| 4.3 | Con un comando de Rhino a medias (p. ej. `Move` esperando un punto), pedir algo a Claude | Anotar qué pasa (no está cubierto) |
| 4.4 | Con un modelo grande (~70 MB): un cambio | Anotar cuánto tarda (incluye la copia de seguridad) |
| 4.5 | Dos Rhino abiertos a la vez | El segundo avisa de que no ha podido arrancar; el primero sigue funcionando |

## Resultados de la primera prueba (v0.1.0, Rhino 7.33)

- 1.1: Windows bloqueó el `.rhp` y la casilla "Desbloquear" no aparecía en Propiedades
  (archivo dentro de OneDrive). Solución: `Unblock-File` en PowerShell (ruta entre comillas).
- Arrastrar después otra copia dio "ID already in use" y el plugin no aparecía en la lista.
  Se instaló bien con **Install…** desde `C:\RhinoClaude`.
- El comando `RhinoClaude` funcionaba pero su mensaje se perdía en la línea de comandos;
  la conexión se confirmó con `Test-NetConnection 127.0.0.1 -Port 8765` → True.
  **v0.1.1:** el comando muestra una ventana con el resultado.
- 1.3 y 1.4: extensión instalada, Claude conecta (`${__dirname}` funciona).
- 3.1: Claude modeló algo sencillo en Rhino. Funciona de extremo a extremo.
- Pendiente: 2.x, 3.2–3.7 y 4.x.
