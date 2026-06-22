using System.Collections.Generic;
using Rhino;
using Rhino.Commands;
using Rhino.Input.Custom;
using ArchDrawingExporter.Generators;

namespace ArchDrawingExporter
{
    public class ArchDrawingExporterCommand : Command
    {
        public static ArchDrawingExporterCommand Instance { get; private set; }
        public override string EnglishName => "ArchDrawingExport";

        public ArchDrawingExporterCommand() { Instance = this; }

        protected override Result RunCommand(RhinoDoc doc, RunMode mode)
        {
            var go = new GetOption();
            go.SetCommandPrompt("図面の種類を選択");
            int floorIdx   = go.AddOption("平面図");
            int ceilIdx    = go.AddOption("天井伏図");
            int elevIdx    = go.AddOption("立面図");
            int sectIdx    = go.AddOption("断面図");

            go.Get();
            if (go.CommandResult() != Result.Success) return go.CommandResult();

            int choice = go.Option().Index;

            if (choice == floorIdx) return new FloorPlanGenerator(doc).Run(reflected: false);
            if (choice == ceilIdx)  return new FloorPlanGenerator(doc).Run(reflected: true);
            if (choice == elevIdx)  return new ElevationGenerator(doc).Run();
            if (choice == sectIdx)  return new SectionGenerator(doc).Run();

            return Result.Cancel;
        }
    }
}
