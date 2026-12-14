# rhino-claude

Pide cambios a tu modelo de **Rhino 7** hablando con **Claude**: "haz la tapa 20 mm más
corta", "mueve esto 50 mm", "enséñame la vista superior". Claude trabaja directamente en el
Rhino que tienes abierto.

- Cada cambio se deshace con **un solo Ctrl+Z**.
- Antes de cambiar nada se guarda una **copia de seguridad** del modelo.
- Claude **no puede** guardar, cerrar ni abrir archivos: eso lo haces tú.

## Descargar e instalar

Necesitas Windows 10/11, **Rhino 7** y la aplicación **Claude** para Windows
([claude.ai/download](https://claude.ai/download)).

1. Entra en la **[última versión](https://github.com/mbernet/rhino-claude/releases/latest)** y
   descarga los dos archivos:
   - `RhinoClaude.rhp` (para Rhino)
   - `rhino-claude.mcpb` (para Claude)
2. Sigue la **[guía de instalación](docs/instalacion.md)**: son unos 5 minutos. Windows
   bloquea el plugin al descargarlo; la guía explica cómo desbloquearlo.

> Estado: probado en Rhino 7.33 / Windows 11 (instalación, conexión y un primer modelado).
> Si algo falla, la [lista de comprobaciones](docs/prueba-en-windows.md) ayuda a encontrar dónde.

---

## Para desarrolladores

```
Claude Desktop ──stdio/MCP──▶ rhino-claude-mcp.exe (Rust) ──TCP 127.0.0.1:8765──▶ RhinoClaude.rhp (C#, dentro de Rhino 7)
```

- Diseño completo: [docs/spec.md](docs/spec.md)
- Trozos y notas de cada uno: [docs/chunks.md](docs/chunks.md)
- Guía para la usuaria: [docs/instalacion.md](docs/instalacion.md)
- Prueba en Windows con Rhino real: [docs/prueba-en-windows.md](docs/prueba-en-windows.md)

### Estructura

| Carpeta | Qué hay |
|---|---|
| `server/` | Servidor MCP en Rust (`mcp.rs` protocolo, `tools.rs` herramientas, `bridge.rs` cliente del plugin, `guard.rs` filtro de scripts, `instructions.md` instrucciones para Claude) |
| `bridge/RhinoClaude.Core/` | Lógica del plugin sin Rhino: JSON, despachador, servidor TCP, token, copias de seguridad |
| `bridge/RhinoClaude/` | Plugin de Rhino 7 (net48, RhinoCommon 7.0). Incluye el Core compilado dentro |
| `bridge/FakeRhino/` | Rhino falso para la prueba de extremo a extremo |
| `packaging/manifest.json` | Manifiesto de la extensión `.mcpb` |
| `tests/e2e.sh` | Prueba de extremo a extremo (Rust real ↔ Core real) |

### Compilar y probar (macOS)

Requisitos: Rust con rustup y el target `x86_64-pc-windows-gnu`, `mingw-w64`, .NET SDK,
Node (para `npx @anthropic-ai/mcpb`), `jq`.

```bash
./build.sh      # pasa todos los tests y deja dist/rhino-claude.mcpb y dist/RhinoClaude.rhp
```

Por separado:

```bash
(cd server && cargo test)
dotnet test bridge/RhinoClaude.Core.Tests
tests/e2e.sh
```

Si cargo viene de Homebrew, no ve el target de Windows; `build.sh` usa el de rustup
(`RUSTUP_TOOLCHAIN_DIR` para cambiarlo).
