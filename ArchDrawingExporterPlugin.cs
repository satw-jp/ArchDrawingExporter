using Rhino;
using Rhino.PlugIns;

namespace ArchDrawingExporter
{
    public class ArchDrawingExporterPlugin : PlugIn
    {
        public static ArchDrawingExporterPlugin Instance { get; private set; }

        public override PlugInLoadTime LoadTime => PlugInLoadTime.AtStartup;

        public ArchDrawingExporterPlugin()
        {
            Instance = this;
            RhinoApp.Initialized += OnRhinoInitialized;
        }

        private void OnRhinoInitialized(object sender, System.EventArgs e)
        {
            Rhino.UI.Panels.RegisterPanel(
                this,
                typeof(ArchDrawingPanel),
                "建築図面",
                (System.Drawing.Icon)null
            );
        }

        protected override LoadReturnCode OnLoad(ref string errorMessage)
        {
            return LoadReturnCode.Success;
        }
    }
}
