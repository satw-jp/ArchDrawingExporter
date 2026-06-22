using System;
using System.Collections.Generic;
using System.Drawing;
using Rhino;
using Rhino.DocObjects;
using Rhino.Geometry;

namespace ArchDrawingExporter
{
    /// <summary>
    /// 生成した図面カーブをRhinoドキュメント内のレイヤーに配置する
    /// </summary>
    public static class DrawingPlacer
    {
        public static void Place(RhinoDoc doc, List<Curve> curves, string drawingName, Vector3d offset)
        {
            if (curves.Count == 0) return;

            int layerIndex = GetOrCreateLayer(doc, drawingName);
            var attr = new ObjectAttributes { LayerIndex = layerIndex };

            var move = Transform.Translation(offset);
            foreach (var curve in curves)
            {
                var c = curve.DuplicateCurve();
                c.Transform(move);
                doc.Objects.AddCurve(c, attr);
            }

            doc.Views.Redraw();
            RhinoApp.WriteLine($"[{drawingName}] {curves.Count}本のカーブを配置しました（レイヤー: {drawingName}）");
        }

        private static int GetOrCreateLayer(RhinoDoc doc, string name)
        {
            int idx = doc.Layers.FindByFullPath(name, RhinoMath.UnsetIntIndex);
            if (idx != RhinoMath.UnsetIntIndex) return idx;

            var layer = new Layer { Name = name, Color = LayerColor(name) };
            return doc.Layers.Add(layer);
        }

        private static Color LayerColor(string name)
        {
            if (name.Contains("平面")) return Color.FromArgb(0, 120, 215);
            if (name.Contains("天井")) return Color.FromArgb(0, 180, 120);
            if (name.Contains("立面")) return Color.FromArgb(220, 80, 0);
            if (name.Contains("断面")) return Color.FromArgb(180, 0, 180);
            return Color.Black;
        }

        /// <summary>
        /// モデルのバウンディングボックスの外側に図面を並べるためのオフセット計算
        /// </summary>
        public static Vector3d GetLayoutOffset(RhinoDoc doc, string direction, double margin = 5000)
        {
            var bbox = BoundingBox.Empty;
            foreach (var obj in doc.Objects)
            {
                if (obj.IsHidden || !obj.IsValid) continue;
                // 図面レイヤーのオブジェクトは除外
                var layer = doc.Layers[obj.Attributes.LayerIndex];
                if (layer != null && (layer.Name.Contains("平面") || layer.Name.Contains("立面") ||
                    layer.Name.Contains("断面") || layer.Name.Contains("天井"))) continue;
                bbox.Union(obj.Geometry.GetBoundingBox(true));
            }

            if (!bbox.IsValid) return Vector3d.Zero;

            double w = bbox.Max.X - bbox.Min.X;
            double h = bbox.Max.Y - bbox.Min.Y;

            switch (direction)
            {
                case "below":  return new Vector3d(0, bbox.Min.Y - h - margin, -bbox.Min.Z);
                case "right":  return new Vector3d(bbox.Max.X + margin, 0, -bbox.Min.Z);
                case "left":   return new Vector3d(bbox.Min.X - w - margin, 0, -bbox.Min.Z);
                case "above":  return new Vector3d(0, bbox.Max.Y + margin, -bbox.Min.Z);
                default:       return new Vector3d(0, bbox.Min.Y - h - margin, -bbox.Min.Z);
            }
        }
    }
}
