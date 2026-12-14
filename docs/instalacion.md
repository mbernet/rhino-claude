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

1. Copia `RhinoClaude.rhp` a una carpeta donde se vaya a quedar, por ejemplo
   `Documentos\RhinoClaude`. **No lo borres después**: Rhino lo carga desde ahí.
2. Haz clic derecho sobre el archivo → **Propiedades**. Si abajo aparece **Desbloquear**,
   márcalo y pulsa **Aceptar**. (Windows bloquea los archivos que llegan por internet.)
3. Abre Rhino 7 y **arrastra el archivo a la ventana de Rhino**.
4. En la línea de comandos de Rhino debe aparecer:
   `RhinoClaude: listo para Claude (puerto 8765).`

A partir de ahora se carga solo cada vez que abras Rhino.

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
  está, escribe `RhinoClaude` en la línea de comandos de Rhino y pulsa Intro; vuelve a
  preguntar en Claude.
- **Claude no tiene la herramienta de Rhino**: en Claude, **Configuración → Extensiones**,
  comprueba que **Rhino 7** está activada y reinicia Claude.
- Claude **no puede** guardar, cerrar ni abrir archivos de Rhino: eso lo haces tú.
