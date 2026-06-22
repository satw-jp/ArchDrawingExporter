using System.Collections.Generic;
using Rhino;
using Rhino.Commands;
using Rhino.Geometry;
using Rhino.Input.Custom;

namespace ArchDrawingExporter.Generators
{
    public class FloorPlanGenerator
    {
        private readonly RhinoDoc _doc;

        public FloorPlanGenerator(RhinoDoc doc) { _doc = doc; }

        public Result Run(bool reflected)
        {
            string prompt = reflected ? "天井の高さを入力" : "カット高さを入力";
            var gh = new GetNumber();
            gh.SetCommandPrompt(prompt);
            gh.SetDefaultNumber(1000.0);
            gh.Get();
            if (gh.CommandResult() != Result.Success) return gh.CommandResult();

            double cutHeight = gh.Number();
            var plane = new Plane(new Point3d(0, 0, cutHeight), Vector3d.ZAxis);
            var curves = SliceAllGeometry(plane);

            if (curves.Count == 0)
            {
                RhinoApp.WriteLine("指定した高さ({0})にジオメトリが見つかりませんでした。", cutHeight);
                return Result.Nothing;
            }

            // 天井伏図はY軸ミラーで上向き視点に対応
            if (reflected)
            {
                var mirrorPlane = new Plane(Point3d.Origin, Vector3d.XAxis, Vector3d.ZAxis);
                var mirror = Transform.Mirror(mirrorPlane);
                foreach (var c in curves) c.Transform(mirror);
            }

            string label = reflected ? "天井伏図" : "平面図";
            var offset = DrawingPlacer.GetLayoutOffset(_doc, "below");
            DrawingPlacer.Place(_doc, curves, label, offset);
            return Result.Success;
        }

        private List<Curve> SliceAllGeometry(Plane plane)
        {
            var result = new List<Curve>();
            double tol = _doc.ModelAbsoluteTolerance;

            foreach (var obj in _doc.Objects)
            {
                if (obj.IsHidden || !obj.IsValid) continue;
                // 既存の図面レイヤーはスキップ
                var layer = _doc.Layers[obj.Attributes.LayerIndex];
                if (layer != null && IsDrawingLayer(layer.Name)) continue;

                Curve[] cuts = null;
                var geo = obj.Geometry;

                if (geo is Brep brep)
                    cuts = Brep.CreateContourCurves(brep, plane);
                else if (geo is Mesh mesh)
                    cuts = Mesh.CreateContourCurves(mesh, plane, tol);
                else if (geo is Extrusion ext)
                {
                    var b = ext.ToBrep();
                    if (b != null) cuts = Brep.CreateContourCurves(b, plane);
                }

                if (cuts != null) result.AddRange(cuts);
            }

            return result;
        }

        private bool IsDrawingLayer(string name) =>
            name.Contains("平面") || name.Contains("天井") ||
            name.Contains("立面") || name.Contains("断面");
    }
}
