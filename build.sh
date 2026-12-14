#!/bin/bash
# Compila y empaqueta todo para Windows en dist/:
#   dist/rhino-claude.mcpb   extensión de Claude Desktop (doble clic)
#   dist/RhinoClaude.rhp     plugin de Rhino 7 (arrastrar a Rhino)
# Antes pasa todos los tests. Uso: ./build.sh
set -euo pipefail
ROOT=$(cd "$(dirname "$0")" && pwd)
DIST="$ROOT/dist"
# Cargo/rustc de Homebrew no tienen el target de Windows: usa los de rustup.
TOOLCHAIN=${RUSTUP_TOOLCHAIN_DIR:-$HOME/.rustup/toolchains/stable-aarch64-apple-darwin}

echo "== Tests"
(cd "$ROOT/server" && cargo test -q 2>&1 | grep -E "^test result" | grep -v " 0 passed" || true)
(cd "$ROOT/server" && cargo test -q >/dev/null)
dotnet test -v q "$ROOT/bridge/RhinoClaude.Core.Tests" | grep -E "Passed!|Failed!"
"$ROOT/tests/e2e.sh" | tail -1

echo "== Servidor MCP para Windows"
(cd "$ROOT/server" && RUSTC="$TOOLCHAIN/bin/rustc" "$TOOLCHAIN/bin/cargo" build -q --release --target x86_64-pc-windows-gnu)
EXE="$ROOT/server/target/x86_64-pc-windows-gnu/release/rhino-claude-mcp.exe"

echo "== Plugin de Rhino 7"
dotnet build -v q -c Release "$ROOT/bridge/RhinoClaude" >/dev/null
RHP="$ROOT/bridge/RhinoClaude/bin/Release/net48/RhinoClaude.rhp"

echo "== Paquete"
rm -rf "$DIST"
mkdir -p "$DIST/mcpb/server"
cp "$ROOT/packaging/manifest.json" "$DIST/mcpb/"
cp "$EXE" "$DIST/mcpb/server/"
npx -y @anthropic-ai/mcpb validate "$DIST/mcpb/manifest.json" >/dev/null
npx -y @anthropic-ai/mcpb pack "$DIST/mcpb" "$DIST/rhino-claude.mcpb" >/dev/null
rm -rf "$DIST/mcpb"
cp "$RHP" "$DIST/"
[ -f "$ROOT/docs/instalacion.md" ] && cp "$ROOT/docs/instalacion.md" "$DIST/LEEME-instalacion.md"

ls -lh "$DIST"
