//! Definiciones de las herramientas MCP que se ofrecen a Claude.
use serde_json::{json, Value};

pub fn definitions() -> Value {
    json!([
        {
            "name": "rhino_status",
            "description": "Comprueba que Rhino 7 está abierto con el plugin cargado y dice qué documento tiene abierto.",
            "inputSchema": {"type": "object", "properties": {}}
        },
        {
            "name": "rhino_document",
            "description": "Información del documento abierto: unidades, tolerancia, capas (con visibilidad, bloqueo y número de objetos) y total de objetos.",
            "inputSchema": {"type": "object", "properties": {}}
        },
        {
            "name": "rhino_list_objects",
            "description": "Lista objetos del modelo con su id, tipo, capa, nombre y caja envolvente. Filtra por capa, tipo o nombre.",
            "inputSchema": {"type": "object", "properties": {
                "layer": {"type": "string", "description": "Ruta completa de la capa, p. ej. 'Base' o 'Padre::Hija'."},
                "type": {"type": "string", "description": "Tipo de geometría: brep, extrusion, mesh, curve, point, surface, instance, annotation."},
                "name": {"type": "string", "description": "Nombre del objeto (contiene, sin distinguir mayúsculas)."},
                "selected_only": {"type": "boolean"},
                "limit": {"type": "integer", "minimum": 1, "maximum": 2000, "default": 200}
            }}
        },
        {
            "name": "rhino_selection",
            "description": "Lo que la usuaria tiene seleccionado ahora en Rhino. Úsalo cuando diga 'esto' o 'lo seleccionado'.",
            "inputSchema": {"type": "object", "properties": {}}
        },
        {
            "name": "rhino_capture",
            "description": "Imagen de una vista de Rhino. Úsala para ver el modelo y para comprobar cada cambio.",
            "inputSchema": {"type": "object", "properties": {
                "view": {"type": "string", "default": "Perspective", "description": "Nombre de la vista: Perspective, Top, Front, Right…"},
                "width": {"type": "integer", "minimum": 200, "maximum": 2400, "default": 1200},
                "height": {"type": "integer", "minimum": 200, "maximum": 2400, "default": 800},
                "display_mode": {"type": "string", "description": "Modo de visualización: Shaded, Wireframe, Rendered, Ghosted, Technical…"},
                "zoom_to": {"type": "string", "enum": ["all", "selected"], "description": "Encuadra todo o la selección antes de capturar. Sin valor, deja la vista como está."}
            }}
        },
        {
            "name": "rhino_run_script",
            "description": "Ejecuta un script IronPython 2.7 dentro de Rhino 7 (rhinoscriptsyntax, Rhino, scriptcontext disponibles). Todo el script queda como un solo paso de deshacer y antes se guarda una copia de seguridad. Devuelve lo impreso con print() y los objetos añadidos, borrados y modificados.",
            "inputSchema": {"type": "object", "properties": {
                "code": {"type": "string", "description": "Código IronPython 2.7."},
                "description": {"type": "string", "description": "Descripción corta del cambio, en el idioma de la usuaria. Aparece en el historial de deshacer."}
            }, "required": ["code", "description"]}
        },
        {
            "name": "rhino_undo",
            "description": "Deshace los últimos cambios del documento.",
            "inputSchema": {"type": "object", "properties": {
                "steps": {"type": "integer", "minimum": 1, "maximum": 50, "default": 1}
            }}
        }
    ])
}
