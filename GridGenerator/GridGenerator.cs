using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Surface.Tools
{
    public class GridGenerator
    {
        const double inches = 72.0;
        const double pageWidth = 36 * inches;
        const double pageHeight = 24 * inches;
        const double cellSize = 1 * inches;
        const int gridCols = 25;
        const int gridRows = 19;
        const double bigDotRadius = 0.25 * inches;
        const double smallDotRadius = 0.125 * inches;
        const double gridWidth = gridCols * cellSize;
        const double gridHeight = gridRows * cellSize;
        const double marginY = (1.0 + 10.0/16.0) * inches;
        const double marginX = (3.0 + 11.0/16.0) * inches;
        const double offsetX = (pageWidth - gridWidth - 2 * marginX) / 2.0;
        const double offsetY = (pageHeight - gridHeight - 2 * marginY) / 2.0;

        bool IsBigDot(int col, int row)
        {
            return 
                (col == 4 && row == 14)
                || (col ==5 && row == 3)
                || (col == 6 && (row == 5 || row == 13))
                || (col == 18 && (row == 5 || row == 13))
                || (col == 20 && row == 2)
                || (col == 21 && row == 15)
                ;
        }

        public void WritePdf(string path)
        {
            using (var writer = new StreamWriter(path, false, System.Text.Encoding.ASCII, 1024)) {
                WritePdf(writer);
            }
        }

        public void WritePdf(TextWriter writer)
        {
            var icult = CultureInfo.InvariantCulture;

            var objects = new List<string>();
            objects.Add("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
            objects.Add("2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n");
            objects.Add(string.Format(icult, "3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {0} {1}] /Contents 4 0 R /Resources << >> >>\nendobj\n", pageWidth, pageHeight));
            
            var streamContent = new StringBuilder();
            streamContent.Append("0 0 0 rg\n");
            streamContent.Append("0 0 0 RG\n");
            DrawPdfGrid(streamContent);
            var streamString = streamContent.ToString();
            var streamBytes = Encoding.ASCII.GetBytes(streamString);
            var streamLength = streamBytes.Length;
            
            var contents = new StringBuilder();
            contents.Append(string.Format(icult, "4 0 obj\n<< /Length {0} >>\nstream\n", streamLength));
            contents.Append(streamString);
            contents.Append("endstream\nendobj\n");
            objects.Add(contents.ToString());

            var output = new StringBuilder();
            output.Append("%PDF-1.4\n%\xFF\xFF\xFF\xFF\n");
            var pos = output.Length;
            var offsets = new List<int>();
            offsets.Add(0);
            foreach (var obj in objects) {
                offsets.Add(pos);
                output.Append(obj);
                pos += obj.Length;
            }
            var xrefPos = pos;
            var xrefTable = new StringBuilder();
            xrefTable.Append("xref\n0 " + objects.Count + "\n");
            xrefTable.Append("0000000000 65535 f \n");
            for (int i = 1; i < offsets.Count; i++) {
                xrefTable.Append(string.Format("{0:D10} 00000 n \n", offsets[i]));
            }
            output.Append(xrefTable.ToString());
            pos += xrefTable.Length;
            output.Append("trailer\n<< /Size " + offsets.Count + " /Root 1 0 R >>\n");
            output.Append("startxref\n" + xrefPos + "\n%%EOF");
            writer.Write(output.ToString());
        }

        void DrawPdfGrid(StringBuilder contents)
        {
            var icult = CultureInfo.InvariantCulture;

            // Draw alignment rectangle around the margin with 1pt line width
            contents.Append("1 w\n");
            double rectX = offsetX;
            double rectY = offsetY;
            double rectWidth = gridWidth + 2 * marginX;
            double rectHeight = gridHeight + 2 * marginY;
            contents.Append(string.Format(icult, "{0} {1} {2} {3} re S\n", rectX, rectY, rectWidth, rectHeight));

            // Draw grid cells
            for (int row = 0; row < gridRows; row++) {
                double y = pageHeight - (offsetY + marginY + row * cellSize) - cellSize;
                for (int col = 0; col < gridCols; col++) {
                    double x = offsetX + marginX + col * cellSize;
                    var isBigDot = IsBigDot(col, row);
                    var isBlackSquare = (row + col) % 2 == 1;
                    if (isBlackSquare) {
                        contents.Append("0 0 0 rg\n");
                    }
                    else {
                        contents.Append("1 1 1 rg\n");
                    }
                    contents.Append(string.Format(icult, "{0} {1} {2} {3} re f\n", x, y, cellSize, cellSize));
                    if (isBlackSquare) {
                        contents.Append("1 1 1 rg\n");
                    }
                    else {
                        contents.Append("0 0 0 rg\n");
                    }
                    double radius = isBigDot ? bigDotRadius : smallDotRadius;
                    DrawPdfCircle(contents, x + cellSize / 2.0, y + cellSize / 2.0, radius);
                }
            }
        }

        void DrawPdfCircle(StringBuilder contents, double cx, double cy, double radius)
        {
            var icult = CultureInfo.InvariantCulture;
            // Magic number for approximating a circle with Bezier curves
            double k = 0.5522847498;
            double kappa = k * radius;
            
            // Start at right side of circle
            contents.Append(string.Format(icult, "{0} {1} m\n", cx + radius, cy));
            
            // Top right arc
            contents.Append(string.Format(icult, "{0} {1} {2} {3} {4} {5} c\n",
                cx + radius, cy + kappa,
                cx + kappa, cy + radius,
                cx, cy + radius));
            
            // Top left arc
            contents.Append(string.Format(icult, "{0} {1} {2} {3} {4} {5} c\n",
                cx - kappa, cy + radius,
                cx - radius, cy + kappa,
                cx - radius, cy));
            
            // Bottom left arc
            contents.Append(string.Format(icult, "{0} {1} {2} {3} {4} {5} c\n",
                cx - radius, cy - kappa,
                cx - kappa, cy - radius,
                cx, cy - radius));
            
            // Bottom right arc
            contents.Append(string.Format(icult, "{0} {1} {2} {3} {4} {5} c\n",
                cx + kappa, cy - radius,
                cx + radius, cy - kappa,
                cx + radius, cy));
            
            // Fill the circle
            contents.Append("f\n");
        }
    }
}
