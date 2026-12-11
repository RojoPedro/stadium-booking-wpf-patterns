using System.Windows.Media.Media3D;
using StadiumBooking.Core.Domain;

namespace StadiumBooking.Wpf.Rendering3D;

/// <summary>
/// Costruisce la geometria 3D modulare dello stadio usando il motore 3D nativo di WPF (Media3D).
/// Completamente isolato nello strato grafico: non conosce nessuna regola di business o pattern.
/// </summary>
public static class StadiumMeshBuilder
{
    public static MeshGeometry3D CreateStadiumBase()
    {
        var mesh = new MeshGeometry3D();
        AddBox(mesh, cx: 0, cy: -0.35, cz: 0, width: 17.5, height: 0.5, depth: 14.5);
        return mesh;
    }

    public static MeshGeometry3D CreatePitch()
    {
        var mesh = new MeshGeometry3D();
        AddBox(mesh, cx: 0, cy: -0.05, cz: 0, width: 8.6, height: 0.12, depth: 5.6);
        return mesh;
    }

    public static MeshGeometry3D CreatePitchLines()
    {
        var mesh = new MeshGeometry3D();
        double y = 0.02;
        double h = 0.02;
        // Linea di metà campo + bordo perimetrale del prato
        AddBox(mesh, 0, y, 0, 0.08, h, 5.2);
        AddBox(mesh, 0, y, -2.6, 8.2, h, 0.08);
        AddBox(mesh, 0, y, 2.6, 8.2, h, 0.08);
        AddBox(mesh, -4.1, y, 0, 0.08, h, 5.2);
        AddBox(mesh, 4.1, y, 0, 0.08, h, 5.2);
        return mesh;
    }

    /// <summary>
    /// Crea la mesh modulare (a gradoni) per ciascuno dei 6 settori dello stadio.
    /// </summary>
    public static MeshGeometry3D CreateSectorMesh(SectorId sectorId)
    {
        var mesh = new MeshGeometry3D();

        switch (sectorId)
        {
            case SectorId.TribunaOvest:
                // Lato lungo Nord-Ovest (-Z) a 3 gradoni
                AddBox(mesh, cx: 0, cy: 0.40, cz: -3.7, width: 8.8, height: 0.8, depth: 1.0);
                AddBox(mesh, cx: 0, cy: 0.85, cz: -4.6, width: 9.2, height: 1.7, depth: 1.0);
                AddBox(mesh, cx: 0, cy: 1.30, cz: -5.5, width: 9.6, height: 2.6, depth: 1.0);
                break;

            case SectorId.TribunaVip:
                // Anello VIP rialzato sopra la Tribuna Ovest
                AddBox(mesh, cx: 0, cy: 2.95, cz: -5.55, width: 6.4, height: 0.85, depth: 1.35);
                break;

            case SectorId.TribunaEst:
                // Lato lungo Sud-Est (+Z) a 3 gradoni
                AddBox(mesh, cx: 0, cy: 0.40, cz: 3.7, width: 8.8, height: 0.8, depth: 1.0);
                AddBox(mesh, cx: 0, cy: 0.85, cz: 4.6, width: 9.2, height: 1.7, depth: 1.0);
                AddBox(mesh, cx: 0, cy: 1.30, cz: 5.5, width: 9.6, height: 2.6, depth: 1.0);
                break;

            case SectorId.CurvaNord:
                // Lato corto destro (+X) a 3 gradoni
                AddBox(mesh, cx: 5.2, cy: 0.40, cz: 0, width: 1.0, height: 0.8, depth: 5.8);
                AddBox(mesh, cx: 6.1, cy: 0.85, cz: 0, width: 1.0, height: 1.7, depth: 6.6);
                AddBox(mesh, cx: 7.0, cy: 1.30, cz: 0, width: 1.0, height: 2.6, depth: 7.4);
                break;

            case SectorId.CurvaSud:
                // Lato corto sinistro (-X) a 3 gradoni
                AddBox(mesh, cx: -5.2, cy: 0.40, cz: 0, width: 1.0, height: 0.8, depth: 5.8);
                AddBox(mesh, cx: -6.1, cy: 0.85, cz: 0, width: 1.0, height: 1.7, depth: 6.6);
                AddBox(mesh, cx: -7.0, cy: 1.30, cz: 0, width: 1.0, height: 2.6, depth: 7.4);
                break;

            case SectorId.Parterre:
                // Blocco centrale sul prato (aperto nei concerti, piatto/chiuso nelle partite)
                AddBox(mesh, cx: 0.4, cy: 0.16, cz: 0, width: 5.4, height: 0.24, depth: 3.6);
                break;
        }

        return mesh;
    }

    private static void AddBox(
        MeshGeometry3D mesh,
        double cx, double cy, double cz,
        double width, double height, double depth)
    {
        double x0 = cx - width / 2.0;
        double x1 = cx + width / 2.0;
        double y0 = cy - height / 2.0;
        double y1 = cy + height / 2.0;
        double z0 = cz - depth / 2.0;
        double z1 = cz + depth / 2.0;

        // 6 facce con avvolgimento antiorario (normali rivolte verso l'esterno)
        AddQuad(mesh, new Point3D(x0, y0, z1), new Point3D(x1, y0, z1), new Point3D(x1, y1, z1), new Point3D(x0, y1, z1)); // Front (+Z)
        AddQuad(mesh, new Point3D(x1, y0, z0), new Point3D(x0, y0, z0), new Point3D(x0, y1, z0), new Point3D(x1, y1, z0)); // Back (-Z)
        AddQuad(mesh, new Point3D(x0, y0, z0), new Point3D(x0, y0, z1), new Point3D(x0, y1, z1), new Point3D(x0, y1, z0)); // Left (-X)
        AddQuad(mesh, new Point3D(x1, y0, z1), new Point3D(x1, y0, z0), new Point3D(x1, y1, z0), new Point3D(x1, y1, z1)); // Right (+X)
        AddQuad(mesh, new Point3D(x0, y1, z1), new Point3D(x1, y1, z1), new Point3D(x1, y1, z0), new Point3D(x0, y1, z0)); // Top (+Y)
        AddQuad(mesh, new Point3D(x0, y0, z0), new Point3D(x1, y0, z0), new Point3D(x1, y0, z1), new Point3D(x0, y0, z1)); // Bottom (-Y)
    }

    private static void AddQuad(MeshGeometry3D mesh, Point3D p0, Point3D p1, Point3D p2, Point3D p3)
    {
        int i = mesh.Positions.Count;
        mesh.Positions.Add(p0);
        mesh.Positions.Add(p1);
        mesh.Positions.Add(p2);
        mesh.Positions.Add(p3);

        mesh.TriangleIndices.Add(i);
        mesh.TriangleIndices.Add(i + 1);
        mesh.TriangleIndices.Add(i + 2);

        mesh.TriangleIndices.Add(i);
        mesh.TriangleIndices.Add(i + 2);
        mesh.TriangleIndices.Add(i + 3);
    }
}
