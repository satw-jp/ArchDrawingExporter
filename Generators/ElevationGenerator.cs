using System.Collections.Generic;
using Rhino;
using Rhino.Commands;
using Rhino.Geometry;
using Rhino.Input.Custom;

namespace ArchDrawingExporter.Generators
{
    public class ElevationGenerator
    {
        private readonly RhinoDoc _doc;

        public ElevationGenerator(RhinoDoc doc) { _doc = doc; }

        public Result Run()
        {
            var go = new GetOption();
            go.SetCommandPrompt("立面の方向を選択");
            int nIdx = go.AddOption("北_N");
            int sIdx = go.AddOption("南_S");
            int eIdx = go.AddOption("東_E");
            int wIdx = go.AddOption("西_W");
            go.Get();
            if (go.CommandResult() != Result.Success) return go.CommandResult();

            int dir = go.Option().Index;
            Vector3d viewDir;
            string name;
            string layoutDir;

            if      (dir == nIdx) { viewDir = new Vector3d(0,  1, 0); name = "北立面図"; layoutDir = "above"; }
            else if (dir == sIdx) { viewDir = new Vector3d(0, -1, 0); name = "南立面図"; layoutDir = "below"; }
            else if (dir == eIdx) { viewDir = new Vector3d(-1, 0, 0); name = "東立面図"; layoutDir = "right"; }
            else                  { viewDir = new Vector3d( 1, 0, 0); name = "西立面図"; layoutDir = "left";  }

            return RunDirect(viewDir, name, layoutDir);
        }

        public Result RunDirect(Vector3d viewDir, string name, string layoutDir)
        {
            var curves = ProjectAllEdges(viewDir);

            if (curves.Count == 0)
            {
                RhinoApp.WriteLine("立面図の生成に失敗しました。ジオメトリを確認してください。");
                return Result.Nothing;
            }

            var offset = DrawingPlacer.GetLayoutOffset(_doc, layoutDir);
            DrawingPlacer.Place(_doc, curves, name, offset);
            return Result.Success;
        }

        private List<Curve> ProjectAllEdges(Vector3d viewDirection)
        {
            var projectPlane = new Plane(Point3d.Origin, viewDirection);
            var result = new List<Curve>();

            foreach (var obj in _doc.Objects)
            {
                if (obj.IsHidden || !obj.IsValid) continue;
                var layer = _doc.Layers[obj.Attributes.LayerIndex];
                if (layer != null && IsDrawingLayer(layer.Name)) continue;

                foreach (var edge in ExtractEdges(obj.Geometry))
                {
                    var projected = Curve.ProjectToPlane(edge, projectPlane);
                    if (projected != null && projected.IsValid)
                        result.Add(projected);
                }
            }

            return result;
        }

        private List<Curve> ExtractEdges(Rhino.Geometry.GeometryBase geo)
        {
            var result = new List<Curve>();

            if (geo is Brep brep)
                foreach (var edge in brep.Edges)
                    result.Add(edge.DuplicateCurve());
            else if (geo is Extrusion ext)
            {
                var b = ext.ToBrep();
                if (b != null)
                    foreach (var edge in b.Edges)
                        result.Add(edge.DuplicateCurve());
            }
            else if (geo is Mesh mesh)
            {
                var edges = mesh.GetNakedEdges();
                if (edges != null)
                    foreach (var pl in edges)
                        result.Add(pl.ToNurbsCurve());
            }
            else if (geo is Curve c)
                result.Add(c.DuplicateCurve());

            return result;
        }

        private bool IsDrawingLayer(string name) =>
            name.Contains("平面") || name.Contains("天井") ||
            name.Contains("立面") || name.Contains("断面");
    }
}
