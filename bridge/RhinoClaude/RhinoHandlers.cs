using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using Rhino;
using Rhino.Display;
using Rhino.DocObjects;
using Rhino.FileIO;
using Rhino.Geometry;
using Rhino.Runtime;
using RhinoClaude.Core;

namespace RhinoClaude
{
    /// <summary>Métodos del protocolo implementados con RhinoCommon. Corren en el hilo de Rhino.</summary>
    static class RhinoHandlers
    {
        static readonly TimeSpan BackupInterval = TimeSpan.FromMinutes(5);
        static readonly Dictionary<string, DateTime> LastBackup = new Dictionary<string, DateTime>();

        public static void RegisterAll(Dispatcher d, string pluginVersion)
        {
            d.Register("ping", p => Ping(pluginVersion));
            d.Register("document_info", p => DocumentInfo(Doc()));
            d.Register("list_objects", p => ListObjects(Doc(), p));
            d.Register("get_selection", p =>
            {
                var sel = new Dictionary<string, object>(p) { ["selected_only"] = true };
                return ListObjects(Doc(), sel);
            });
            d.Register("capture_view", p => CaptureView(Doc(), p));
            d.Register("run_script", p => RunScript(Doc(), p));
            d.Register("undo", p => Undo(Doc(), p));
        }

        static RhinoDoc Doc() =>
            RhinoDoc.ActiveDoc ?? throw new BridgeException("no_document", "No hay ningún documento abierto en Rhino.");

        static Dictionary<string, object> Ping(string pluginVersion)
        {
            var doc = RhinoDoc.ActiveDoc;
            return new Dictionary<string, object>
            {
                ["rhino_version"] = RhinoApp.Version.ToString(),
                ["plugin_version"] = pluginVersion,
                ["document"] = doc == null ? null : (object)new Dictionary<string, object>
                {
                    ["name"] = doc.Name,
                    ["path"] = doc.Path,
                    ["modified"] = doc.Modified,
                },
            };
        }

        static Dictionary<string, object> DocumentInfo(RhinoDoc doc)
        {
            var counts = AllObjects(doc).GroupBy(o => o.Attributes.LayerIndex).ToDictionary(g => g.Key, g => g.Count());
            var layers = doc.Layers.Where(l => !l.IsDeleted).Select(l => (object)new Dictionary<string, object>
            {
                ["name"] = l.Name,
                ["full_path"] = l.FullPath,
                ["visible"] = l.IsVisible,
                ["locked"] = l.IsLocked,
                ["object_count"] = counts.TryGetValue(l.Index, out var n) ? n : 0,
            }).ToList();
            return new Dictionary<string, object>
            {
                ["name"] = doc.Name,
                ["path"] = doc.Path,
                ["units"] = doc.ModelUnitSystem.ToString(),
                ["tolerance"] = doc.ModelAbsoluteTolerance,
                ["angle_tolerance_degrees"] = doc.ModelAngleToleranceDegrees,
                ["layers"] = layers,
                ["object_count"] = counts.Values.Sum(),
                ["views"] = doc.Views.GetViewList(true, false).Select(v => v.ActiveViewport.Name).ToList(),
            };
        }

        static IEnumerable<RhinoObject> AllObjects(RhinoDoc doc) =>
            doc.Objects.GetObjectList(new ObjectEnumeratorSettings
            {
                NormalObjects = true,
                LockedObjects = true,
                HiddenObjects = true,
                DeletedObjects = false,
                IncludeLights = false,
                IncludeGrips = false,
            });

