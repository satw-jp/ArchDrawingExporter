using System.Collections.Generic;
using Rhino;
using Rhino.Commands;
using Rhino.Geometry;
using Rhino.Input.Custom;

namespace ArchDrawingExporter.Generators
{
    public class SectionGenerator
    {
        private readonly RhinoDoc _doc;

        public SectionGenerator(RhinoDoc doc) { _doc = doc; }

        public Result Run()
        {
            var gp1 = new GetPoint();
            gp1.SetCommandPrompt("断面線の始点を指定");
            gp1.Get();
            if (gp1.CommandResult() != Result.Success) return gp1.CommandResult();
            var pt1 = gp1.Point();

            var gp2 = new GetPoint();
            gp2.SetCommandPrompt("断面線の終点を指定");
            gp2.Get();
            if (gp2.CommandResult() != Result.Success) return gp2.CommandResult();
            var pt2 = gp2.Point();

            var sectionDir = pt2 - pt1;
            sectionDir.Z = 0;
            if (!sectionDir.Unitize())
            {
                RhinoApp.WriteLine("有効な断面線を指定してください。");
                return Result.Failure;
            }

            var normal = Vector3d.CrossProduct(sectionDir, Vector3d.ZAxis);
            var sectionPlane = new Plane(pt1, normal);

            var cutCurves  = SliceAllGeometry(sectionPlane);
            var viewCurves = ProjectAllEdges(normal, sectionPlane);

            var allCurves = new List<Curve>(cutCurves);
            allCurves.AddRange(viewCurves);

            if (allCurves.Count == 0)
            {
                RhinoApp.WriteLine("断面図の生成に失敗しました。");
                return Result.Nothing;
            }

            var offset = DrawingPlacer.GetLayoutOffset(_doc, "below");
            DrawingPlacer.Place(_doc, allCurves, "断面図", offset);
            return Result.Success;
        }

        private List<Curve> SliceAllGeometry(Plane plane)
        {
            var result = new List<Curve>();
            double tol = _doc.ModelAbsoluteTolerance;

            foreach (var obj in _doc.Objects)
            {
                if (obj.IsHidden || !obj.IsValid) continue;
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

        private List<Curve> ProjectAllEdges(Vector3d viewDirection, Plane sectionPlane)
        {
            var projectPlane = new Plane(sectionPlane.Origin, viewDirection);
            var result = new List<Curve>();

            foreach (var obj in _doc.Objects)
            {
                if (obj.IsHidden || !obj.IsValid) continue;
                var layer = _doc.Layers[obj.Attributes.LayerIndex];
                if (layer != null && IsDrawingLayer(layer.Name)) continue;

                var geo = obj.Geometry;
                var edges = new List<Curve>();

                if (geo is Brep brep)
                    foreach (var edge in brep.Edges)
                        edges.Add(edge.DuplicateCurve());
                else if (geo is Extrusion ext)
                {
                    var b = ext.ToBrep();
                    if (b != null)
                        foreach (var edge in b.Edges)
                            edges.Add(edge.DuplicateCurve());
                }
                else if (geo is Curve c)
                    edges.Add(c.DuplicateCurve());

                foreach (var edge in edges)
                {
                    var projected = Curve.ProjectToPlane(edge, projectPlane);
                    if (projected != null && projected.IsValid)
                        result.Add(projected);
                }
            }

            return result;
        }

        private bool IsDrawingLayer(string name) =>
            name.Contains("平面") || name.Contains("天井") ||
            name.Contains("立面") || name.Contains("断面");
    }
}
