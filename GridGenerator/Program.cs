using System;

namespace Surface.Tools
{
    public class GridGeneratorTool
    {
        static void Main(string[] args)
        {
            Console.WriteLine("Grid Generator Tool");
            var g = new GridGenerator();
            g.WritePdf("SurfaceCalibrationGrid.pdf");
        }
    }
}