        static Dictionary<string, object> ListObjects(RhinoDoc doc, Dictionary<string, object> p)
        {
            var settings = new ObjectEnumeratorSettings
            {
                NormalObjects = true,
                LockedObjects = true,
                HiddenObjects = true,
                DeletedObjects = false,
                IncludeLights = false,
                IncludeGrips = false,
                SelectedObjectsFilter = Params.Bool(p, "selected_only", false),
            };
            var layer = Params.String(p, "layer", null);
            if (layer != null)
            {
                var index = doc.Layers.FindByFullPath(layer, RhinoMath.UnsetIntIndex);
                if (index == RhinoMath.UnsetIntIndex)
                    throw new BridgeException("bad_request", "No existe la capa '" + layer + "'.");
                settings.LayerIndexFilter = index;
            }
            var type = Params.String(p, "type", null);
            if (type != null) settings.ObjectTypeFilter = ParseType(type);

            var name = Params.String(p, "name", null);
            var limit = Math.Max(1, Math.Min(2000, Params.Int(p, "limit", 200)));
            var matches = doc.Objects.GetObjectList(settings)
                .Where(o => name == null ||
                            (o.Attributes.Name ?? "").IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();
            return new Dictionary<string, object>
            {
                ["objects"] = matches.Take(limit).Select(o => (object)Describe(doc, o)).ToList(),
                ["total"] = matches.Count,
                ["truncated"] = matches.Count > limit,
            };
        }

        static ObjectType ParseType(string type)
        {
            switch (type.Trim().ToLowerInvariant())
            {
                case "brep": case "polysurface": case "solid": return ObjectType.Brep;
                case "extrusion": return ObjectType.Extrusion;
                case "mesh": return ObjectType.Mesh;
                case "curve": return ObjectType.Curve;
                case "point": return ObjectType.Point;
                case "surface": return ObjectType.Surface;
                case "instance": case "block": return ObjectType.InstanceReference;
                case "annotation": case "dimension": case "text": return ObjectType.Annotation;
                case "subd": return ObjectType.SubD;
                default: throw new BridgeException("bad_request", "Tipo desconocido: " + type);
            }
        }

        static Dictionary<string, object> Describe(RhinoDoc doc, RhinoObject o)
        {
            var bbox = o.Geometry.GetBoundingBox(false);
            return new Dictionary<string, object>
            {
                ["id"] = o.Id,
                ["type"] = o.ObjectType.ToString().ToLowerInvariant(),
                ["layer"] = doc.Layers[o.Attributes.LayerIndex].FullPath,
                ["name"] = o.Attributes.Name,
                ["selected"] = o.IsSelected(false) > 0,
                ["visible"] = o.Visible,
                ["bbox"] = bbox.IsValid ? (object)new Dictionary<string, object>
                {
                    ["min"] = Point(bbox.Min),
                    ["max"] = Point(bbox.Max),
                    ["size"] = Point(bbox.Max - bbox.Min),
                } : null,
            };
        }

        static double[] Point(Point3d p) => new[] { Round(p.X), Round(p.Y), Round(p.Z) };

        static double[] Point(Vector3d v) => new[] { Round(v.X), Round(v.Y), Round(v.Z) };

        static double Round(double v) => Math.Round(v, 4);

        static Dictionary<string, object> CaptureView(RhinoDoc doc, Dictionary<string, object> p)
        {
            var viewName = Params.String(p, "view", "Perspective");
            var view = doc.Views.Find(viewName, false);
            if (view == null)
            {
                var names = string.Join(", ", doc.Views.GetViewList(true, false).Select(v => v.ActiveViewport.Name));
                throw new BridgeException("bad_request", "No existe la vista '" + viewName + "'. Vistas: " + names);
            }
            var width = Math.Max(200, Math.Min(2400, Params.Int(p, "width", 1200)));
            var height = Math.Max(200, Math.Min(2400, Params.Int(p, "height", 800)));
            var modeName = Params.String(p, "display_mode", null);
            var zoomTo = Params.String(p, "zoom_to", null);

            var vp = view.ActiveViewport;
            var originalMode = vp.DisplayMode;
            vp.PushViewProjection();
            try
            {
                if (modeName != null)
                {
                    var mode = DisplayModeDescription.FindByName(modeName)
                        ?? throw new BridgeException("bad_request", "Modo de visualización desconocido: " + modeName);
                    vp.DisplayMode = mode;
                }
                if (zoomTo == "all") vp.ZoomExtents();
                else if (zoomTo == "selected") vp.ZoomExtentsSelected();

                var capture = new ViewCapture
                {
                    Width = width,
                    Height = height,
                    ScaleScreenItems = false,
                    DrawAxes = false,
                    DrawGrid = true,
                    TransparentBackground = false,
                };
                using (var bitmap = capture.CaptureToBitmap(view))
                using (var ms = new MemoryStream())
                {
                    if (bitmap == null) throw new BridgeException("internal", "Rhino no ha podido capturar la vista.");
                    bitmap.Save(ms, ImageFormat.Png);
                    return new Dictionary<string, object>
                    {
                        ["png_base64"] = Convert.ToBase64String(ms.ToArray()),
                        ["view"] = vp.Name,
                        ["width"] = width,
                        ["height"] = height,
                    };
                }
            }
            finally
            {
                vp.PopViewProjection();
                if (vp.DisplayMode.Id != originalMode.Id) vp.DisplayMode = originalMode;
                view.Redraw();
            }
        }

        static Dictionary<string, object> RunScript(RhinoDoc doc, Dictionary<string, object> p)
        {
            var code = Params.RequiredString(p, "code");
            var description = Params.RequiredString(p, "description");
            var backup = BackupIfDue(doc);

            var script = PythonScript.Create()
                ?? throw new BridgeException("internal", "Python no está disponible en este Rhino.");
            script.ScriptContextDoc = doc;
            var output = new StringBuilder();
            script.Output = s => output.Append(s);

            var added = new HashSet<Guid>();
            var deleted = new HashSet<Guid>();
            var replaced = new HashSet<Guid>();
            EventHandler<RhinoObjectEventArgs> onAdd = (s, e) => { if (e.TheObject.Document == doc) added.Add(e.ObjectId); };
            EventHandler<RhinoObjectEventArgs> onDelete = (s, e) => { if (e.TheObject.Document == doc) deleted.Add(e.ObjectId); };
            EventHandler<RhinoReplaceObjectEventArgs> onReplace = (s, e) => { if (e.Document == doc) replaced.Add(e.ObjectId); };

            var label = "Claude: " + description;
            var undoRecord = doc.BeginUndoRecord(label);
            RhinoDoc.AddRhinoObject += onAdd;
            RhinoDoc.DeleteRhinoObject += onDelete;
            RhinoDoc.ReplaceRhinoObject += onReplace;
            string failure = null;
            try
            {
                if (!script.ExecuteScript(code)) failure = "El script no se ha podido ejecutar.";
            }
            catch (Exception e)
            {
                failure = script.GetStackTraceFromException(e) ?? e.Message;
            }
            finally
            {
                RhinoDoc.AddRhinoObject -= onAdd;
                RhinoDoc.DeleteRhinoObject -= onDelete;
                RhinoDoc.ReplaceRhinoObject -= onReplace;
                if (undoRecord != 0) doc.EndUndoRecord(undoRecord);
            }

            var changed = added.Count + deleted.Count + replaced.Count > 0;
            if (failure != null)
            {
                // Deshace lo que el script hubiera llegado a hacer; nunca deshace cambios anteriores.
                if (changed && undoRecord != 0) doc.Undo();
                doc.Views.Redraw();
                var msg = failure + (output.Length > 0 ? "\n--- salida ---\n" + output : "");
                throw new BridgeException("script_error", msg + (changed ? "\n(Los cambios parciales se han deshecho.)" : ""));
            }

            doc.Views.Redraw();
            var modified = new HashSet<Guid>(added.Intersect(deleted));
            modified.UnionWith(replaced);
            return new Dictionary<string, object>
            {
                ["ok"] = true,
                ["output"] = output.ToString(),
                ["undo_label"] = changed ? label : null,
                ["backup_path"] = backup,
                ["objects_added"] = added.Except(modified).ToList(),
                ["objects_deleted"] = deleted.Except(modified).ToList(),
                ["objects_modified"] = modified.ToList(),
            };
        }

        /// <summary>Copia de seguridad si han pasado más de 5 minutos desde la última de este documento.</summary>
        static string BackupIfDue(RhinoDoc doc)
        {
            var key = string.IsNullOrEmpty(doc.Path) ? "sin-titulo:" + doc.RuntimeSerialNumber : doc.Path;
            if (LastBackup.TryGetValue(key, out var last) && DateTime.Now - last < BackupInterval) return null;
            var path = Backups.Save(RhinoClaudePlugIn.BackupDir, doc.Name, DateTime.Now, target =>
            {
                var options = new FileWriteOptions
                {
                    SuppressDialogBoxes = true,
                    SuppressAllInput = true,
                    UpdateDocumentPath = false,
                    IncludeRenderMeshes = false,
                    WriteUserData = true,
                };
                if (!doc.Write3dmFile(target, options))
                    throw new BridgeException("internal", "No se ha podido guardar la copia de seguridad en " + target);
            });
            LastBackup[key] = DateTime.Now;
            return path;
        }

        static Dictionary<string, object> Undo(RhinoDoc doc, Dictionary<string, object> p)
        {
            var steps = Math.Max(1, Math.Min(50, Params.Int(p, "steps", 1)));
            var undone = 0;
            while (undone < steps && doc.Undo()) undone++;
            doc.Views.Redraw();
            return new Dictionary<string, object> { ["undone"] = undone };
        }
    }
}
