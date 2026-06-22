using Eto.Forms;
using Eto.Drawing;
using Rhino;
using Rhino.UI;
using ArchDrawingExporter.Generators;

namespace ArchDrawingExporter
{
    [System.Runtime.InteropServices.Guid("A1B2C3D4-E5F6-7890-ABCD-EF1234567890")]
    public class ArchDrawingPanel : Panel
    {
        public static System.Guid PanelId => typeof(ArchDrawingPanel).GUID;

        public ArchDrawingPanel(uint documentSerialNumber)
        {
            var layout = new TableLayout { Padding = new Padding(4), Spacing = new Size(2, 2) };

            layout.Rows.Add(MakeSectionRow("平面図"));
            layout.Rows.Add(new TableRow(
                MakeBtn("平面図",   () => Run("平面図")),
                MakeBtn("天井伏図", () => Run("天井伏図"))
            ));

            layout.Rows.Add(MakeSectionRow("立面図"));
            layout.Rows.Add(new TableRow(
                MakeBtn("北", () => Run("北立面図")),
                MakeBtn("南", () => Run("南立面図")),
                MakeBtn("東", () => Run("東立面図")),
                MakeBtn("西", () => Run("西立面図"))
            ));

            layout.Rows.Add(MakeSectionRow("断面図"));
            layout.Rows.Add(new TableRow(
                MakeBtn("断面図", () => Run("断面図"))
            ));

            layout.Rows.Add(MakeSectionRow(""));
            layout.Rows.Add(new TableRow(
                MakeBtn("図面を削除", () => Run("削除"))
            ));

            layout.Rows.Add(new TableRow { ScaleHeight = true }); // スペーサー

            Content = layout;
        }

        private TableRow MakeSectionRow(string text)
        {
            return new TableRow(new TableCell(new Label
            {
                Text = text,
                Font = new Font(SystemFont.Label, 9),
                TextColor = Colors.Gray
            }, true));
        }

        private Button MakeBtn(string label, System.Action action)
        {
            var btn = new Button { Text = label, Height = 26, Font = new Font(SystemFont.Label, 11) };
            btn.Click += (s, e) => Invoke(action);
            return btn;
        }

        private void Invoke(System.Action action)
        {
            var doc = RhinoDoc.ActiveDoc;
            if (doc == null) return;
            System.Action wrapped = () =>
            {
                switch (action)
                {
                    default: action(); break;
                }
            };
            RhinoApp.InvokeOnUiThread(action);
        }

        private void Run(string type)
        {
            var doc = RhinoDoc.ActiveDoc;
            if (doc == null) return;
            System.Action action = () =>
            {
                switch (type)
                {
                    case "平面図":   new FloorPlanGenerator(doc).Run(reflected: false); break;
                    case "天井伏図": new FloorPlanGenerator(doc).Run(reflected: true);  break;
                    case "北立面図": new ElevationGenerator(doc).RunDirect(new Rhino.Geometry.Vector3d(0,  1, 0), "北立面図", "above"); break;
                    case "南立面図": new ElevationGenerator(doc).RunDirect(new Rhino.Geometry.Vector3d(0, -1, 0), "南立面図", "below"); break;
                    case "東立面図": new ElevationGenerator(doc).RunDirect(new Rhino.Geometry.Vector3d(-1, 0, 0), "東立面図", "right"); break;
                    case "西立面図": new ElevationGenerator(doc).RunDirect(new Rhino.Geometry.Vector3d( 1, 0, 0), "西立面図", "left");  break;
                    case "断面図":   new SectionGenerator(doc).Run(); break;
                    case "削除":     DeleteDrawingLayers(doc); break;
                }
            };
            RhinoApp.InvokeOnUiThread(action);
        }

        private void DeleteDrawingLayers(RhinoDoc doc)
        {
            string[] targets = { "平面図", "天井伏図", "北立面図", "南立面図", "東立面図", "西立面図", "断面図" };
            int deleted = 0;
            foreach (var name in targets)
            {
                int idx = doc.Layers.FindByFullPath(name, RhinoMath.UnsetIntIndex);
                if (idx == RhinoMath.UnsetIntIndex) continue;
                var objs = doc.Objects.FindByLayer(doc.Layers[idx]);
                if (objs != null)
                    foreach (var o in objs) doc.Objects.Delete(o, true);
                doc.Layers.Delete(idx, true);
                deleted++;
            }
            doc.Views.Redraw();
            RhinoApp.WriteLine($"{deleted}個の図面レイヤーを削除しました。");
        }
    }
}
