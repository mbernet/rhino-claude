#!/bin/bash
# Prueba de extremo a extremo en Mac: el servidor MCP real (Rust) habla con el servidor
# TCP real del plugin (Core C#), que responde con datos falsos en lugar de Rhino.
set -euo pipefail
ROOT=$(cd "$(dirname "$0")/.." && pwd)
WORK=$(mktemp -d)
trap 'exec 3>&- 2>/dev/null || true; rm -rf "$WORK"' EXIT

(cd "$ROOT/server" && cargo build -q)
dotnet build -v q "$ROOT/bridge/FakeRhino" >/dev/null
MCP="$ROOT/server/target/debug/rhino-claude-mcp"
FAKE_DLL="$ROOT/bridge/FakeRhino/bin/Debug/net11.0/FakeRhino.dll"

FAILS=0
check() { # check <descripción> <filtro jq que debe dar true> <json>
  if [ "$(jq -r "try ($2) catch false" <<<"$3")" = "true" ]; then echo "  ok   $1"
  else echo "  FALLA $1"; jq -c . <<<"$3" | cut -c1-400; FAILS=$((FAILS+1)); fi
}

# Lanza el MCP con las líneas recibidas y devuelve la respuesta de cada id en un objeto {id: resp}.
mcp() { # mcp <token_file> <port> <líneas…>
  local tf=$1 port=$2; shift 2
  { echo '{"jsonrpc":"2.0","id":0,"method":"initialize","params":{"protocolVersion":"2025-06-18"}}'
    echo '{"jsonrpc":"2.0","method":"notifications/initialized"}'
    printf '%s\n' "$@"; } |
    RHINO_CLAUDE_TOKEN_FILE=$tf RHINO_CLAUDE_PORT=$port "$MCP" | jq -s 'map({(.id|tostring): .}) | add'
}
tool() { # tool <id> <nombre> <args-json>
  echo "{\"jsonrpc\":\"2.0\",\"id\":$1,\"method\":\"tools/call\",\"params\":{\"name\":\"$2\",\"arguments\":$3}}"
}

# Arranca el Rhino falso; su stdin queda abierto en el descriptor 3 hasta el final.
mkfifo "$WORK/in"
dotnet "$FAKE_DLL" "$WORK/token.txt" <"$WORK/in" >"$WORK/port" &
exec 3>"$WORK/in"
for _ in $(seq 50); do [ -s "$WORK/port" ] && break; sleep 0.1; done
PORT=$(head -1 "$WORK/port")
[ -n "$PORT" ] || { echo "El Rhino falso no ha arrancado."; exit 1; }
echo "Rhino falso en el puerto $PORT"

R=$(mcp "$WORK/token.txt" "$PORT" \
  "$(tool 1 rhino_status '{}')" \
  "$(tool 2 rhino_list_objects '{"layer":"Base"}')" \
  "$(tool 3 rhino_capture '{"view":"Top"}')" \
  "$(tool 4 rhino_run_script '{"code":"print(1)","description":"probar"}')" \
  "$(tool 5 rhino_run_script '{"code":"raise Exception()","description":"fallar"}')" \
  "$(tool 6 rhino_run_script '{"code":"import os\nos.remove(p)","description":"borrar"}')" \
  "$(tool 7 rhino_undo '{"steps":2}')")

check "initialize"                       '.["0"].result.serverInfo.name == "rhino-claude"' "$R"
check "estado llega al plugin"           '.["1"].result.isError == false and (.["1"].result.content[0].text | fromjson | .rhino_version == "fake")' "$R"
check "argumentos llegan al plugin"      '.["2"].result.content[0].text | fromjson | .layer == "Base"' "$R"
check "captura vuelve como imagen PNG"   '.["3"].result.content[0].type == "image" and .["3"].result.content[0].mimeType == "image/png"' "$R"
check "script correcto"                  '.["4"].result.isError == false and (.["4"].result.content[0].text | fromjson | .output == "ran 8")' "$R"
check "script con error → isError"       '.["5"].result.isError == true and (.["5"].result.content[0].text | contains("script_error"))' "$R"
check "script peligroso bloqueado"       '.["6"].result.isError == true' "$R"
check "deshacer con parámetros"          '.["7"].result.content[0].text | fromjson | .undone == 2' "$R"

echo "otro-token" >"$WORK/bad.txt"
R=$(mcp "$WORK/bad.txt" "$PORT" "$(tool 1 rhino_status '{}')")
check "token incorrecto rechazado"       '.["1"].result.isError == true and (.["1"].result.content[0].text | contains("unauthorized"))' "$R"

exec 3>&-
wait
R=$(mcp "$WORK/token.txt" "$PORT" "$(tool 1 rhino_status '{}')")
check "Rhino cerrado → mensaje claro"    '.["1"].result.isError == true and (.["1"].result.content[0].text | contains("Rhino 7 no está abierto"))' "$R"

if [ "$FAILS" -ne 0 ]; then echo "$FAILS fallos."; exit 1; fi
echo "Todo bien."
